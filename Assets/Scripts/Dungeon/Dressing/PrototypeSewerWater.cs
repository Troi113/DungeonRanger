using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shallow water, on every floor of the dungeon, generated like Pixel Dungeon's sewers:
/// Patch.generate(fill, 5) over the whole floor grid (every cell starts wet with chance `fill`;
/// then 5 passes where a dry cell turns wet with 5+ wet neighbours of 8 and a wet cell stays
/// wet with 4+), and RegularLevel.paintWater puts water only on plain floor cells (doors,
/// stairs and traps stay dry). PD uses fill 0.45 on normal floors and 0.60 on a "water
/// feeling" floor (1 in 10 below floor 1). Standing in water puts out Burning at once; Goo
/// heals in it.
/// Presentation: a see-through, slightly green surface just above the floor with slow scrolling
/// ripples and a soft, rounded shoreline (stacked fading layers, see BuildSurface), dotted with
/// lily pads and a few flowers (PrototypeSewerLilies). The fog of war still covers unseen water.
/// The active floor's water is registered while its floor object is enabled.
/// </summary>
public sealed class PrototypeSewerWater : MonoBehaviour
{
    public const float SewerFill = 0.45f;
    public const float FloodedFill = 0.6f;
    private const int Smoothing = 5;
    // A floor with less water than this share of its cells is rolled again.
    private const float MinShare = 0.08f;
    private const int MaxRolls = 30;
    private const float SurfaceHeight = 0.07f;
    private const int RippleSize = 64;

    private static PrototypeSewerWater active;
    private static Material sharedMaterial;
    private static readonly Vector2 RippleSpeed = new(0.018f, 0.011f);
    private readonly HashSet<Vector2Int> cells = new();

    public int CellCount => cells.Count;

    /// <summary>True if this floor's water covers the cell.</summary>
    public bool HasWater(Vector2Int cell) => cells.Contains(cell);

    public static bool IsWater(Vector3 worldPosition) =>
        active != null && active.cells.Contains(PrototypeLevelGenerator.WorldToGrid(worldPosition));

    /// <summary>Generates water on walkable cells (PD Patch rules), keeping the given cells dry.</summary>
    public static PrototypeSewerWater Create(Transform floorRoot, IReadOnlyCollection<Vector2Int> walkable, int seed,
        float fill, int smoothing, IEnumerable<Vector2Int> keepDry)
    {
        var water = floorRoot.gameObject.AddComponent<PrototypeSewerWater>();
        var walkableSet = new HashSet<Vector2Int>(walkable);
        foreach (var cell in keepDry) walkableSet.Remove(cell);
        // The patches can miss the rooms almost entirely; roll again so every floor has a place to put out a fire.
        for (var roll = 0; roll < MaxRolls && water.cells.Count < walkable.Count * MinShare; roll++)
        {
            water.cells.Clear();
            foreach (var cell in Patch(walkable, new System.Random(seed + 9191 + roll * 131), fill, smoothing > 0 ? smoothing : Smoothing))
                if (walkableSet.Contains(cell)) water.cells.Add(cell);
        }
        water.BuildSurface(floorRoot, seed);
        active = water;
        return water;
    }

    /// <summary>Pixel Dungeon's Patch.generate on the walkable cells' bounding grid (plus a 1-cell border).</summary>
    private static HashSet<Vector2Int> Patch(IReadOnlyCollection<Vector2Int> walkable, System.Random random, float fill, int passes)
    {
        var result = new HashSet<Vector2Int>();
        if (walkable.Count == 0) return result;
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (var cell in walkable)
        {
            minX = Mathf.Min(minX, cell.x); maxX = Mathf.Max(maxX, cell.x);
            minY = Mathf.Min(minY, cell.y); maxY = Mathf.Max(maxY, cell.y);
        }
        minX--; minY--; maxX++; maxY++;
        var w = maxX - minX + 1;
        var h = maxY - minY + 1;
        var off = new bool[w * h];
        var cur = new bool[w * h];
        for (var i = 0; i < off.Length; i++) off[i] = random.NextDouble() < fill;
        for (var pass = 0; pass < passes; pass++)
        {
            for (var y = 1; y < h - 1; y++)
            for (var x = 1; x < w - 1; x++)
            {
                var pos = x + y * w;
                var count = 0;
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && off[pos + dx + dy * w]) count++;
                cur[pos] = off[pos] ? count >= 4 : count >= 5;
            }
            (cur, off) = (off, cur);
        }
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
            if (off[x + y * w]) result.Add(new Vector2Int(x + minX, y + minY));
        return result;
    }

    // Soft, rounded shoreline: the water is drawn as a few stacked see-through layers, each the
    // outline of the pools at a different level of a smoothed wetness field, so the edge fades out
    // over about half a cell instead of stopping at square cell borders.
    private const int Subdivisions = 4;
    // Outline level and opacity per layer; the innermost layer is the pool itself. Inside a pool all
    // three overlap (about 60% opaque, as before); towards the shore only the outer, fainter ones remain.
    private static readonly float[] LayerLevels = { 0.5f, 0.33f, 0.18f };
    private static readonly float[] LayerAlpha = { 0.45f, 0.18f, 0.12f };
    private static Material[] layerMaterials;

    /// <summary>Stacked layer meshes outlining the pools with smooth, rounded edges.</summary>
    private void BuildSurface(Transform floorRoot, int seed)
    {
        if (cells.Count == 0) return;
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (var cell in cells)
        {
            minX = Mathf.Min(minX, cell.x); maxX = Mathf.Max(maxX, cell.x);
            minY = Mathf.Min(minY, cell.y); maxY = Mathf.Max(maxY, cell.y);
        }
        // Smoothed wetness per cell (half its own, half its 4 neighbours), with a 2-cell dry border.
        minX -= 2; minY -= 2; maxX += 2; maxY += 2;
        var w = maxX - minX + 1;
        var h = maxY - minY + 1;
        var wet = new float[w * h];
        for (var y = 1; y < h - 1; y++)
        for (var x = 1; x < w - 1; x++)
        {
            float Wet(int dx, int dy) => cells.Contains(new Vector2Int(minX + x + dx, minY + y + dy)) ? 1f : 0f;
            wet[x + y * w] = Wet(0, 0) * 0.5f + (Wet(1, 0) + Wet(-1, 0) + Wet(0, 1) + Wet(0, -1)) * 0.125f;
        }

        // Sample the field on a finer grid (cell centres are whole numbers) by bilinear interpolation.
        var sw = (w - 1) * Subdivisions + 1;
        var sh = (h - 1) * Subdivisions + 1;
        var field = new float[sw * sh];
        for (var y = 0; y < sh; y++)
        for (var x = 0; x < sw; x++)
        {
            var gx = (float)x / Subdivisions;
            var gy = (float)y / Subdivisions;
            int x0 = Mathf.Min((int)gx, w - 2), y0 = Mathf.Min((int)gy, h - 2);
            float fx = gx - x0, fy = gy - y0;
            var bottom = Mathf.Lerp(wet[x0 + y0 * w], wet[x0 + 1 + y0 * w], fx);
            var top = Mathf.Lerp(wet[x0 + (y0 + 1) * w], wet[x0 + 1 + (y0 + 1) * w], fx);
            field[x + y * sw] = Mathf.Lerp(bottom, top, fy);
        }

        var origin = PrototypeLevelGenerator.GridToWorld(new Vector2Int(minX, minY), 0f);
        var step = PrototypeLevelGenerator.TileSize / Subdivisions;
        var materials = LayerMaterials();
        for (var layer = 0; layer < LayerLevels.Length; layer++)
        {
            var mesh = Outline(field, sw, sh, LayerLevels[layer], origin, step, SurfaceHeight + layer * 0.004f);
            var surface = new GameObject(layer == 0 ? "Level_Water" : $"Level_Water_Edge_{layer}");
            surface.transform.SetParent(floorRoot, true);
            surface.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials[layer];
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        PrototypeSewerLilies.Create(floorRoot, field, sw, sh, origin, step, SurfaceHeight + 0.02f, seed);
    }

    /// <summary>Filled marching squares: the area where the field is at least `level`, with straight runs between interpolated edge points.</summary>
    private static Mesh Outline(float[] field, int sw, int sh, float level, Vector3 origin, float step, float height)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var polygon = new List<Vector3>(8);
        for (var y = 0; y < sh - 1; y++)
        for (var x = 0; x < sw - 1; x++)
        {
            // Corners counter-clockwise from bottom-left.
            float v0 = field[x + y * sw], v1 = field[x + 1 + y * sw], v2 = field[x + 1 + (y + 1) * sw], v3 = field[x + (y + 1) * sw];
            if (v0 < level && v1 < level && v2 < level && v3 < level) continue;
            polygon.Clear();
            Corner(polygon, v0, v1, x, y, x + 1, y, level, origin, step, height);
            Corner(polygon, v1, v2, x + 1, y, x + 1, y + 1, level, origin, step, height);
            Corner(polygon, v2, v3, x + 1, y + 1, x, y + 1, level, origin, step, height);
            Corner(polygon, v3, v0, x, y + 1, x, y, level, origin, step, height);
            if (polygon.Count < 3) continue;
            var start = vertices.Count;
            vertices.AddRange(polygon);
            // Fan; the corners run counter-clockwise seen from above, so reverse them to face up.
            for (var i = 1; i < polygon.Count - 1; i++) triangles.AddRange(new[] { start, start + i + 1, start + i });
        }
        var uvs = new List<Vector2>(vertices.Count);
        // World-space UVs so the ripple pattern runs across the whole floor without seams.
        foreach (var v in vertices) uvs.Add(new Vector2(v.x, v.z) * 0.08f);
        var mesh = new Mesh { name = "Sewer Water", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Adds corner a if it is inside, then the crossing point on edge a-b if the edge crosses the level.</summary>
    private static void Corner(List<Vector3> polygon, float a, float b, int ax, int ay, int bx, int by, float level,
        Vector3 origin, float step, float height)
    {
        var insideA = a >= level;
        if (insideA) polygon.Add(origin + new Vector3(ax * step, height, ay * step));
        if (insideA == (b >= level)) return;
        var t = (level - a) / (b - a);
        polygon.Add(origin + new Vector3(Mathf.Lerp(ax, bx, t) * step, height, Mathf.Lerp(ay, by, t) * step));
    }

    private static Material[] LayerMaterials()
    {
        if (layerMaterials != null) return layerMaterials;
        var baseMaterial = Material();
        var tint = baseMaterial.GetColor("_BaseColor");
        layerMaterials = new Material[LayerAlpha.Length];
        for (var i = 0; i < LayerAlpha.Length; i++)
        {
            var material = i == 0 ? baseMaterial : new Material(baseMaterial) { name = $"Sewer Water Edge {i}" };
            var color = tint;
            color.a = LayerAlpha[i];
            material.SetColor("_BaseColor", color);
            material.color = color;
            layerMaterials[i] = material;
        }
        return layerMaterials;
    }

    private void Update()
    {
        // Slow drifting ripples (one shared material; only the active floor's water animates it).
        if (active != this || layerMaterials == null) return;
        var offset = RippleSpeed * Time.time;
        foreach (var material in layerMaterials)
        {
            material.SetTextureOffset("_BaseMap", offset);
            material.mainTextureOffset = offset;
        }
    }

    /// <summary>See-through, slightly green, glossy water with a soft ripple base map and normal map.</summary>
    private static Material Material()
    {
        if (sharedMaterial != null) return sharedMaterial;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader) { name = "Sewer Water" };
        var tint = new Color(0.36f, 0.62f, 0.46f, 0.58f);
        material.SetColor("_BaseColor", tint);
        material.color = tint;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.93f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        BuildRipples(out var baseMap, out var normalMap);
        material.SetTexture("_BaseMap", baseMap);
        material.mainTexture = baseMap;
        if (material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normalMap);
            material.SetFloat("_BumpScale", 0.6f);
            material.EnableKeyword("_NORMALMAP");
        }
        sharedMaterial = material;
        return material;
    }

    /// <summary>A tiling ripple pattern: soft light/dark bands (base map) and matching normals.</summary>
    private static void BuildRipples(out Texture2D baseMap, out Texture2D normalMap)
    {
        const int n = RippleSize;
        var height = new float[n * n];
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            // Sum of a few tiling waves so the pattern repeats seamlessly.
            var u = x * Mathf.PI * 2f / n;
            var v = y * Mathf.PI * 2f / n;
            height[x + y * n] = 0.5f + 0.18f * Mathf.Sin(u * 2f + Mathf.Sin(v * 3f) * 0.9f)
                                     + 0.14f * Mathf.Sin(v * 3f + Mathf.Sin(u * 2f) * 1.1f)
                                     + 0.08f * Mathf.Sin((u + v) * 5f);
        }
        var color = new Color[n * n];
        var normal = new Color[n * n];
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            var h = height[x + y * n];
            // Mostly clear with faint brighter crests; alpha follows so crests are a touch more visible.
            var shade = Mathf.Lerp(0.85f, 1.1f, h);
            color[x + y * n] = new Color(shade, shade, shade, Mathf.Lerp(0.75f, 1.15f, h));
            var dx = height[(x + 1) % n + y * n] - height[(x - 1 + n) % n + y * n];
            var dy = height[x + ((y + 1) % n) * n] - height[x + ((y - 1 + n) % n) * n];
            var nrm = new Vector3(-dx * 2.5f, -dy * 2.5f, 1f).normalized;
            // R = x, G = y, A = 1 decodes correctly with URP's AG/RG normal unpacking.
            normal[x + y * n] = new Color(nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f, nrm.z * 0.5f + 0.5f, 1f);
        }
        baseMap = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Sewer Water Ripples", wrapMode = TextureWrapMode.Repeat };
        baseMap.SetPixels(color);
        baseMap.Apply(true, true);
        normalMap = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Sewer Water Normals", wrapMode = TextureWrapMode.Repeat };
        normalMap.SetPixels(normal);
        normalMap.Apply(true, true);
    }

    private void OnEnable()
    {
        if (cells.Count > 0) active = this;
    }

    private void OnDisable()
    {
        if (active == this) active = null;
    }
}
