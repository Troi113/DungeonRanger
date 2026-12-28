using UnityEngine;

/// <summary>
/// Presentation only: when the ranger levels up, "LEVEL UP!" and the new level rise over their
/// head, a warm golden light swells around them with a soft glow, and golden stars burst out
/// of them and drift down while sparkles rise. Original work (generated in code).
/// </summary>
[RequireComponent(typeof(PrototypePlayerStats))]
public sealed class PrototypeLevelUpEffect : MonoBehaviour
{
    [SerializeField] private float heroCenter = 3f;
    [SerializeField] private float textHeight = 7.2f;
    [SerializeField] private float shineSeconds = 1.4f;
    [SerializeField] private float lightIntensity = 6f;
    [SerializeField] private float lightRange = 12f;
    [SerializeField] private Color gold = new(1f, 0.85f, 0.35f);
    [SerializeField] private int stars = 36;

    private static Texture2D starTexture, glowTexture;
    private static Material starMaterial, glowMaterial;

    private PrototypePlayerStats stats;
    private Light shine;
    private ParticleSystem starBurst, sparkles, glow;
    private float shineStart = -100f;

    private void Start()
    {
        stats = GetComponent<PrototypePlayerStats>();
        stats.LeveledUp += OnLeveledUp;
    }

    private void OnDestroy()
    {
        if (stats != null) stats.LeveledUp -= OnLeveledUp;
    }

    private void OnLeveledUp(int level)
    {
        Build();
        var head = transform.position + Vector3.up * textHeight;
        PrototypeFloatingText.Announce(head, "LEVEL UP!", gold, 34, 2.2f);
        PrototypeFloatingText.Announce(head - Vector3.up * 1.1f, $"Level {level}", Color.white, 24, 2.2f);
        shineStart = Time.time;
        shine.enabled = true;
        var center = transform.position + Vector3.up * heroCenter;
        foreach (var system in new[] { starBurst, sparkles, glow })
        {
            system.transform.position = center;
            system.Play(true);
        }
    }

    private void Update()
    {
        if (shine == null || !shine.enabled) return;
        var t = (Time.time - shineStart) / shineSeconds;
        if (t >= 1f) { shine.enabled = false; return; }
        // Swells quickly, then fades out.
        var strength = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
        shine.intensity = lightIntensity * strength * strength;
    }

    private void Build()
    {
        if (shine != null) return;
        shine = new GameObject("LevelUp_Shine").AddComponent<Light>();
        shine.transform.SetParent(transform, false);
        shine.transform.localPosition = Vector3.up * heroCenter;
        shine.type = LightType.Point;
        shine.color = gold;
        shine.range = lightRange;
        shine.shadows = LightShadows.None;
        shine.enabled = false;

        // Stars burst out in every direction, then drift down and fade.
        starBurst = Emitter("LevelUp_Stars", StarMaterial(), (int)(stars), 0.9f, 1.6f, 0.35f, 0.7f, 6f, 11f, 0.5f, true);
        // Sparkles rise up around the hero.
        sparkles = Emitter("LevelUp_Sparkles", StarMaterial(), stars / 2, 1f, 1.8f, 0.15f, 0.3f, 1f, 2.5f, -0.4f, false);
        var shape = sparkles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.6f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var velocity = sparkles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        // All velocity curves must share one mode (two constants).
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(3f, 6f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        // One big soft glow around the hero: the shine.
        glow = Emitter("LevelUp_Glow", GlowMaterial(), 1, shineSeconds, shineSeconds, 9f, 9f, 0f, 0f, 0f, false);
        var glowSize = glow.sizeOverLifetime;
        glowSize.enabled = true;
        glowSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(1f, 1.2f)));
    }

    private ParticleSystem Emitter(string name, Material material, int count, float minLife, float maxLife, float minSize, float maxSize,
        float minSpeed, float maxSpeed, float gravity, bool spin)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        var particles = obj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startColor = new ParticleSystem.MinMaxGradient(gold, new Color(1f, 0.97f, 0.75f));
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(1, count);
        if (spin) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;
        if (spin)
        {
            var rotation = particles.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.5f;
        }
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
        };
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return particles;
    }

    private static Material StarMaterial()
    {
        if (starMaterial != null) return starMaterial;
        starTexture = Paint("LevelUp Star", (u, v) =>
        {
            // A five-pointed star: the edge radius swings between the points and the notches.
            var x = u * 2f - 1f;
            var y = v * 2f - 1f;
            var angle = Mathf.Atan2(y, x) + Mathf.PI * 0.5f;
            var point = Mathf.Abs(Mathf.Repeat(angle / (Mathf.PI * 2f) * 5f, 1f) - 0.5f) * 2f; // 1 at a point, 0 at a notch
            var edge = Mathf.Lerp(0.42f, 0.95f, point * point);
            var r = Mathf.Sqrt(x * x + y * y);
            var body = Mathf.Clamp01((edge - r) * 12f);
            var halo = Mathf.Clamp01(1f - r) * 0.25f;
            return Mathf.Max(body, halo);
        });
        starMaterial = Additive("LevelUp Star", starTexture);
        return starMaterial;
    }

    private static Material GlowMaterial()
    {
        if (glowMaterial != null) return glowMaterial;
        glowTexture = Paint("LevelUp Glow", (u, v) =>
        {
            var r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            var a = Mathf.Clamp01(1f - r);
            return a * a * 0.6f;
        });
        glowMaterial = Additive("LevelUp Glow", glowTexture);
        return glowMaterial;
    }

    private static Texture2D Paint(string name, System.Func<float, float, float> alpha)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var a = alpha((x + 0.5f) / size, (y + 0.5f) / size);
            pixels[x + y * size] = new Color(a, a, a, a);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    private static Material Additive(string name, Texture2D texture)
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { name = name, mainTexture = texture };
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3100;
        return material;
    }
}
