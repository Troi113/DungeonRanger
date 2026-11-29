using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fog of war. What the hero sees right now: the whole room they stand in (when given room
/// bounds), plus a small circle of sight (`sightRadiusCells`, 3) with line of sight, so walking
/// a corridor only lights up the next few cells. Never-seen cells, and the walls around them,
/// are covered by pitch-black blocks tall enough to hide everything in them (items, stairs,
/// torches, doors), and the camera background is black, so the unexplored dungeon is pitch
/// black. Cells seen before stay uncovered under a dim "remembered" tint; Magic Mapping shows
/// cells under a dim brown tint. Enemies are only shown in cells visible right now.
/// </summary>
public sealed class PrototypeFogOfWar : MonoBehaviour
{
    [SerializeField] private int sightRadiusCells = 3;
    // Tall enough to hide walls (2.5), stairs and standing items in unexplored cells.
    [SerializeField] private float coverHeight = 2.8f;
    [SerializeField] private float refreshInterval = 0.1f;
    // Fog tiles are unlit, so the dark dungeon lighting does not change how they read:
    // unexplored is black, remembered is a dim blue-grey, mapped is a dim brown.
    [SerializeField] private Color invisibleColor = new(0.005f, 0.005f, 0.008f);
    [SerializeField] private Color visitedColor = new(0.045f, 0.05f, 0.065f);
    [SerializeField] private Color mappedColor = new(0.11f, 0.06f, 0.03f);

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

    private PrototypePlayerMovement player;
    private HashSet<Vector2Int> walkableCells;
    private List<Vector2Int> teleportCells;
    private HashSet<long> blockedEdges;
    private readonly HashSet<Vector2Int> visibleCells = new();
    private readonly HashSet<Vector2Int> visitedCells = new();
    private readonly HashSet<Vector2Int> mappedCells = new();
    private readonly Dictionary<Vector2Int, Renderer> fogTiles = new();
    // Pitch-black covers over never-seen floor cells and over the wall cells around them.
    private readonly Dictionary<Vector2Int, Renderer> floorCovers = new();
    private readonly Dictionary<Vector2Int, Renderer> wallCovers = new();
    private readonly List<RectInt> rooms = new();
    private readonly Dictionary<DoorEdge, PrototypeDoor> doors = new();
    private readonly List<PrototypeEnemy> enemies = new();
    private Material invisibleMaterial;
    private Material visitedMaterial;
    private Material mappedMaterial;
    private float nextRefreshTime;

    public void Initialize(
        PrototypePlayerMovement targetPlayer,
        IReadOnlyList<Vector2Int> generatedWalkableCells,
        Transform levelRoot,
        IReadOnlyCollection<long> blockedRoomEdges = null,
        IReadOnlyList<RectInt> roomBounds = null)
    {
        if (roomBounds != null) rooms.AddRange(roomBounds);
        // The void around the dungeon is black, not sky.
        var camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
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
        }

        CreateFogMaterials();
        BuildFogTiles(levelRoot);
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

    private void BuildFogTiles(Transform levelRoot)
    {
        var fogRoot = new GameObject("Level_FogOfWar").transform;
        fogRoot.SetParent(levelRoot, false);

        foreach (var cell in walkableCells)
        {
            var fogTile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fogTile.name = $"Fog_{cell.x}_{cell.y}";
            fogTile.transform.SetParent(fogRoot, false);
            fogTile.transform.position = PrototypeLevelGenerator.GridToWorld(cell, 0.12f);
            fogTile.transform.localScale = new Vector3(
                PrototypeLevelGenerator.TileSize,
                0.05f,
                PrototypeLevelGenerator.TileSize);
            var renderer = fogTile.GetComponent<Renderer>();
            renderer.sharedMaterial = invisibleMaterial;
            var collider = fogTile.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            fogTiles[cell] = renderer;
            floorCovers[cell] = CreateCover(fogRoot, cell, PrototypeLevelGenerator.TileSize);
        }

        // Wall cells: every non-floor cell touching a floor cell. Slightly oversized so the
        // walls on their edges (0.6 thick) are fully covered.
        foreach (var cell in walkableCells)
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
        {
            var wall = cell + new Vector2Int(dx, dy);
            if (walkableCells.Contains(wall) || wallCovers.ContainsKey(wall)) continue;
            wallCovers[wall] = CreateCover(fogRoot, wall, PrototypeLevelGenerator.TileSize + 0.7f);
        }
    }

    private Renderer CreateCover(Transform parent, Vector2Int cell, float size)
    {
        var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cover.name = $"Fog_Cover_{cell.x}_{cell.y}";
        cover.transform.SetParent(parent, false);
        cover.transform.position = PrototypeLevelGenerator.GridToWorld(cell, coverHeight * 0.5f - 0.05f);
        cover.transform.localScale = new Vector3(size, coverHeight, size);
        Destroy(cover.GetComponent<Collider>());
        var renderer = cover.GetComponent<Renderer>();
        renderer.sharedMaterial = invisibleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    /// <summary>
    /// Recomputes what the ranger sees. With `look` false (while a floor is being built or
    /// restored, before the ranger stands in it) nothing is seen or remembered; only the covers
    /// and tints are applied, and the next Update looks for real.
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

        foreach (var pair in fogTiles)
        {
            var cell = pair.Key;
            var renderer = pair.Value;
            var visited = visitedCells.Contains(cell);
            var mapped = mappedCells.Contains(cell);
            var visible = visibleCells.Contains(cell);
            // Remembered or mapped cells get a dim tint; never-seen cells are covered in black.
            renderer.enabled = !visible && (visited || mapped);
            if (renderer.enabled) renderer.sharedMaterial = visited ? visitedMaterial : mappedMaterial;
            floorCovers[cell].enabled = !visible && !visited && !mapped;
        }

        foreach (var pair in wallCovers)
        {
            var known = false;
            for (var dx = -1; dx <= 1 && !known; dx++)
            for (var dy = -1; dy <= 1 && !known; dy++)
                known = IsCellKnown(pair.Key + new Vector2Int(dx, dy));
            pair.Value.enabled = !known;
        }

        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                enemy.SetVisible(visibleCells.Contains(PrototypeLevelGenerator.WorldToGrid(enemy.transform.position)));
            }
        }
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

    private void CreateFogMaterials()
    {
        invisibleMaterial = CreateMaterial("Level Fog Invisible Material", invisibleColor);
        visitedMaterial = CreateMaterial("Level Fog Visited Material", visitedColor);
        mappedMaterial = CreateMaterial("Level Fog Mapped Material", mappedColor);
    }

    private static Material CreateMaterial(string materialName, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        var material = new Material(shader)
        {
            name = materialName,
            color = color
        };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        return material;
    }
}
