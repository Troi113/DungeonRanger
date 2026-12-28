using UnityEngine;

/// <summary>
/// Presentation only: the HUD minimap (top right). Shows what the fog of war knows of the
/// current floor, one pixel per cell drawn scaled up: cells in view now are bright, cells seen
/// before are dim, cells known only from Magic Mapping are brown, and remembered water is
/// tinted green. Unknown cells stay black. Markers: the ranger (gold), up stairs (yellow) and
/// down stairs (blue) and the shop (green) once their cells are known, and enemies a Hunter senses (red). The texture is redrawn only when the fog
/// refreshes or the floor changes (at most a few times a second); pixels are linearized for
/// IMGUI in the Linear color space like the other UI textures.
/// </summary>
public sealed class PrototypeMinimap
{
    private const float RedrawInterval = 0.2f;
    // The map is see-through so the dungeon shows behind it.
    private const float MapAlpha = 0.75f;
    private static readonly Color Unknown = new(0f, 0f, 0f, 0f);
    private static readonly Color Visible = new(0.86f, 0.8f, 0.64f);
    private static readonly Color Visited = new(0.42f, 0.4f, 0.37f);
    private static readonly Color Mapped = new(0.42f, 0.27f, 0.13f);
    private static readonly Color VisibleWater = new(0.45f, 0.75f, 0.62f);
    private static readonly Color VisitedWater = new(0.22f, 0.42f, 0.36f);
    private static readonly Color PlayerColor = new(1f, 0.8f, 0.2f);
    private static readonly Color UpColor = new(1f, 0.95f, 0.45f);
    private static readonly Color DownColor = new(0.35f, 0.75f, 1f);

    private static readonly Color ShopColor = new(0.45f, 1f, 0.55f);
    private static readonly Color EnemyColor = new(1f, 0.3f, 0.25f);

    private PrototypeHero hero;
    private Texture2D texture;
    private Color[] pixels;
    private PrototypeFogOfWar fog;
    private int revision = -1;
    private float nextRedraw;
    private RectInt bounds;

    /// <summary>Draws the minimap inside `area` (IMGUI, scaled GUI space).</summary>
    public void Draw(Rect area, PrototypeDungeonRun run, Vector3 playerPosition)
    {
        var current = run != null ? run.CurrentFog : null;
        if (current == null || current.WalkableCells == null) return;
        if (current != fog || (current.Revision != revision && Time.unscaledTime >= nextRedraw)) Redraw(current);
        if (texture == null) return;

        // Fit the floor's grid into the area, keeping cells square.
        var scale = Mathf.Min(area.width / bounds.width, area.height / bounds.height);
        var size = new Vector2(bounds.width * scale, bounds.height * scale);
        var map = new Rect(area.x + (area.width - size.x) * 0.5f, area.y + (area.height - size.y) * 0.5f, size.x, size.y);
        var oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, MapAlpha);
        GUI.DrawTexture(map, texture, ScaleMode.StretchToFill, true);
        GUI.color = oldColor;

        if (run.TryGetStairs(out var up, out var down, out var hasDown))
        {
            Marker(map, scale, up, UpColor, 1.4f, fog.IsCellKnown(PrototypeLevelGenerator.WorldToGrid(up)));
            if (hasDown) Marker(map, scale, down, DownColor, 1.4f, fog.IsCellKnown(PrototypeLevelGenerator.WorldToGrid(down)));
        }
        if (run.TryGetShop(out var shop)) Marker(map, scale, shop, ShopColor, 1.4f, fog.IsCellKnown(PrototypeLevelGenerator.WorldToGrid(shop)));
        DrawSensedEnemies(map, scale, run, playerPosition);
        Marker(map, scale, playerPosition, PlayerColor, 1.2f, true);
    }

    /// <summary>The Hunter's instinct: living enemies within a few cells, even through walls. Reads nothing from the fog.</summary>
    private void DrawSensedEnemies(Rect map, float scale, PrototypeDungeonRun run, Vector3 playerPosition)
    {
        if (hero == null) hero = Object.FindAnyObjectByType<PrototypeHero>();
        var reach = hero != null ? hero.SenseCells * PrototypeLevelGenerator.TileSize : 0f;
        var enemies = run.CurrentEnemies;
        if (reach <= 0f || enemies == null) return;
        for (var i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive) continue;
            var offset = enemy.transform.position - playerPosition;
            offset.y = 0f;
            Marker(map, scale, enemy.transform.position, EnemyColor, 1f, offset.sqrMagnitude <= reach * reach);
        }
    }

    private void Marker(Rect map, float scale, Vector3 world, Color color, float cells, bool show)
    {
        if (!show) return;
        // Continuous grid position, so the ranger's dot moves smoothly between cells.
        var origin = PrototypeLevelGenerator.GridToWorld(new Vector2Int(bounds.xMin, bounds.yMin), 0f);
        var gx = (world.x - origin.x) / PrototypeLevelGenerator.TileSize + 0.5f;
        var gy = (world.z - origin.z) / PrototypeLevelGenerator.TileSize + 0.5f;
        var px = map.x + gx * scale;
        var py = map.yMax - gy * scale;
        var side = Mathf.Max(4f, scale * cells);
        PrototypeUITheme.Fill(new Rect(px - side * 0.5f - 1f, py - side * 0.5f - 1f, side + 2f, side + 2f), Color.black);
        PrototypeUITheme.Fill(new Rect(px - side * 0.5f, py - side * 0.5f, side, side), color);
    }

    private void Redraw(PrototypeFogOfWar current)
    {
        if (current != fog)
        {
            fog = current;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var cell in fog.WalkableCells)
            {
                minX = Mathf.Min(minX, cell.x); maxX = Mathf.Max(maxX, cell.x);
                minY = Mathf.Min(minY, cell.y); maxY = Mathf.Max(maxY, cell.y);
            }
            // One empty cell of margin all round.
            bounds = new RectInt(minX - 1, minY - 1, maxX - minX + 3, maxY - minY + 3);
            if (texture != null) Object.Destroy(texture);
            texture = new Texture2D(bounds.width, bounds.height, TextureFormat.RGBA32, false, false)
            {
                name = "Minimap",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            pixels = new Color[bounds.width * bounds.height];
        }
        revision = fog.Revision;
        nextRedraw = Time.unscaledTime + RedrawInterval;

        var linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        for (var i = 0; i < pixels.Length; i++) pixels[i] = Unknown;
        foreach (var cell in fog.WalkableCells)
        {
            Color color;
            var water = PrototypeSewerWater.IsWater(PrototypeLevelGenerator.GridToWorld(cell, 0f));
            if (fog.IsCellVisible(cell)) color = water ? VisibleWater : Visible;
            else if (fog.IsCellKnown(cell)) color = IsVisited(cell) ? (water ? VisitedWater : Visited) : Mapped;
            else continue;
            pixels[(cell.x - bounds.xMin) + (cell.y - bounds.yMin) * bounds.width] = linear ? color.linear : color;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, false);
    }

    private bool IsVisited(Vector2Int cell)
    {
        // VisitedCells is a HashSet behind the read-only interface.
        return fog.VisitedCells is System.Collections.Generic.HashSet<Vector2Int> set ? set.Contains(cell) : true;
    }

    public void Release()
    {
        if (texture != null) Object.Destroy(texture);
        texture = null;
        fog = null;
    }
}
