using UnityEngine;

/// <summary>
/// Presentation only: the ranger's arrow drawn as a blue energy bolt. A bright white-blue core,
/// a soft blue glow around it, a brighter tip, a short fading trail, and a faint blue point
/// light. All parts are additive and unlit, so they read as light, not as a solid object.
/// The materials are shared by every bolt.
/// </summary>
public static class PrototypeEnergyArrow
{
    private static readonly Color CoreColor = new(0.75f, 0.9f, 1f, 1f);
    private static readonly Color GlowColor = new(0.2f, 0.5f, 1f, 0.35f);
    private static readonly Color TrailColor = new(0.3f, 0.6f, 1f, 0.7f);
    private static readonly Color LightColor = new(0.35f, 0.6f, 1f);
    private const float LightIntensity = 1.6f;
    private const float LightRange = 5f;

    private static Material core;
    private static Material glow;
    private static Material trail;

    /// <summary>Builds the bolt under `arrow` (its +Z is the flight direction).</summary>
    public static void Build(Transform arrow)
    {
        core ??= Additive("Energy Arrow Core", CoreColor);
        glow ??= Additive("Energy Arrow Glow", GlowColor);
        trail ??= Additive("Energy Arrow Trail", Color.white);

        Part(arrow, "Bolt_Core", new Vector3(0f, 0f, 0.05f), new Vector3(0.11f, 0.11f, 1.3f), core);
        Part(arrow, "Bolt_Glow", Vector3.zero, new Vector3(0.38f, 0.38f, 1.7f), glow);
        Part(arrow, "Bolt_Tip", new Vector3(0f, 0f, 0.62f), new Vector3(0.24f, 0.24f, 0.4f), core);

        var tail = arrow.gameObject.AddComponent<TrailRenderer>();
        tail.time = 0.12f;
        tail.minVertexDistance = 0.05f;
        tail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.22f), new Keyframe(1f, 0f));
        tail.colorGradient = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(TrailColor, 0f), new GradientColorKey(GlowColor, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(TrailColor.a, 0f), new GradientAlphaKey(0f, 1f) }
        };
        tail.sharedMaterial = trail;
        tail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tail.receiveShadows = false;

        var light = arrow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = LightColor;
        light.intensity = LightIntensity;
        light.range = LightRange;
        light.shadows = LightShadows.None;
    }

    private static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        part.GetComponent<Collider>().enabled = false;
    }

    private static Material Additive(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        material.color = color;
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f); // additive
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_BLENDMODE_ADD");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        return material;
    }
}
