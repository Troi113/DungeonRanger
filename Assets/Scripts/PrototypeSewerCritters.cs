using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only (not game actors): fireflies drifting and blinking in some rooms, each
/// casting a tiny greenish light, and small beetles wandering across the floor. Both are
/// particle systems sized to the room, seeded per floor, simulated on scaled time (so they
/// freeze while the game is paused) and covered by the fog of war like everything else.
/// Original work (generated in code).
/// </summary>
public static class PrototypeSewerCritters
{
    private const float FireflyRoomChance = 0.65f;
    private const float BugRoomChance = 0.7f;
    private static readonly Color FireflyColor = new(0.78f, 1f, 0.35f);
    private static readonly Color BugColor = new(0.32f, 0.24f, 0.16f);

    private static Material fireflyMaterial;
    private static Material bugMaterial;

    public static void Create(Transform floorRoot, IReadOnlyList<RectInt> rooms, int seed)
    {
        if (rooms == null) return;
        var random = new System.Random(seed + 8181);
        var root = new GameObject("Level_Critters").transform;
        root.SetParent(floorRoot, false);
        var light = FireflyLightTemplate(root);
        foreach (var room in rooms)
        {
            var min = PrototypeLevelGenerator.GridToWorld(new Vector2Int(room.xMin, room.yMin), 0f);
            var max = PrototypeLevelGenerator.GridToWorld(new Vector2Int(room.xMax - 1, room.yMax - 1), 0f);
            var center = (min + max) * 0.5f;
            var size = new Vector3(max.x - min.x + PrototypeLevelGenerator.TileSize * 0.8f, 0f, max.z - min.z + PrototypeLevelGenerator.TileSize * 0.8f);
            if (random.NextDouble() < FireflyRoomChance) Fireflies(root, center, size, room.width * room.height, light, random.Next());
            if (random.NextDouble() < BugRoomChance) Bugs(root, center, size, random.Next());
        }
    }

    private static void Fireflies(Transform parent, Vector3 center, Vector3 size, int cells, Light light, int seed)
    {
        var system = NewSystem(parent, "Fireflies", center + Vector3.up * 2.2f, seed);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        main.startColor = FireflyColor;
        main.maxParticles = Mathf.Clamp(cells / 5, 4, 12);
        var emission = system.emission;
        emission.rateOverTime = main.maxParticles / 7f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(size.x, 2.4f, size.z);
        var noise = system.noise;
        noise.enabled = true;
        noise.strength = 0.9f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.15f;
        noise.damping = true;
        // Fade in, blink a few times, fade out.
        var color = system.colorOverLifetime;
        color.enabled = true;
        color.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.15f, 0.32f),
                new GradientAlphaKey(1f, 0.48f), new GradientAlphaKey(0.25f, 0.66f), new GradientAlphaKey(1f, 0.82f),
                new GradientAlphaKey(0f, 1f)
            }
        };
        var lights = system.lights;
        lights.enabled = true;
        lights.light = light;
        lights.ratio = 1f;
        lights.maxLights = 3;
        lights.useParticleColor = true;
        lights.sizeAffectsRange = false;
        lights.alphaAffectsIntensity = true;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = fireflyMaterial ??= ParticleMaterial("Firefly", GlowDot(), true);
        system.Play();
    }

    private static void Bugs(Transform parent, Vector3 center, Vector3 size, int seed)
    {
        var system = NewSystem(parent, "Bugs", center + Vector3.up * 0.05f, seed);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
        main.startColor = BugColor;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 5;
        var emission = system.emission;
        emission.rateOverTime = 0.4f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(size.x, 0f, size.z);
        // Slow wandering on the floor plane (all three curves in the same mode, y kept at zero).
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        var noise = system.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = 0.5f;
        noise.strengthY = 0f;
        noise.strengthZ = 0.5f;
        noise.frequency = 0.4f;
        var color = system.colorOverLifetime;
        color.enabled = true;
        color.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.92f), new GradientAlphaKey(0f, 1f) }
        };
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        renderer.sharedMaterial = bugMaterial ??= ParticleMaterial("Beetle", Beetle(), false);
        system.Play();
    }

    private static ParticleSystem NewSystem(Transform parent, string name, Vector3 position, int seed)
    {
        var host = new GameObject(name);
        host.transform.SetParent(parent, false);
        host.transform.position = position;
        var system = host.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        system.useAutoRandomSeed = false;
        system.randomSeed = (uint)seed;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return system;
    }

    /// <summary>The point light each firefly copies (range and intensity), kept disabled.</summary>
    private static Light FireflyLightTemplate(Transform parent)
    {
        var template = new GameObject("Firefly_Light_Template").AddComponent<Light>();
        template.transform.SetParent(parent, false);
        template.type = LightType.Point;
        template.range = 2.6f;
        template.intensity = 0.9f;
        template.color = FireflyColor;
        template.shadows = LightShadows.None;
        template.enabled = false;
        return template;
    }

    private static Material ParticleMaterial(string name, Texture2D texture, bool additive)
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { name = name };
        material.SetTexture("_BaseMap", texture);
        material.mainTexture = texture;
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", additive ? 2f : 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) material.EnableKeyword("_BLENDMODE_ADD");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        return material;
    }

    /// <summary>A soft round glow: bright core, wide faint halo.</summary>
    private static Texture2D GlowDot()
    {
        const int n = 32;
        var pixels = new Color[n * n];
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
            var a = Mathf.Clamp01(1f - d);
            pixels[x + y * n] = new Color(1f, 1f, 1f, a * a * 0.6f + (d < 0.25f ? 0.4f : 0f));
        }
        return Texture(pixels, n, "Firefly Glow");
    }

    /// <summary>A tiny top-down beetle: oval shell with a split line, a head, and six legs.</summary>
    private static Texture2D Beetle()
    {
        const int n = 32;
        var pixels = new Color[n * n];
        for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
            var shell = (u * u) / (0.17f * 0.17f) + ((v + 0.04f) * (v + 0.04f)) / (0.27f * 0.27f) <= 1f;
            var head = (u * u + (v - 0.29f) * (v - 0.29f)) <= 0.09f * 0.09f;
            var leg = false;
            foreach (var ly in new[] { -0.15f, 0f, 0.14f })
                if (Mathf.Abs(v - ly - Mathf.Abs(u) * 0.35f) < 0.022f && Mathf.Abs(u) < 0.32f) leg = true;
            var shade = shell ? (Mathf.Abs(u) < 0.012f ? 0.55f : 1f - (v + 0.3f) * 0.4f) : head ? 0.7f : leg ? 0.6f : 0f;
            pixels[x + y * n] = shade > 0f ? new Color(shade, shade, shade, 1f) : Color.clear;
        }
        return Texture(pixels, n, "Beetle");
    }

    private static Texture2D Texture(Color[] pixels, int n, string name)
    {
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }
}
