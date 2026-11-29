using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shallow sewer water on a floor, generated like Pixel Dungeon's sewers:
/// Patch.generate(fill, 5) over the whole floor grid (every cell starts wet with chance `fill`;
/// then 5 passes where a dry cell turns wet with 5+ wet neighbours of 8 and a wet cell stays
/// wet with 4+), and RegularLevel.paintWater puts water only on plain floor cells (doors,
/// stairs and traps stay dry). PD uses fill 0.45 on sewer floors and 0.60 on a "water
/// feeling" floor (1 in 10 below floor 1). Standing in water puts out Burning at once; Goo
/// heals in it.
/// Presentation: one merged, see-through, slightly green surface just above the floor (no
/// seams between cells), with slow scrolling ripples. The fog of war still covers unseen water.
/// The active floor's water is registered while its floor object is enabled.
/// </summary>
public sealed class PrototypeSewerWater : MonoBehaviour
{
    public const float SewerFill = 0.45f;
    public const float FloodedFill = 0.6f;
    private const int Smoothing = 5;
    private const float SurfaceHeight = 0.07f;
    private const int RippleSize = 64;

    private static PrototypeSewerWater active;
    private static Material sharedMaterial;
    private static readonly Vector2 RippleSpeed = new(0.018f, 0.011f);
    private readonly HashSet<Vector2Int> cells = new();

    public static bool IsWater(Vector3 worldPosition) =>
        active != null && active.cells.Contains(PrototypeLevelGenerator.WorldToGrid(worldPosition));

    /// <summary>Generates water on walkable cells (PD Patch rules), keeping the given cells dry.</summary>
    public static PrototypeSewerWater Create(Transform floorRoot, IReadOnlyCollection<Vector2Int> walkable, int seed,
        float fill, int smoothing, IEnumerable<Vector2Int> keepDry)
    {
        var water = floorRoot.gameObject.AddComponent<PrototypeSewerWater>();
        var wet = Patch(walkable, new System.Random(seed + 9191), fill, smoothing > 0 ? smoothing : Smoothing);
        var walkableSet = new HashSet<Vector2Int>(walkable);
        foreach (var cell in keepDry) wet.Remove(cell);
        foreach (var cell in wet) if (walkableSet.Contains(cell)) water.cells.Add(cell);
        water.BuildSurface(floorRoot);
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

    /// <summary>One mesh of quads for all wet cells, so neighbouring cells read as one pool.</summary>
    private void BuildSurface(Transform floorRoot)
    {
        if (cells.Count == 0) return;
        var half = PrototypeLevelGenerator.TileSize * 0.5f;
        var vertices = new List<Vector3>(cells.Count * 4);
        var uvs = new List<Vector2>(cells.Count * 4);
        var triangles = new List<int>(cells.Count * 6);
        foreach (var cell in cells)
        {
            var c = PrototypeLevelGenerator.GridToWorld(cell, SurfaceHeight);
            var start = vertices.Count;
            vertices.Add(new Vector3(c.x - half, c.y, c.z - half));
            vertices.Add(new Vector3(c.x - half, c.y, c.z + half));
            vertices.Add(new Vector3(c.x + half, c.y, c.z + half));
            vertices.Add(new Vector3(c.x + half, c.y, c.z - half));
            // World-space UVs so the ripple pattern runs across cells without seams.
            for (var i = start; i < start + 4; i++) uvs.Add(new Vector2(vertices[i].x, vertices[i].z) * 0.08f);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }
        var mesh = new Mesh { name = "Sewer Water", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        var surface = new GameObject("Level_Water");
        surface.transform.SetParent(floorRoot, true);
        surface.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        surface.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Material();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Update()
    {
        // Slow drifting ripples (one shared material; only the active floor's water animates it).
        if (active != this || sharedMaterial == null) return;
        var offset = RippleSpeed * Time.time;
        sharedMaterial.SetTextureOffset("_BaseMap", offset);
        sharedMaterial.mainTextureOffset = offset;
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
