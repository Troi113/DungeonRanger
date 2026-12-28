using UnityEngine;

/// <summary>
/// Presentation only: a burst of golden sparkles (Pixel Dungeon shows a star burst when a mimic
/// is revealed), a screen shake and the mimic's snarl. Cleans itself up.
/// </summary>
public static class PrototypeMimicReveal
{
    private static Material material;

    public static void Play(Transform parent, Vector3 position)
    {
        PrototypeTrapSounds.PlayMimic();
        PrototypeCameraFollow.AddShake(0.3f, 0.3f);
        var obj = new GameObject("Mimic_Reveal");
        obj.transform.SetParent(parent, false);
        obj.transform.position = position + Vector3.up * 1.2f;
        var particles = obj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.6f, 0.15f));
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
        };
        obj.GetComponent<ParticleSystemRenderer>().sharedMaterial = Material();
        particles.Play();
    }

    private static Material Material()
    {
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        material = new Material(shader) { name = "Mimic Sparkle" };
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f); // additive
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        return material;
    }
}
