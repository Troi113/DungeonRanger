using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: the five ring models, built from primitives (original work). A standing
/// band (short cylinders around a circle) with a gem on top, each ring with its own look:
///   Accuracy: polished silver band, a faceted ruby with a tiny gold crosshair.
///   Evasion: two thin twisting jade bands crossing, a round emerald.
///   Haste: a gold band with little swept wings either side of an amber gem.
///   Shadows: a black onyx band and a softly glowing violet gem.
///   Thorns: a dark bronze band ringed with spikes, a green garnet-cut gem.
/// Built about one unit tall, resting on y = 0; PrototypeItemVisuals scales and places it.
/// </summary>
public static class PrototypeRingModel
{
    private const float Radius = 0.36f;
    private const int Segments = 18;
    private static readonly Dictionary<string, Material> Materials = new();

    public static void Build(string itemId, Transform parent)
    {
        var gem = PrototypeRings.ColorOf(itemId);
        switch (itemId)
        {
            case PrototypeRings.Accuracy:
                Band(parent, Lit("silver", new Color(0.85f, 0.87f, 0.9f), 0.85f, 0.9f), 0.07f, 0f, 0f);
                Gem(parent, Glowing("ruby", gem, 0.4f), new Vector3(0.2f, 0.24f, 0.2f), true);
                var gold = Lit("ring gold", new Color(1f, 0.78f, 0.2f), 0.8f, 0.9f);
                Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.97f, 0.11f), new Vector3(0.02f, 0.14f, 0.02f), gold);
                Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.97f, 0.11f), new Vector3(0.14f, 0.02f, 0.02f), gold);
                break;
            case PrototypeRings.Evasion:
                var jade = Lit("jade", new Color(0.4f, 0.75f, 0.55f), 0.6f, 0.1f);
                Band(parent, jade, 0.035f, 0.04f, 12f);
                Band(parent, jade, 0.035f, -0.04f, -12f);
                Part(parent, PrimitiveType.Sphere, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.18f, Glowing("emerald", gem, 0.35f));
                break;
            case PrototypeRings.Haste:
                var goldBand = Lit("ring gold", new Color(1f, 0.78f, 0.2f), 0.8f, 0.9f);
                Band(parent, goldBand, 0.065f, 0f, 0f);
                foreach (var side in new[] { -1f, 1f })
                {
                    var wing = Part(parent, PrimitiveType.Sphere, new Vector3(side * 0.16f, 0.9f, 0f), new Vector3(0.18f, 0.05f, 0.08f), goldBand);
                    wing.localRotation = Quaternion.Euler(0f, 0f, side * 25f);
                }
                Gem(parent, Glowing("amber", gem, 0.5f), new Vector3(0.16f, 0.16f, 0.16f), true);
                break;
            case PrototypeRings.Shadows:
                Band(parent, Lit("onyx", new Color(0.06f, 0.05f, 0.08f), 0.9f, 0.2f), 0.07f, 0f, 0f);
                Part(parent, PrimitiveType.Sphere, new Vector3(0f, 0.9f, 0f), new Vector3(0.2f, 0.16f, 0.2f), Glowing("shadow gem", gem, 1.2f));
                break;
            default: // Thorns
                var bronze = Lit("bronze", new Color(0.45f, 0.3f, 0.16f), 0.5f, 0.7f);
                Band(parent, bronze, 0.06f, 0f, 0f);
                for (var i = 0; i < 10; i++)
                {
                    var angle = (i + 0.5f) / 10f * Mathf.PI * 2f;
                    var outward = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                    if (outward.y > 0.8f) continue; // leave room for the gem
                    var spike = Part(parent, PrimitiveType.Cube, Center + outward * (Radius + 0.06f), new Vector3(0.04f, 0.1f, 0.04f), bronze);
                    spike.localRotation = Quaternion.FromToRotation(Vector3.up, outward) * Quaternion.Euler(0f, 45f, 0f);
                }
                Gem(parent, Glowing("thorn gem", gem, 0.35f), new Vector3(0.17f, 0.2f, 0.17f), true);
                break;
        }
    }

    private static Vector3 Center => new(0f, Radius + 0.08f, 0f);

    /// <summary>A standing band: short cylinders laid end to end around a circle in the XY plane.</summary>
    private static void Band(Transform parent, Material material, float thickness, float zOffset, float twist)
    {
        var holder = new GameObject("Band").transform;
        holder.SetParent(parent, false);
        holder.localPosition = Center + Vector3.forward * zOffset;
        holder.localRotation = Quaternion.Euler(0f, twist, 0f);
        var length = 2f * Mathf.PI * Radius / Segments * 1.2f;
        for (var i = 0; i < Segments; i++)
        {
            var angle = (float)i / Segments * Mathf.PI * 2f;
            var position = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f) * Radius;
            var tangent = new Vector3(Mathf.Cos(angle), -Mathf.Sin(angle), 0f);
            var segment = Part(holder, PrimitiveType.Cylinder, position, new Vector3(thickness, length * 0.5f, thickness), material);
            segment.localRotation = Quaternion.FromToRotation(Vector3.up, tangent);
        }
    }

    /// <summary>The gem on top of the band: a cut stone (a cube on its corner) or a round one.</summary>
    private static void Gem(Transform parent, Material material, Vector3 scale, bool cut)
    {
        var position = Center + Vector3.up * (Radius + scale.y * 0.45f);
        Part(parent, PrimitiveType.Cylinder, Center + Vector3.up * (Radius + 0.02f), new Vector3(scale.x * 0.8f, 0.02f, scale.z * 0.8f), material);
        if (!cut)
        {
            Part(parent, PrimitiveType.Sphere, position, scale, material);
            return;
        }
        var holder = new GameObject("Gem").transform;
        holder.SetParent(parent, false);
        holder.localPosition = position;
        holder.localScale = scale;
        var stone = Part(holder, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.72f, material);
        stone.localRotation = Quaternion.Euler(45f, 0f, 45f);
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

    private static Material Lit(string key, Color color, float smoothness, float metallic)
    {
        if (Materials.TryGetValue(key, out var material) && material != null) return material;
        material = PrototypeBootstrap.CreateMaterial($"Ring {key}", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return Materials[key] = material;
    }

    private static Material Glowing(string key, Color color, float glow)
    {
        if (Materials.TryGetValue(key, out var material) && material != null) return material;
        material = Lit(key, color, 0.9f, 0.1f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * glow);
        return material;
    }
}
