using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Fog of war. What the hero sees right now: the whole room they stand in (when given room
/// bounds), plus a small circle of sight (`sightRadiusCells`, 3) with line of sight, so walking
/// a corridor only lights up the next few cells. Seen cells are remembered (visited), Magic
/// Mapping marks cells as mapped. Enemies are only shown in cells visible right now.
///
/// Presentation follows Pixel Dungeon's FogOfWar idea (original code): a texture with one
/// pixel per cell corner. A corner is clear only if all 4 cells around it are visible, 80%
/// dark grey if all 4 were visited, 80% dark brown if all 4 are mapped, else black. Bilinear
/// filtering blends between corners, so the fog has soft edges. Walls and doors sit on cell
/// edges here (PD has wall cells), so each state is first grown by one cell all round; the
/// cells in view stay fully clear and the ring around them fades to dark.
/// A full-screen overlay (Resources/Shaders/FogOfWarOverlay) projects the texture onto the
/// scene by world X/Z using the depth texture, so tall things (walls, rocks) are covered by
/// their own cell's fog. The camera background is black.
/// Hidden doors: the soft fog fades over a whole cell past a wall, which would show the start
/// of the corridor behind a hidden door. So the cells just past each undiscovered hidden door
/// (unless already known) also go into a hard mask, one pixel per cell, point sampled: pitch
/// black right up to the wall's far face (the shader keeps half a wall's thickness clear so
/// the secret wall itself looks like any other wall).
/// </summary>
public sealed class PrototypeFogOfWar : MonoBehaviour
{
    [SerializeField] private int sightRadiusCells = 3;
    [SerializeField] private float refreshInterval = 0.1f;
    // Pixel Dungeon's fog colors: VISIBLE 0x00000000, VISITED 0xcc111111, MAPPED 0xcc442211, INVISIBLE 0xff000000.
    [SerializeField] private Color32 visibleColor = new(0, 0, 0, 0);
    [SerializeField] private Color32 visitedColor = new(0x11, 0x11, 0x11, 0xcc);
    [SerializeField] private Color32 mappedColor = new(0x44, 0x22, 0x11, 0xcc);
    [SerializeField] private Color32 invisibleColor = new(0, 0, 0, 0xff);

    private readonly struct DoorEdge : IEquatable<DoorEdge>
    {
        public readonly Vector2Int Cell;
        public readonly Vector2Int Direction;

        public DoorEdge(Vector2Int cell, Vector2Int direction)
        {
            Cell = cell;
            Direction = direction;
        }

        public bool Equals(DoorEdge other) => Cell == other.Cell && Direction == other.Direction;
        public override bool Equals(object obj) => obj is DoorEdge other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Cell, Direction);
    }

    // Cells of margin around the walkable area in the fog grid (one for walls, one for the grown ring).
    private const int Margin = 2;

    private PrototypePlayerMovement player;
    private HashSet<Vector2Int> walkableCells;
    private List<Vector2Int> teleportCells;
    private HashSet<long> blockedEdges;
    private readonly HashSet<Vector2Int> visibleCells = new();
    private readonly HashSet<Vector2Int> visitedCells = new();
    private readonly HashSet<Vector2Int> mappedCells = new();
    private readonly List<RectInt> rooms = new();
    private readonly Dictionary<DoorEdge, PrototypeDoor> doors = new();
    private readonly List<PrototypeDoor> doorList = new();
    private readonly List<PrototypeEnemy> enemies = new();
    private float nextRefreshTime;

    // Fog grid: cells gridOrigin .. gridOrigin + gridSize - 1; the texture has one more pixel each way (corners).
    private Vector2Int gridOrigin;
    private Vector2Int gridSize;
    private bool[] visibleGrown;
    private bool[] visitedGrown;
    private bool[] mappedGrown;
    private Color32[] pixels;
    private Texture2D fogTexture;
    private byte[] maskPixels;
    private Texture2D maskTexture;
    private Material overlayMaterial;
    private Mesh overlayMesh;

    public void Initialize(
        PrototypePlayerMovement targetPlayer,
        IReadOnlyList<Vector2Int> generatedWalkableCells,
        Transform levelRoot,
        IReadOnlyCollection<long> blockedRoomEdges = null,
        IReadOnlyList<RectInt> roomBounds = null)
    {
        if (roomBounds != null) rooms.AddRange(roomBounds);
        // The void around the dungeon is black, not sky; the overlay needs the depth texture.
        var camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
        }
        player = targetPlayer;
        walkableCells = new HashSet<Vector2Int>(generatedWalkableCells);
        teleportCells = new List<Vector2Int>(generatedWalkableCells);
        blockedEdges = blockedRoomEdges != null ? new HashSet<long>(blockedRoomEdges) : new HashSet<long>();
        enemies.AddRange(FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude));

        foreach (var door in levelRoot.GetComponentsInChildren<PrototypeDoor>(true))
        {
            var edge = new DoorEdge(door.Cell, door.Direction);
            var reverseEdge = new DoorEdge(door.Cell + door.Direction, -door.Direction);
            doors[edge] = door;
            doors[reverseEdge] = door;
            doorList.Add(door);
        }

        BuildOverlay(levelRoot);
        // The ranger is moved onto this floor's stairs only after the floor is built, so nothing is
        // marked seen yet: the first real look happens on the next Update.
        RefreshVisibility(false);
    }

    private void Update()
    {
        if (player == null || walkableCells == null || Time.time < nextRefreshTime)
        {
            return;
        }

        RefreshVisibility();
    }

    public IReadOnlyCollection<Vector2Int> VisitedCells => visitedCells;
    public IReadOnlyCollection<Vector2Int> WalkableCells => walkableCells;
    /// <summary>Bumped on every visibility refresh, so the minimap redraws only when something changed.</summary>
    public int Revision { get; private set; }
    public bool IsCellVisible(Vector2Int cell) => visibleCells.Contains(cell);
    /// <summary>Seen now, seen before, or mapped: not hidden in pitch black.</summary>
    public bool IsCellKnown(Vector2Int cell) => visibleCells.Contains(cell) || visitedCells.Contains(cell) || mappedCells.Contains(cell);
    public IReadOnlyCollection<Vector2Int> MappedCells => mappedCells;

    /// <summary>Restores saved exploration; call after Initialize.</summary>
    public void RestoreExplored(IEnumerable<Vector2Int> visited, IEnumerable<Vector2Int> mapped)
    {
        foreach (var cell in visited) if (walkableCells.Contains(cell)) visitedCells.Add(cell);
        foreach (var cell in mapped) if (walkableCells.Contains(cell)) mappedCells.Add(cell);
        RefreshVisibility(false);
    }

    public void RefreshNow()
    {
        if (player != null && walkableCells != null) RefreshVisibility();
    }

    /// <summary>The fog texture (one pixel per cell corner) and the full-screen triangle that draws it.</summary>
    private void BuildOverlay(Transform levelRoot)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (var cell in walkableCells)
        {
            minX = Mathf.Min(minX, cell.x); maxX = Mathf.Max(maxX, cell.x);
            minY = Mathf.Min(minY, cell.y); maxY = Mathf.Max(maxY, cell.y);
        }
        if (walkableCells.Count == 0) minX = minY = maxX = maxY = 0;
        gridOrigin = new Vector2Int(minX - Margin, minY - Margin);
        gridSize = new Vector2Int(maxX - minX + 1 + Margin * 2, maxY - minY + 1 + Margin * 2);
        var cellCount = gridSize.x * gridSize.y;
        visibleGrown = new bool[cellCount];
        visitedGrown = new bool[cellCount];
        mappedGrown = new bool[cellCount];
        pixels = new Color32[(gridSize.x + 1) * (gridSize.y + 1)];

        fogTexture = new Texture2D(gridSize.x + 1, gridSize.y + 1, TextureFormat.RGBA32, false, false)
        {
            name = "Fog Of War",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        maskPixels = new byte[cellCount];
        maskTexture = new Texture2D(gridSize.x, gridSize.y, TextureFormat.R8, false, true)
        {
            name = "Fog Of War Hidden Door Mask",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var shader = Resources.Load<Shader>("Shaders/FogOfWarOverlay");
        if (shader == null)
        {
            Debug.LogWarning("Fog of war overlay shader missing (Resources/Shaders/FogOfWarOverlay).");
            return;
        }
        overlayMaterial = new Material(shader) { name = "Fog Of War Overlay" };
        overlayMaterial.SetTexture("_FogTex", fogTexture);
        // Corner pixel 0 is the lower-left corner of the grid's first cell.
        var tile = PrototypeLevelGenerator.TileSize;
        var corner = PrototypeLevelGenerator.GridToWorld(gridOrigin, 0f) - new Vector3(tile, 0f, tile) * 0.5f;
        overlayMaterial.SetTexture("_FogMask", maskTexture);
        // w: how far (in cells) the mask stays clear past an unmasked cell: half a wall plus a little.
        var maskInset = (PrototypeLevelGenerator.WallThickness * 0.5f + 0.05f) / tile;
        overlayMaterial.SetVector("_FogGrid", new Vector4(corner.x, corner.z, 1f / tile, maskInset));

        // Three vertices; the shader places them as a full-screen triangle. Huge bounds so it is never culled.
        overlayMesh = new Mesh { name = "Fog Of War Overlay" };
        overlayMesh.SetVertices(new[] { Vector3.zero, Vector3.right, Vector3.up });
        overlayMesh.SetTriangles(new[] { 0, 1, 2 }, 0);
        overlayMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        var overlay = new GameObject("Level_FogOfWar");
        overlay.transform.SetParent(levelRoot, false);
        overlay.AddComponent<MeshFilter>().sharedMesh = overlayMesh;
        var renderer = overlay.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = overlayMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>
    /// Recomputes what the ranger sees. With `look` false (while a floor is being built or
    /// restored, before the ranger stands in it) nothing new is seen or remembered; only the
    /// fog texture is redrawn, and the next Update looks for real.
    /// </summary>
    private void RefreshVisibility(bool look = true)
    {
        nextRefreshTime = look ? Time.time + refreshInterval : 0f;
        visibleCells.Clear();
        if (look) AddVisibleCells();
        ApplyVisibility();
    }

    private void AddVisibleCells()
    {
        var start = FindNearestWalkable(PrototypeLevelGenerator.WorldToGrid(player.transform.position));

        // Standing in a room: the whole room is in view.
        foreach (var room in rooms)
        {
            if (!room.Contains(start)) continue;
            for (var x = room.xMin; x < room.xMax; x++)
            for (var y = room.yMin; y < room.yMax; y++)
            {
                var cell = new Vector2Int(x, y);
                if (walkableCells.Contains(cell)) visibleCells.Add(cell);
            }
            break;
        }

        // Plus a small circle of sight with line of sight (all you get in a corridor).
        var radiusSquared = sightRadiusCells * sightRadiusCells;
        for (var dx = -sightRadiusCells; dx <= sightRadiusCells; dx++)
        for (var dy = -sightRadiusCells; dy <= sightRadiusCells; dy++)
        {
            var cell = start + new Vector2Int(dx, dy);
            if (dx * dx + dy * dy <= radiusSquared && walkableCells.Contains(cell) && HasLineOfSight(start, cell))
                visibleCells.Add(cell);
        }

        visitedCells.UnionWith(visibleCells);
    }

    private void ApplyVisibility()
    {
        Revision++;
        DrawFogTexture();

        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                enemy.SetVisible(visibleCells.Contains(PrototypeLevelGenerator.WorldToGrid(enemy.transform.position)));
            }
        }
    }

    /// <summary>Pixel Dungeon's four-cell rule, one pixel per cell corner.</summary>
    private void DrawFogTexture()
    {
        if (fogTexture == null) return;
        Grow(visibleCells, visibleGrown);
        Grow(visitedCells, visitedGrown);
        Grow(mappedCells, mappedGrown);

        var width = gridSize.x + 1;
        for (var y = 0; y <= gridSize.y; y++)
        for (var x = 0; x <= gridSize.x; x++)
        {
            // Corner (x, y) is shared by cells (x-1..x, y-1..y); the outer border stays black.
            Color32 color;
            if (x == 0 || y == 0 || x == gridSize.x || y == gridSize.y) color = invisibleColor;
            else if (AllFour(visibleGrown, x, y)) color = visibleColor;
            else if (AllFour(visitedGrown, x, y)) color = visitedColor;
            else if (AllFour(mappedGrown, x, y)) color = mappedColor;
            else color = invisibleColor;
            pixels[x + y * width] = color;
        }
        fogTexture.SetPixels32(pixels);
        fogTexture.Apply(false, false);
        DrawHiddenDoorMask();
    }

    /// <summary>Hard black for the unknown cells just past each undiscovered hidden door (and the two beside them).</summary>
    private void DrawHiddenDoorMask()
    {
        if (maskTexture == null) return;
        Array.Clear(maskPixels, 0, maskPixels.Length);
        foreach (var door in doorList)
        {
            if (door == null || !door.IsHidden) continue;
            var across = new Vector2Int(Mathf.Abs(door.Direction.y), Mathf.Abs(door.Direction.x));
            for (var side = 0; side < 2; side++)
            {
                var far = side == 0 ? door.Cell + door.Direction : door.Cell;
                if (IsCellKnown(far)) continue;
                MaskCell(far);
                MaskCell(far + across);
                MaskCell(far - across);
            }
        }
        maskTexture.LoadRawTextureData(maskPixels);
        maskTexture.Apply(false, false);
    }

    private void MaskCell(Vector2Int cell)
    {
        if (IsCellKnown(cell)) return;
        var x = cell.x - gridOrigin.x;
        var y = cell.y - gridOrigin.y;
        if (x >= 0 && y >= 0 && x < gridSize.x && y < gridSize.y) maskPixels[x + y * gridSize.x] = 255;
    }

    private bool AllFour(bool[] grid, int x, int y)
    {
        var w = gridSize.x;
        var i = x + y * w;
        return grid[i] && grid[i - 1] && grid[i - w] && grid[i - w - 1];
    }

    /// <summary>Marks the cells and their 8 neighbours, so walls and doors on their edges count as seen.</summary>
    private void Grow(HashSet<Vector2Int> cells, bool[] grid)
    {
        Array.Clear(grid, 0, grid.Length);
        foreach (var cell in cells)
        {
            var cx = cell.x - gridOrigin.x;
            var cy = cell.y - gridOrigin.y;
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                var x = cx + dx;
                var y = cy + dy;
                if (x >= 0 && y >= 0 && x < gridSize.x && y < gridSize.y) grid[x + y * gridSize.x] = true;
            }
        }
    }

    private void OnDestroy()
    {
        if (fogTexture != null) Destroy(fogTexture);
        if (maskTexture != null) Destroy(maskTexture);
        if (overlayMaterial != null) Destroy(overlayMaterial);
        if (overlayMesh != null) Destroy(overlayMesh);
    }

    /// <summary>
    /// Marks cells as known by a future map item or mapping effect. Mapped
    /// cells use a separate state from cells the hero has physically visited.
    /// </summary>
    public void RevealMappedCells(IEnumerable<Vector2Int> cells)
    {
        foreach (var cell in cells)
        {
            if (walkableCells.Contains(cell))
            {
                mappedCells.Add(cell);
            }
        }

        RefreshVisibility();
    }

    public void RevealEntireMap()
    {
        if (walkableCells == null) return;
        RevealMappedCells(walkableCells);
        foreach (var trap in GetComponentsInChildren<PrototypeTrap>(true)) trap.Reveal();
    }

    public bool TryTeleportPlayer(System.Random random)
    {
        if (player == null || teleportCells == null || teleportCells.Count == 0) return false;
        var startingIndex = random.Next(teleportCells.Count);
        var currentCell = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
        for (var i = 0; i < teleportCells.Count; i++)
        {
            var cell = teleportCells[(startingIndex + i) % teleportCells.Count];
            if (cell == currentCell) continue;
            var position = PrototypeLevelGenerator.GridToWorld(cell, 1f);
            var safe = true;
            foreach (var collider in Physics.OverlapSphere(position, 0.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (collider.GetComponentInParent<PrototypeEnemy>() != null ||
                    collider.GetComponentInParent<PrototypeTrap>() != null ||
                    collider.GetComponentInParent<PrototypeDoor>() != null ||
                    collider.name.StartsWith("Wall_"))
                {
                    safe = false;
                    break;
                }
            }
            if (!safe) continue;
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
            RefreshNow();
            return true;
        }
        return false;
    }

    private bool HasLineOfSight(Vector2Int start, Vector2Int target)
    {
        if (start == target)
        {
            return true;
        }

        var current = start;
        var delta = target - start;
        var deltaX = Mathf.Abs(delta.x);
        var deltaY = Mathf.Abs(delta.y);
        var stepX = delta.x >= 0 ? 1 : -1;
        var stepY = delta.y >= 0 ? 1 : -1;
        var error = deltaX - deltaY;

        while (current != target)
        {
            var previous = current;
            var doubleError = error * 2;
            var movedX = false;
            var movedY = false;

            if (doubleError > -deltaY)
            {
                error -= deltaY;
                current.x += stepX;
                movedX = true;
            }

            if (doubleError < deltaX)
            {
                error += deltaX;
                current.y += stepY;
                movedY = true;
            }

            if (!walkableCells.Contains(current))
            {
                return false;
            }

            if (movedX && movedY)
            {
                var horizontal = new Vector2Int(stepX, 0);
                var vertical = new Vector2Int(0, stepY);
                var horizontalCell = previous + horizontal;
                var verticalCell = previous + vertical;

                if (!walkableCells.Contains(horizontalCell) ||
                    !walkableCells.Contains(verticalCell) ||
                    IsBlockedByClosedDoor(previous, horizontal) ||
                    IsBlockedByClosedDoor(previous, vertical) ||
                    IsBlockedByClosedDoor(horizontalCell, vertical) ||
                    IsBlockedByClosedDoor(verticalCell, horizontal))
                {
                    return false;
                }
            }
            else if (IsBlockedByClosedDoor(previous, current - previous))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsBlockedByClosedDoor(Vector2Int cell, Vector2Int direction)
    {
        if (blockedEdges.Contains(PrototypeLevelGenerator.EdgeKey(cell, cell + direction))) return true;
        var edge = new DoorEdge(cell, direction);
        return doors.TryGetValue(edge, out var door) && !door.IsOpen;
    }

    private Vector2Int FindNearestWalkable(Vector2Int requested)
    {
        if (walkableCells.Contains(requested))
        {
            return requested;
        }

        var nearest = Vector2Int.zero;
        var nearestDistance = float.MaxValue;
        foreach (var cell in walkableCells)
        {
            var distance = (cell - requested).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = cell;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
