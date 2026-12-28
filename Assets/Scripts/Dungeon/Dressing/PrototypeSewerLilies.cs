using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: lily pads floating on the sewer water, a few with a flower. Placed with a
/// seeded random on cells well inside a pool (the smoothed wetness field near 1), so pads never
/// sit on the shore. All pads, petals and flower centres are merged into three meshes per floor.
/// </summary>
public static class PrototypeSewerLilies
{
    private const float PadChance = 0.16f;
    private const float FlowerChance = 0.35f;
    private const float MinRadius = 0.55f;
    private const float MaxRadius = 1.05f;
    private const int PadSegments = 20;
    // The pad's notch (a wedge cut out of the disc), in segments.
    private const int NotchSegments = 2;

    private static readonly Color PadColor = new(0.2f, 0.46f, 0.16f);
    private static readonly Color PadDarkColor = new(0.13f, 0.32f, 0.12f);
    private static readonly Color PetalPink = new(0.96f, 0.62f, 0.78f);
    private static readonly Color PetalWhite = new(0.96f, 0.94f, 0.9f);
    private static readonly Color CenterColor = new(1f, 0.82f, 0.2f);

    private static Mesh padMesh;
    private static Mesh sphereMesh;
    private static Material padMaterial;
    private static Material padDarkMaterial;
    private static Material pinkMaterial;
    private static Material whiteMaterial;
    private static Material centerMaterial;

    /// <summary>`field` is the smoothed wetness on a grid `step` world units apart starting at `origin` (cell centres every `subdivisions`).</summary>
    public static void Create(Transform floorRoot, float[] field, int sw, int sh, Vector3 origin, float step, float height, int seed)
    {
        var random = new System.Random(seed + 7373);
        var subdivisions = Mathf.RoundToInt(PrototypeLevelGenerator.TileSize / step);
        var pads = new List<CombineInstance>();
        var darkPads = new List<CombineInstance>();
        var pink = new List<CombineInstance>();
        var white = new List<CombineInstance>();
        var centers = new List<CombineInstance>();
        padMesh ??= BuildPadMesh();
        if (sphereMesh == null)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            PrototypeShowcase.RemoveObject(temp);
        }

        for (var y = 0; y < sh; y += subdivisions)
        for (var x = 0; x < sw; x += subdivisions)
        {
            if (field[x + y * sw] < 0.9f || random.NextDouble() >= PadChance) continue;
            var count = 1 + random.Next(3);
            for (var i = 0; i < count; i++)
            {
                var offset = new Vector3((float)(random.NextDouble() - 0.5), 0f, (float)(random.NextDouble() - 0.5)) * (PrototypeLevelGenerator.TileSize * 0.55f);
                var center = origin + new Vector3(x * step, height + i * 0.003f, y * step) + offset;
                var radius = Mathf.Lerp(MinRadius, MaxRadius, (float)random.NextDouble());
                var yaw = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                (random.NextDouble() < 0.3 ? darkPads : pads).Add(new CombineInstance
                {
                    mesh = padMesh,
                    transform = Matrix4x4.TRS(center, yaw, new Vector3(radius, 1f, radius))
                });
                if (random.NextDouble() < FlowerChance) AddFlower(center, radius, random, random.NextDouble() < 0.5 ? pink : white, centers);
            }
        }

        var root = new GameObject("Water_Lilies").transform;
        root.SetParent(floorRoot, false);
        padMaterial ??= PrototypeBootstrap.CreateMaterial("Lily Pad", PadColor);
        padDarkMaterial ??= PrototypeBootstrap.CreateMaterial("Lily Pad Dark", PadDarkColor);
        pinkMaterial ??= PrototypeBootstrap.CreateMaterial("Lily Petal Pink", PetalPink);
        whiteMaterial ??= PrototypeBootstrap.CreateMaterial("Lily Petal White", PetalWhite);
        centerMaterial ??= PrototypeBootstrap.CreateMaterial("Lily Center", CenterColor);
        Merge(root, "Lily_Pads", pads, padMaterial);
        Merge(root, "Lily_Pads_Dark", darkPads, padDarkMaterial);
        Merge(root, "Lily_Petals_Pink", pink, pinkMaterial);
        Merge(root, "Lily_Petals_White", white, whiteMaterial);
        Merge(root, "Lily_Centers", centers, centerMaterial);
    }

    /// <summary>Six petals in a ring, slightly raised and tilted outward, around a small yellow centre.</summary>
    private static void AddFlower(Vector3 padCenter, float padRadius, System.Random random, List<CombineInstance> petals, List<CombineInstance> centers)
    {
        var size = padRadius * 0.55f;
        var spin = (float)random.NextDouble() * 60f;
        for (var p = 0; p < 6; p++)
        {
            var angle = Quaternion.Euler(0f, spin + p * 60f, 0f);
            var position = padCenter + angle * new Vector3(0f, 0.08f, size * 0.32f);
            var rotation = angle * Quaternion.Euler(-25f, 0f, 0f);
            petals.Add(new CombineInstance { mesh = sphereMesh, transform = Matrix4x4.TRS(position, rotation, new Vector3(size * 0.32f, size * 0.14f, size * 0.62f)) });
        }
        centers.Add(new CombineInstance
        {
            mesh = sphereMesh,
            transform = Matrix4x4.TRS(padCenter + Vector3.up * 0.14f, Quaternion.identity, new Vector3(size * 0.28f, size * 0.2f, size * 0.28f))
        });
    }

    private static void Merge(Transform root, string name, List<CombineInstance> parts, Material material)
    {
        if (parts.Count == 0) return;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        var part = new GameObject(name);
        part.transform.SetParent(root, false);
        part.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>A flat unit disc (radius 1, facing up) with a wedge-shaped notch, like a lily pad.</summary>
    private static Mesh BuildPadMesh()
    {
        var vertices = new List<Vector3> { Vector3.zero };
        var triangles = new List<int>();
        for (var i = 0; i <= PadSegments - NotchSegments; i++)
        {
            var angle = (i + NotchSegments * 0.5f) / PadSegments * Mathf.PI * 2f;
            // A slightly wavy rim so pads do not look machined.
            var rim = 1f + Mathf.Sin(angle * 5f) * 0.04f;
            vertices.Add(new Vector3(Mathf.Sin(angle) * rim, 0f, Mathf.Cos(angle) * rim));
            if (i > 0) triangles.AddRange(new[] { 0, i, i + 1 });
        }
        var mesh = new Mesh { name = "Lily Pad" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
