using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: the four wand models, built from primitives (original work), each with
/// its own look so they are easy to tell apart:
///   Firebolt: a charred black shaft with ember-red bands and a glowing flame crystal.
///   Lightning: a pale birch shaft with a gold zig-zag, three gold prongs and a blue-white diamond.
///   Poison: a gnarled dark-green shaft with thorns and a glowing venom orb held by claws.
///   Flock: a light pine shaft with a pink ribbon and a fluffy tuft of wool with little horns.
/// Built along +Y, about one unit long; PrototypeItemVisuals scales and places it like any model.
/// </summary>
public static class PrototypeWandModel
{
    private static readonly Dictionary<string, Material> Materials = new();

    public static void Build(string itemId, Transform parent)
    {
        switch (itemId)
        {
            case PrototypeWands.Firebolt: Firebolt(parent); break;
            case PrototypeWands.Lightning: Lightning(parent); break;
            case PrototypeWands.Poison: Poison(parent); break;
            default: Flock(parent); break;
        }
    }

    private static void Firebolt(Transform p)
    {
        var wood = Lit("charred wood", new Color(0.16f, 0.09f, 0.07f), 0.2f);
        var ember = Glowing("ember", new Color(0.75f, 0.15f, 0.05f), 0.8f);
        var flame = Glowing("flame", new Color(1f, 0.5f, 0.1f), 1.6f);
        var core = Glowing("flame core", new Color(1f, 0.9f, 0.45f), 2f);
        Shaft(p, wood, 0.07f, 0.05f, 0.8f);
        foreach (var y in new[] { 0.12f, 0.45f, 0.7f }) Part(p, PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(0.085f, 0.015f, 0.085f), ember);
        // Flame crystal: a stretched diamond with two smaller licks.
        Diamond(p, new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 0.24f, 0.12f), flame);
        Diamond(p, new Vector3(0f, 0.88f, 0f), new Vector3(0.06f, 0.14f, 0.06f), core);
        Diamond(p, new Vector3(0.06f, 0.84f, 0.02f), new Vector3(0.05f, 0.12f, 0.05f), flame, 25f);
        Diamond(p, new Vector3(-0.06f, 0.83f, -0.02f), new Vector3(0.05f, 0.1f, 0.05f), flame, -25f);
    }

    private static void Lightning(Transform p)
    {
        var birch = Lit("birch", new Color(0.88f, 0.86f, 0.8f), 0.3f);
        var gold = Lit("gold", new Color(1f, 0.78f, 0.2f), 0.75f, 0.8f);
        var crystal = Glowing("storm crystal", new Color(0.6f, 0.85f, 1f), 1.8f);
        Shaft(p, birch, 0.06f, 0.05f, 0.82f);
        // A gold zig-zag bolt wound up the shaft.
        for (var i = 0; i < 4; i++)
        {
            var y = 0.18f + i * 0.13f;
            var zig = Part(p, PrimitiveType.Cube, new Vector3(0f, y, 0.045f), new Vector3(0.11f, 0.018f, 0.02f), gold);
            zig.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 35f : -35f);
        }
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), new Vector3(0.09f, 0.02f, 0.09f), gold);
        for (var i = 0; i < 3; i++)
        {
            var prong = Part(p, PrimitiveType.Cylinder, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.05f, 0.88f, 0f), new Vector3(0.015f, 0.07f, 0.015f), gold);
            prong.localRotation = Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(0f, 0f, -20f);
        }
        Diamond(p, new Vector3(0f, 0.92f, 0f), new Vector3(0.11f, 0.17f, 0.11f), crystal);
    }

    private static void Poison(Transform p)
    {
        var bark = Lit("poison bark", new Color(0.12f, 0.2f, 0.1f), 0.25f);
        var thorn = Lit("thorn", new Color(0.3f, 0.25f, 0.15f), 0.3f);
        var orb = Glowing("venom", new Color(0.5f, 0.95f, 0.25f), 1.4f);
        var claw = Lit("claw", new Color(0.18f, 0.12f, 0.2f), 0.4f);
        // Gnarled: short segments, each nudged and tilted a little.
        for (var i = 0; i < 6; i++)
        {
            var segment = Part(p, PrimitiveType.Cylinder, new Vector3(Mathf.Sin(i * 1.7f) * 0.012f, 0.07f + i * 0.13f, Mathf.Cos(i * 2.3f) * 0.012f),
                new Vector3(0.065f - i * 0.003f, 0.075f, 0.065f - i * 0.003f), bark);
            segment.localRotation = Quaternion.Euler(Mathf.Sin(i * 2.1f) * 6f, i * 40f, Mathf.Cos(i * 1.3f) * 6f);
        }
        foreach (var (y, yaw) in new[] { (0.22f, 20f), (0.4f, 150f), (0.58f, 270f) })
        {
            var spike = Part(p, PrimitiveType.Cube, Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.05f, y, 0f), new Vector3(0.07f, 0.015f, 0.015f), thorn);
            spike.localRotation = Quaternion.Euler(0f, yaw, 25f);
        }
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.15f, orb);
        for (var i = 0; i < 3; i++)
        {
            var c = Part(p, PrimitiveType.Cube, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.075f, 0.88f, 0f), new Vector3(0.02f, 0.13f, 0.02f), claw);
            c.localRotation = Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(0f, 0f, 18f);
        }
    }

    private static void Flock(Transform p)
    {
        var pine = Lit("pine", new Color(0.78f, 0.6f, 0.38f), 0.25f);
        var ribbon = Lit("ribbon", new Color(0.95f, 0.45f, 0.62f), 0.35f);
        var wool = Lit("wand wool", new Color(0.97f, 0.96f, 0.92f), 0.05f);
        var horn = Lit("horn", new Color(0.35f, 0.28f, 0.22f), 0.4f);
        Shaft(p, pine, 0.06f, 0.055f, 0.78f);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(0.085f, 0.03f, 0.085f), ribbon);
        var tail = Part(p, PrimitiveType.Cube, new Vector3(0.05f, 0.6f, 0f), new Vector3(0.03f, 0.1f, 0.01f), ribbon);
        tail.localRotation = Quaternion.Euler(0f, 0f, -15f);
        foreach (var puff in new[] { new Vector3(0f, 0.88f, 0f), new Vector3(0.06f, 0.84f, 0.03f), new Vector3(-0.06f, 0.85f, -0.02f), new Vector3(0.01f, 0.83f, -0.06f), new Vector3(0f, 0.95f, 0.02f) })
            Part(p, PrimitiveType.Sphere, puff, Vector3.one * 0.12f, wool);
        foreach (var side in new[] { -1f, 1f })
            Part(p, PrimitiveType.Sphere, new Vector3(side * 0.08f, 0.93f, 0.04f), new Vector3(0.05f, 0.04f, 0.05f), horn);
    }

    // ---- Pieces ----

    /// <summary>A shaft from the bottom up, slightly thinner toward the tip (two stacked cylinders).</summary>
    private static void Shaft(Transform p, Material material, float baseWidth, float tipWidth, float length)
    {
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, length * 0.25f, 0f), new Vector3(baseWidth, length * 0.25f, baseWidth), material);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, length * 0.75f, 0f), new Vector3(tipWidth, length * 0.25f, tipWidth), material);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.005f, 0f), Vector3.one * baseWidth * 1.1f, material);
    }

    /// <summary>A cube stood on a corner and stretched: reads as a cut crystal.</summary>
    private static void Diamond(Transform p, Vector3 position, Vector3 scale, Material material, float tilt = 0f)
    {
        var holder = new GameObject("Crystal").transform;
        holder.SetParent(p, false);
        holder.localPosition = position;
        holder.localRotation = Quaternion.Euler(0f, 0f, tilt);
        holder.localScale = scale;
        var cube = Part(holder, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.7f, material);
        cube.localRotation = Quaternion.Euler(45f, 0f, 45f);
    }

    private static Transform Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = type.ToString();
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        PrototypeShowcase.RemoveObject(part.GetComponent<Collider>());
        return part.transform;
    }

    private static Material Lit(string key, Color color, float smoothness, float metallic = 0f)
    {
        if (Materials.TryGetValue(key, out var material) && material != null) return material;
        material = PrototypeBootstrap.CreateMaterial($"Wand {key}", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return Materials[key] = material;
    }

    private static Material Glowing(string key, Color color, float glow)
    {
        if (Materials.TryGetValue(key, out var material) && material != null) return material;
        material = Lit(key, color, 0.8f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * glow);
        return material;
    }
}
