using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: signs that others came this way and did not leave. Old, dried blood on the
/// floor (splats and drag smears), claw scratches gouged into the walls, and old blood smeared
/// down a few walls. Flat cut-out quads from one procedural texture atlas, placed with a seeded
/// random and merged into a single mesh per floor (one draw call, no colliders).
/// Original work (generated in code).
/// </summary>
public static class PrototypeDungeonStains
{
    private const float FloorSplatChance = 0.05f;
    private const float FloorSmearChance = 0.025f;
    private const float WallScratchChance = 0.16f;
    private const float WallBloodChance = 0.05f;
    private const int AtlasCell = 128;
    private const float WallFace = 0.33f; // just in front of the moss (0.32)
    private const float FloorHeight = 0.035f;

    // Atlas quarters: 0 dried blood splat, 1 blood drag smear, 2 claw scratches, 3 wall blood with drips.
    private const int Splat = 0, Smear = 1, Scratch = 2, WallBlood = 3;
    private static Material material;

    /// <summary>`extraBlood` are spots (such as remains) that get a dried pool under them.</summary>
    public static void Create(Transform floorRoot, IReadOnlyCollection<Vector2Int> walkable, int seed, IReadOnlyList<Vector3> extraBlood)
    {
        var random = new System.Random(seed + 6262);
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
            if (water != null && water.HasWater(cell)) continue;
            var center = PrototypeLevelGenerator.GridToWorld(cell, 0f);
            var roll = random.NextDouble();
            if (roll < FloorSplatChance)
                FlatQuad(center + Offset(random, tile * 0.3f), Lerp(random, 0.9f, 1.8f), Turn(random), Splat, 1f);
            else if (roll < FloorSplatChance + FloorSmearChance)
                FlatQuad(center + Offset(random, tile * 0.2f), Lerp(random, 2f, 3.2f), Turn(random), Smear, 0.45f);
        }

        if (extraBlood != null)
            foreach (var spot in extraBlood)
                FlatQuad(spot + Offset(random, 0.4f), Lerp(random, 1.8f, 2.8f), Turn(random), Splat, 1f);

        foreach (var child in floorRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.StartsWith("Wall_")) continue;
            var alongZ = child.lossyScale.x < child.lossyScale.z;
            var normal = alongZ ? Vector3.right : Vector3.forward;
            var length = alongZ ? child.lossyScale.z : child.lossyScale.x;
            var along = alongZ ? Vector3.forward : Vector3.right;
            foreach (var side in new[] { 1f, -1f })
            {
                var faceNormal = normal * side;
                var cell = PrototypeLevelGenerator.WorldToGrid(child.position + faceNormal * (tile * 0.5f));
                if (!walkableSet.Contains(cell)) continue;
                var roll = random.NextDouble();
                int atlas;
                float width, bottom, height;
                if (roll < WallScratchChance)
                {
                    atlas = Scratch;
                    width = Mathf.Min(length * 0.9f, Lerp(random, 0.9f, 1.4f));
                    bottom = Lerp(random, 0.5f, 1.1f);
                    height = width * Lerp(random, 0.8f, 1.1f);
                }
                else if (roll < WallScratchChance + WallBloodChance)
                {
                    atlas = WallBlood;
                    width = Mathf.Min(length * 0.9f, Lerp(random, 1f, 1.6f));
                    bottom = 0.02f;
                    height = Lerp(random, 1.4f, 2.1f);
                }
                else continue;
                var slide = (float)(random.NextDouble() - 0.5) * (length - width);
                var foot = new Vector3(child.position.x, bottom, child.position.z) + faceNormal * WallFace + along * slide;
                WallQuad(foot, along, faceNormal, width, height, atlas);
            }
        }

        if (triangles.Count == 0) return;
        var mesh = new Mesh { name = "Dungeon Stains", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var stains = new GameObject("Level_Stains");
        stains.transform.SetParent(floorRoot, false);
        stains.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        stains.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = stains.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Material();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // `aspect` < 1 makes a long, narrow quad (drag smears).
        void FlatQuad(Vector3 center, float size, Quaternion turn, int atlas, float aspect)
        {
            var right = turn * Vector3.right * (size * 0.5f * aspect);
            var forward = turn * Vector3.forward * (size * 0.5f);
            var c = new Vector3(center.x, FloorHeight + layer++ % 8 * 0.002f, center.z);
            Quad(c - right - forward, c - right + forward, c + right + forward, c + right - forward, Vector3.up, atlas);
        }

        void WallQuad(Vector3 foot, Vector3 along, Vector3 faceNormal, float width, float height, int atlas)
        {
            var half = along * (width * 0.5f);
            var top = Vector3.up * height;
            if (Vector3.Dot(Vector3.Cross(along, Vector3.up), faceNormal) > 0f) half = -half;
            Quad(foot - half, foot - half + top, foot + half + top, foot + half, faceNormal, atlas);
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

    private static Vector3 Offset(System.Random random, float range) =>
        new((float)(random.NextDouble() * 2 - 1) * range, 0f, (float)(random.NextDouble() * 2 - 1) * range);

    private static float Lerp(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private static Quaternion Turn(System.Random random) => Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

    /// <summary>Lit, cut-out, double-sided, dull (dried) material on the generated atlas.</summary>
    private static Material Material()
    {
        if (material != null) return material;
        material = PrototypeBootstrap.CreateMaterial("Dungeon Stains", Color.white);
        var atlas = BuildAtlas();
        material.SetTexture("_BaseMap", atlas);
        material.mainTexture = atlas;
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_Smoothness", 0.12f);
        material.renderQueue = 2451;
        return material;
    }

    // Old blood: oxidised maroon-brown, never bright red.
    private static readonly Color BloodDark = new(0.16f, 0.035f, 0.03f);
    private static readonly Color BloodLight = new(0.3f, 0.08f, 0.05f);
    private static readonly Color BloodRim = new(0.1f, 0.03f, 0.025f);

    private static Texture2D BuildAtlas()
    {
        const int size = AtlasCell * 2;
        var pixels = new Color[size * size];
        var random = new System.Random(1313);
        Paint(pixels, size, Splat, SplatCoverage(random));
        Paint(pixels, size, Smear, SmearCoverage(random));
        PaintScratches(pixels, size, random);
        Paint(pixels, size, WallBlood, WallBloodCoverage(random));
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Dungeon Stains Atlas", wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private delegate float Coverage(float u, float v);

    /// <summary>Paints a blood shape: mottled dried colour, darker crust at the edge.</summary>
    private static void Paint(Color[] pixels, int size, int quarter, Coverage coverage)
    {
        const int n = AtlasCell;
        int qx = quarter % 2, qy = quarter / 2;
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
            var c = coverage(u, v);
            var noise = Mathf.PerlinNoise(u * 14f + quarter * 7f, v * 14f) * 0.7f + Mathf.PerlinNoise(u * 41f, v * 41f + quarter) * 0.3f;
            var color = Color.Lerp(BloodDark, BloodLight, noise);
            // Dried edges crust darker; flakes show the stone through near the rim.
            color = Color.Lerp(BloodRim, color, Mathf.Clamp01((c - 0.5f) * 5f));
            var flake = Mathf.PerlinNoise(u * 60f + 9f, v * 60f) > 0.72f && c < 0.75f;
            color.a = c > 0.5f && !flake ? 1f : 0f;
            pixels[qx * n + x + (qy * n + y) * size] = color;
        }
    }

    private static Coverage SplatCoverage(System.Random random)
    {
        var blobs = new Vector3[9];
        for (var i = 0; i < blobs.Length; i++)
        {
            var main = i < 3;
            blobs[i] = main
                ? new Vector3(0.4f + R(random) * 0.2f, 0.4f + R(random) * 0.2f, 0.16f + R(random) * 0.1f)
                : new Vector3(0.15f + R(random) * 0.7f, 0.15f + R(random) * 0.7f, 0.025f + R(random) * 0.035f);
        }
        return (u, v) =>
        {
            var c = 0f;
            foreach (var b in blobs) c = Mathf.Max(c, 1f - Vector2.Distance(new Vector2(u, v), new Vector2(b.x, b.y)) / b.z);
            return c * 1.5f + (Mathf.PerlinNoise(u * 10f, v * 10f) - 0.5f) * 0.5f;
        };
    }

    /// <summary>A long drag mark: thick at the start, breaking into streaks toward the end.</summary>
    private static Coverage SmearCoverage(System.Random random)
    {
        var wobble = R(random) * 10f;
        return (u, v) =>
        {
            var width = Mathf.Lerp(0.34f, 0.12f, v) * (0.8f + 0.4f * Mathf.PerlinNoise(v * 4f + wobble, 0f));
            var centre = 0.5f + (Mathf.PerlinNoise(v * 2f, wobble) - 0.5f) * 0.2f;
            var across = 1f - Mathf.Abs(u - centre) / width;
            var streaks = Mathf.PerlinNoise(u * 40f, v * 3f + wobble) * Mathf.Lerp(0.3f, 1f, v);
            var ends = Mathf.Clamp01(v * 8f) * Mathf.Clamp01((1f - v) * 5f);
            return (across * 1.4f - streaks * 0.8f) * ends + 0.1f;
        };
    }

    /// <summary>Wall blood: a smear high up that runs down in thin drips to the floor.</summary>
    private static Coverage WallBloodCoverage(System.Random random)
    {
        var drips = new Vector3[7];
        for (var i = 0; i < drips.Length; i++)
            drips[i] = new Vector3(0.2f + R(random) * 0.6f, 0.012f + R(random) * 0.012f, R(random) * 0.5f);
        var smearHeight = 0.62f + R(random) * 0.15f;
        return (u, v) =>
        {
            var c = 1f - Mathf.Abs(v - smearHeight) / 0.16f - Mathf.Abs(u - 0.5f) * 1.3f;
            c += (Mathf.PerlinNoise(u * 9f, v * 9f) - 0.5f) * 0.7f;
            foreach (var d in drips)
            {
                if (v > smearHeight || v < d.z) continue;
                var tip = Mathf.Clamp01((v - d.z) * 12f);
                c = Mathf.Max(c, (1f - Mathf.Abs(u - d.x) / d.y) * tip * 1.2f);
            }
            return c;
        };
    }

    /// <summary>Four parallel claw gouges: a dark groove with pale scraped stone along it.</summary>
    private static void PaintScratches(Color[] pixels, int size, System.Random random)
    {
        const int n = AtlasCell;
        int qx = Scratch % 2, qy = Scratch / 2;
        var tilt = 0.55f + R(random) * 0.3f;
        var bend = R(random) * 0.12f;
        var pale = new Color(0.62f, 0.6f, 0.56f);
        var groove = new Color(0.08f, 0.075f, 0.07f);
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
            var best = 1f;
            var along = 0f;
            for (var k = 0; k < 4; k++)
            {
                var start = 0.22f + k * 0.14f;
                // Each gouge runs from upper left to lower right, a little curved.
                var lineU = start + (0.85f - v) * tilt * 0.5f + Mathf.Sin(v * Mathf.PI) * bend;
                var t = Mathf.InverseLerp(0.1f + k * 0.03f, 0.92f - k * 0.04f, v);
                if (t <= 0f || t >= 1f) continue;
                var width = 0.022f * Mathf.Sin(t * Mathf.PI);
                var d = Mathf.Abs(u - lineU) / Mathf.Max(0.004f, width);
                if (d < best) { best = d; along = t; }
            }
            var color = best < 0.45f ? groove : Color.Lerp(pale, pale * 0.8f, Mathf.PerlinNoise(along * 20f, u * 30f));
            color.a = best < 1f ? 1f : 0f;
            pixels[qx * n + x + (qy * n + y) * size] = color;
        }
    }

    private static float R(System.Random random) => (float)random.NextDouble();
}
