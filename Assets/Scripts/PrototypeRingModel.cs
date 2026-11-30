using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: the one low-poly mystical ring every ring uses (original work, generated
/// meshes, flat shaded). A standing faceted band (12 x 5 torus) inlaid with six glowing rune
/// diamonds, a six-sided setting with four prongs, and a faceted brilliant-cut gem on top. Rings
/// are told apart only by colour: the gem and runes glow in the ring's gem colour (this run's,
/// see PrototypeRings) and the metal takes a faint tint of it.
/// Built about one unit tall, resting on y = 0; PrototypeItemVisuals scales and places it.
/// </summary>
public static class PrototypeRingModel
{
    private const float Radius = 0.36f;
    private const float Thickness = 0.065f;
    private static readonly Vector3 Center = new(0f, Radius + Thickness + 0.02f, 0f);
    private static readonly Color Metal = new(0.62f, 0.64f, 0.7f);

    private static Mesh band;
    private static Mesh gem;
    private static Mesh rune;
    private static Mesh setting;
    private static readonly Dictionary<Color, Material[]> Materials = new();

    public static void Build(string itemId, Transform parent)
    {
        band ??= Torus(Radius, Thickness, 12, 5);
        gem ??= Brilliant(0.13f, 0.06f, 0.14f, 8);
        rune ??= Brilliant(0.035f, 0.015f, 0.03f, 4);
        setting ??= Cup(0.1f, 0.07f, 0.06f, 6);
        var materials = MaterialsFor(PrototypeRings.ColorOf(itemId));
        var metal = materials[0];
        var glow = materials[1];

        // The band stands in the XY plane.
        Part(parent, "Band", band, Center, Quaternion.Euler(90f, 0f, 0f), Vector3.one, metal);
        for (var i = 0; i < 6; i++)
        {
            var angle = (i + 0.5f) / 6f * Mathf.PI * 2f;
            var outward = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
            if (outward.y > 0.7f) continue; // the setting sits on top
            Part(parent, "Rune", rune, Center + outward * (Radius + Thickness * 0.8f), Quaternion.LookRotation(Vector3.forward, outward),
                Vector3.one, glow);
        }

        var top = Center + Vector3.up * (Radius + Thickness * 0.6f);
        Part(parent, "Setting", setting, top, Quaternion.identity, Vector3.one, metal);
        for (var i = 0; i < 4; i++)
        {
            var yaw = Quaternion.Euler(0f, 45f + i * 90f, 0f);
            Part(parent, "Prong", PrimitiveMesh(PrimitiveType.Cube), top + yaw * new Vector3(0f, 0.11f, 0.1f),
                yaw * Quaternion.Euler(-20f, 0f, 0f), new Vector3(0.025f, 0.12f, 0.025f), metal);
        }
        Part(parent, "Gem", gem, top + Vector3.up * 0.15f, Quaternion.Euler(0f, 22.5f, 0f), Vector3.one, glow);
    }

    private static void Part(Transform parent, string name, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation;
        part.transform.localScale = scale;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    /// <summary>[0] the metal (a faint tint of the gem colour), [1] the glowing gem and runes.</summary>
    private static Material[] MaterialsFor(Color color)
    {
        if (Materials.TryGetValue(color, out var cached) && cached[0] != null && cached[1] != null) return cached;
        var metal = PrototypeBootstrap.CreateMaterial("Ring Metal", Color.Lerp(Metal, color, 0.22f));
        metal.SetFloat("_Metallic", 0.85f);
        metal.SetFloat("_Smoothness", 0.7f);
        var glow = PrototypeBootstrap.CreateMaterial("Ring Gem", color);
        glow.SetFloat("_Smoothness", 0.95f);
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", color * 0.9f);
        return Materials[color] = new[] { metal, glow };
    }

    // ---- Meshes (flat shaded: every triangle has its own vertices) ----

    /// <summary>A torus around the Y axis: `segments` around the ring, `sides` around the tube.</summary>
    private static Mesh Torus(float radius, float tube, int segments, int sides)
    {
        var builder = new FlatMesh();
        Vector3 Point(int s, int t)
        {
            var a = (float)s / segments * Mathf.PI * 2f;
            var b = (float)t / sides * Mathf.PI * 2f;
            var ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return ring * (radius + Mathf.Cos(b) * tube) + Vector3.up * (Mathf.Sin(b) * tube);
        }
        for (var s = 0; s < segments; s++)
        for (var t = 0; t < sides; t++)
            builder.Quad(Point(s, t), Point(s, t + 1), Point(s + 1, t + 1), Point(s + 1, t));
        return builder.ToMesh("Ring Band");
    }

    /// <summary>A brilliant cut: a flat table, a sloped crown down to the girdle, and a pointed pavilion below, along +Y.</summary>
    private static Mesh Brilliant(float girdle, float crown, float pavilion, int sides)
    {
        var builder = new FlatMesh();
        var table = girdle * 0.55f;
        Vector3 Around(float r, float y, int i)
        {
            var a = (float)i / sides * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }
        var tableCenter = Vector3.up * crown;
        var point = Vector3.down * pavilion;
        for (var i = 0; i < sides; i++)
        {
            builder.Triangle(tableCenter, Around(table, crown, i), Around(table, crown, i + 1));
            builder.Quad(Around(table, crown, i), Around(girdle, 0f, i), Around(girdle, 0f, i + 1), Around(table, crown, i + 1));
            builder.Triangle(point, Around(girdle, 0f, i + 1), Around(girdle, 0f, i));
        }
        return builder.ToMesh("Ring Gem");
    }

    /// <summary>A small open cup (the gem's setting): narrow at the bottom, wider at the top.</summary>
    private static Mesh Cup(float top, float bottom, float height, int sides)
    {
        var builder = new FlatMesh();
        Vector3 Around(float r, float y, int i)
        {
            var a = (float)i / sides * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }
        for (var i = 0; i < sides; i++)
        {
            builder.Quad(Around(bottom, 0f, i), Around(top, height, i), Around(top, height, i + 1), Around(bottom, 0f, i + 1));
            builder.Triangle(Vector3.zero, Around(bottom, 0f, i + 1), Around(bottom, 0f, i));
        }
        return builder.ToMesh("Ring Setting");
    }

    private static Mesh PrimitiveMesh(PrimitiveType type)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        PrototypeShowcase.RemoveObject(temp);
        return mesh;
    }

    private sealed class FlatMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int> triangles = new();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            var start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
