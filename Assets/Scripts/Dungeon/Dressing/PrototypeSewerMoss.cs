using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: makes a floor look like an old sewer. Moss patches on the floor (more of
/// them along the walls), slimy algae streaks at the foot of the walls, and algae floating on
/// the water. Everything is flat cut-out quads from one procedural texture atlas, placed with a
/// seeded random and merged into a single mesh per floor (one draw call, no colliders).
/// Original work (generated in code).
/// </summary>
public static class PrototypeSewerMoss
{
    [System.Serializable]
    private struct Chances
    {
        public float OpenFloor;
        public float NextToWall;
        public float WallFoot;
        public float Water;
    }

    private static readonly Chances Density = new() { OpenFloor = 0.22f, NextToWall = 0.6f, WallFoot = 0.45f, Water = 0.14f };
    private const int AtlasCell = 128;
    // KayKit walls are 0.6 deep; their faces sit this far from the wall's centre line.
    private const float WallFace = 0.32f;
    private const float FloorHeight = 0.02f;
    private const float WaterHeight = 0.09f;

    // Atlas quarters: 0 moss, 1 moss (other shape), 2 floating algae, 3 wall slime.
    private static Material material;

    public static void Create(Transform floorRoot, IReadOnlyCollection<Vector2Int> walkable, int seed)
    {
        var random = new System.Random(seed + 5151);
        var walkableSet = new HashSet<Vector2Int>(walkable);
        var water = floorRoot.GetComponent<PrototypeSewerWater>();
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        var tile = PrototypeLevelGenerator.TileSize;
        var layer = 0;

        foreach (var cell in walkable)
        {
            var center = PrototypeLevelGenerator.GridToWorld(cell, 0f);
            if (water != null && water.HasWater(cell))
            {
                if (random.NextDouble() < Density.Water)
                    FlatQuad(center + RandomOffset(random, tile * 0.3f), WaterHeight + layer++ % 8 * 0.002f, Size(random, 1.4f, 2.6f), random, 2);
                continue;
            }

            // Moss gathers where the floor meets a wall: lean the patch toward that wall.
            var wallSide = Vector2Int.zero;
            foreach (var direction in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                if (!walkableSet.Contains(cell + direction)) { wallSide = direction; break; }
            var nearWall = wallSide != Vector2Int.zero;
            if (random.NextDouble() >= (nearWall ? Density.NextToWall : Density.OpenFloor)) continue;
            var patches = 1 + random.Next(nearWall ? 3 : 2);
            for (var i = 0; i < patches; i++)
            {
                var lean = new Vector3(wallSide.x, 0f, wallSide.y) * (tile * 0.32f);
                FlatQuad(center + lean + RandomOffset(random, tile * 0.28f), FloorHeight + layer++ % 8 * 0.002f,
                    Size(random, 1.1f, 2.4f), random, random.Next(2));
            }
        }

        // Slime streaks at the foot of walls, on each side that faces a floor cell.
        foreach (var child in floorRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.StartsWith("Wall_")) continue;
            var alongZ = child.lossyScale.x < child.lossyScale.z;
            var normal = alongZ ? Vector3.right : Vector3.forward;
            var length = alongZ ? child.lossyScale.z : child.lossyScale.x;
            foreach (var side in new[] { 1f, -1f })
            {
                var faceNormal = normal * side;
                var cell = PrototypeLevelGenerator.WorldToGrid(child.position + faceNormal * (tile * 0.5f));
                if (!walkableSet.Contains(cell) || random.NextDouble() >= Density.WallFoot) continue;
                var width = length * Mathf.Lerp(0.45f, 0.95f, (float)random.NextDouble());
                var slide = (float)(random.NextDouble() - 0.5) * (length - width);
                var along = alongZ ? Vector3.forward : Vector3.right;
                var foot = new Vector3(child.position.x, 0f, child.position.z) + faceNormal * WallFace + along * slide;
                WallQuad(foot, along, faceNormal, width, Mathf.Lerp(0.6f, 1.5f, (float)random.NextDouble()));
            }
        }

        if (triangles.Count == 0) return;
        var mesh = new Mesh { name = "Sewer Moss", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var moss = new GameObject("Level_Moss");
        moss.transform.SetParent(floorRoot, false);
        moss.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        moss.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = moss.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Material();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // A flat, randomly turned square patch lying on the floor (or water).
        void FlatQuad(Vector3 center, float height, float size, System.Random rng, int atlas)
        {
            var turn = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            var right = turn * Vector3.right * (size * 0.5f);
            var forward = turn * Vector3.forward * (size * 0.5f);
            var c = new Vector3(center.x, height, center.z);
            Quad(c - right - forward, c - right + forward, c + right + forward, c + right - forward, Vector3.up, atlas);
        }

        // An upright strip standing on the floor against a wall face.
        void WallQuad(Vector3 foot, Vector3 along, Vector3 faceNormal, float width, float height)
        {
            var half = along * (width * 0.5f);
            var top = Vector3.up * height;
            var lift = Vector3.up * 0.01f;
            // Wound to face away from the wall.
            if (Vector3.Dot(Vector3.Cross(along, Vector3.up), faceNormal) > 0f) half = -half;
            Quad(foot - half + lift, foot - half + top, foot + half + top, foot + half + lift, faceNormal, 3);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int atlas)
        {
            var start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            for (var i = 0; i < 4; i++) normals.Add(normal);
            var u = atlas % 2 * 0.5f;
            var v = atlas / 2 * 0.5f;
            uvs.AddRange(new[] { new Vector2(u, v), new Vector2(u, v + 0.5f), new Vector2(u + 0.5f, v + 0.5f), new Vector2(u + 0.5f, v) });
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }
    }

    private static Vector3 RandomOffset(System.Random random, float range) =>
        new((float)(random.NextDouble() * 2 - 1) * range, 0f, (float)(random.NextDouble() * 2 - 1) * range);

    private static float Size(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    /// <summary>Lit, cut-out, double-sided, slightly glossy (wet) material on the generated atlas.</summary>
    private static Material Material()
    {
        if (material != null) return material;
        material = PrototypeBootstrap.CreateMaterial("Sewer Moss", Color.white);
        var atlas = BuildAtlas();
        material.SetTexture("_BaseMap", atlas);
        material.mainTexture = atlas;
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_Smoothness", 0.35f);
        material.renderQueue = 2450;
        return material;
    }

    /// <summary>A 2x2 atlas: two moss blobs, floating algae, and a wall-foot slime streak.</summary>
    private static Texture2D BuildAtlas()
    {
        const int size = AtlasCell * 2;
        var pixels = new Color[size * size];
        var random = new System.Random(2024);
        Blob(pixels, size, 0, 0, random, new Color(0.2f, 0.42f, 0.14f), new Color(0.34f, 0.55f, 0.2f), 7, false);
        Blob(pixels, size, 1, 0, random, new Color(0.16f, 0.36f, 0.16f), new Color(0.3f, 0.5f, 0.22f), 11, false);
        Blob(pixels, size, 0, 1, random, new Color(0.36f, 0.5f, 0.12f), new Color(0.55f, 0.66f, 0.2f), 9, false);
        Blob(pixels, size, 1, 1, random, new Color(0.18f, 0.34f, 0.12f), new Color(0.38f, 0.52f, 0.16f), 0, true);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Sewer Moss Atlas", wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }

    /// <summary>
    /// Paints one atlas quarter: a ragged, clumpy patch made of overlapping soft circles broken
    /// up by noise (or, for `wallStreak`, a band dense at the bottom with drips reaching up).
    /// </summary>
    private static void Blob(Color[] pixels, int size, int qx, int qy, System.Random random, Color dark, Color light, int circles, bool wallStreak)
    {
        const int n = AtlasCell;
        var centers = new Vector3[circles];
        for (var i = 0; i < circles; i++)
            centers[i] = new Vector3(0.25f + (float)random.NextDouble() * 0.5f, 0.25f + (float)random.NextDouble() * 0.5f, 0.1f + (float)random.NextDouble() * 0.16f);
        var drips = new float[8];
        for (var i = 0; i < drips.Length; i++) drips[i] = 0.35f + (float)random.NextDouble() * 0.55f;

        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
            // Two octaves of smooth noise break up the edge and the colour.
            var noise = Mathf.PerlinNoise(u * 9f + qx * 17f, v * 9f + qy * 31f) * 0.65f + Mathf.PerlinNoise(u * 27f, v * 27f + qx * 5f) * 0.35f;
            float coverage;
            if (wallStreak)
            {
                // Dense at the foot (v = 0), thinning upward, with drips at a few columns.
                var drip = drips[Mathf.Min(drips.Length - 1, (int)(u * drips.Length))];
                var reach = Mathf.Lerp(0.3f, drip, Mathf.Abs(Mathf.Sin(u * drips.Length * Mathf.PI)));
                coverage = Mathf.Clamp01((reach - v) * 4f) * (0.75f + noise * 0.5f);
                coverage *= Mathf.Clamp01(Mathf.Min(u, 1f - u) * 12f);
            }
            else
            {
                coverage = 0f;
                foreach (var c in centers)
                {
                    var d = Vector2.Distance(new Vector2(u, v), new Vector2(c.x, c.y)) / c.z;
                    coverage = Mathf.Max(coverage, 1f - d);
                }
                coverage = coverage * 1.6f + (noise - 0.5f) * 0.9f;
            }
            var color = Color.Lerp(dark, light, Mathf.Clamp01(noise * 1.4f - 0.2f));
            // Darker clumps.
            if (Mathf.PerlinNoise(u * 40f + 3f, v * 40f) > 0.68f) color *= 0.7f;
            color.a = coverage > 0.5f ? 1f : coverage * 0.6f;
            pixels[qx * n + x + (qy * n + y) * size] = color;
        }
    }
}
