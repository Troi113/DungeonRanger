using UnityEngine;

/// <summary>
/// Presentation only: low, slow-drifting mist that hugs the sewer floor and a few pale dust
/// motes hanging in the lantern light, both emitted around the ranger in world space so they
/// stay behind as the ranger walks. Transparent queue 3000, so the fog of war still covers them.
/// Original work (generated in code).
/// </summary>
public static class PrototypeDungeonMist
{
    private const float Radius = 16f;

    public static void Create(Transform player)
    {
        var texture = SoftDot();
        Emitter(player, "Floor_Mist", texture, new Color(0.55f, 0.68f, 0.66f, 0.036f), 7f, 12f, 9f, 0.15f, 0.9f, 0.35f, 60);
        Emitter(player, "Dust_Motes", texture, new Color(0.95f, 0.9f, 0.75f, 0.35f), 0.12f, 0.25f, 6f, 1f, 4.5f, 0.12f, 80);
    }

    private static void Emitter(Transform player, string name, Texture2D texture, Color color, float minSize, float maxSize,
        float life, float minHeight, float maxHeight, float drift, int rate)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(player, false);
        obj.transform.localPosition = new Vector3(0f, (minHeight + maxHeight) * 0.5f, 0f);
        var particles = obj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.startSpeed = 0f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = rate * Mathf.CeilToInt(life * 1.5f);
        main.prewarm = true;
        var emission = particles.emission;
        emission.rateOverTime = rate / life * 1f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(Radius * 2f, maxHeight - minHeight, Radius * 2f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-drift, drift);
        velocity.y = new ParticleSystem.MinMaxCurve(-drift * 0.2f, drift * 0.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(-drift, drift);
        var rotation = particles.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }
        };
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial = Material(name, texture);
        particles.Play();
    }

    private static Material Material(string name, Texture2D texture)
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { name = name, mainTexture = texture };
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        return material;
    }

    /// <summary>A soft round dot, fully transparent at the edge.</summary>
    private static Texture2D SoftDot()
    {
        const int size = 64;
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
            var a = Mathf.Clamp01(1f - d);
            pixels[x + y * size] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Mist Dot", wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
