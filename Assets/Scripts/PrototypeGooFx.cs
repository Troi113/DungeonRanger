using UnityEngine;

/// <summary>
/// Presentation for Goo (no gameplay): shared sewer-slime materials and blob meshes used by the
/// slime trail, caustic glob and charge telegraph, plus Goo's own oozing drips and the slime
/// spray thrown behind it while charging. The particles follow Goo's renderer visibility, so
/// they hide with Goo under the fog of war.
/// </summary>
[RequireComponent(typeof(PrototypeEnemy))]
public sealed class PrototypeGooFx : MonoBehaviour
{
    public static readonly Color SlimeColor = new(0.36f, 0.66f, 0.16f, 0.84f);
    public static readonly Color SlimeDark = new(0.1f, 0.22f, 0.05f);
    public static readonly Color CausticColor = new(0.62f, 1f, 0.18f, 0.7f);
    public static readonly Color EmberColor = new(1f, 0.42f, 0.08f);

    [SerializeField] private float dripRate = 7f;
    [SerializeField] private float sprayRate = 70f;

    private static Material slime, slimeRim, bubble, caustic, causticCore, particle, telegraphLane, telegraphFill;
    private static Mesh[] puddleMeshes;

    private ParticleSystem drips;
    private ParticleSystem spray;
    private Renderer body;
    private PrototypeEnemy enemy;
    private bool charging;

    // ---------- shared assets ----------
    public static Material Slime => slime != null ? slime : slime = Transparent(Lit("Goo Slime", SlimeColor, 0.93f, new Color(0.03f, 0.08f, 0.01f)));
    public static Material SlimeRim => slimeRim != null ? slimeRim : slimeRim = Lit("Goo Slime Rim", SlimeDark, 0.4f, Color.black);
    public static Material Bubble => bubble != null ? bubble : bubble = Transparent(Lit("Goo Bubble", new Color(0.7f, 0.95f, 0.45f, 0.55f), 0.98f, new Color(0.06f, 0.12f, 0.02f)));
    public static Material Caustic => caustic != null ? caustic : caustic = Transparent(Lit("Caustic Glob", CausticColor, 0.95f, new Color(0.25f, 0.55f, 0.04f)));
    public static Material CausticCore => causticCore != null ? causticCore : causticCore = Lit("Caustic Core", new Color(0.95f, 1f, 0.45f), 0.6f, new Color(0.9f, 1f, 0.3f) * 1.6f);
    public static Material Particle => particle != null ? particle : particle = ParticleMaterial();
    public static Material TelegraphLane => telegraphLane != null ? telegraphLane : telegraphLane = Transparent(Lit("Goo Charge Lane", new Color(0.35f, 0.05f, 0.02f, 0.45f), 0.2f, new Color(0.15f, 0.02f, 0f)));
    public static Material TelegraphFill => telegraphFill != null ? telegraphFill : telegraphFill = Transparent(Lit("Goo Charge Fill", new Color(1f, 0.45f, 0.08f, 0.75f), 0.3f, EmberColor * 1.4f));

    /// <summary>One of a few irregular slime-blob meshes (radius 0.5, height 1, like a unit cylinder top).</summary>
    public static Mesh PuddleMesh(int index)
    {
        if (puddleMeshes == null)
        {
            puddleMeshes = new Mesh[4];
            for (var i = 0; i < puddleMeshes.Length; i++) puddleMeshes[i] = BuildPuddle(4127 + i * 31);
        }
        return puddleMeshes[Mathf.Abs(index) % puddleMeshes.Length];
    }

    /// <summary>Short-lived slime splat on the floor (visual only), e.g. where a glob lands.</summary>
    public static void Splat(Vector3 position, float radius, Transform parent)
    {
        var go = new GameObject("Goo_Splat");
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(position.x, 0.05f, position.z);
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        go.AddComponent<MeshFilter>().sharedMesh = PuddleMesh(Random.Range(0, 4));
        go.AddComponent<MeshRenderer>().sharedMaterial = Caustic;
        go.AddComponent<SplatFade>().Begin(radius);
    }

    private static Material Lit(string name, Color color, float smoothness, Color emission)
    {
        var material = PrototypeBootstrap.CreateMaterial(name, color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        return material;
    }

    private static Material Transparent(Material material)
    {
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

    private static Material ParticleMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        return new Material(shader) { name = "Goo Droplets" };
    }

    private static Mesh BuildPuddle(int seed)
    {
        var random = new System.Random(seed);
        float R() => (float)random.NextDouble();
        const int Segments = 40;
        float[] rings = { 0f, 0.4f, 0.72f, 0.9f, 1f };
        float[] heights = { 1f, 0.9f, 0.62f, 0.3f, 0f };
        var p1 = R() * 6.3f; var p2 = R() * 6.3f; var p3 = R() * 6.3f;

        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        void Dome(Vector2 center, float radius, System.Func<float, float> edge, float height)
        {
            var start = vertices.Count;
            vertices.Add(new Vector3(center.x, height, center.y));
            for (var ring = 1; ring < rings.Length; ring++)
                for (var s = 0; s < Segments; s++)
                {
                    var angle = s * Mathf.PI * 2f / Segments;
                    var r = radius * rings[ring] * edge(angle);
                    vertices.Add(new Vector3(center.x + Mathf.Cos(angle) * r, height * heights[ring], center.y + Mathf.Sin(angle) * r));
                }
            for (var s = 0; s < Segments; s++)
            {
                var n = (s + 1) % Segments;
                triangles.AddRange(new[] { start, start + 1 + n, start + 1 + s });
            }
            for (var ring = 1; ring < rings.Length - 1; ring++)
            {
                var a = start + 1 + (ring - 1) * Segments;
                var b = a + Segments;
                for (var s = 0; s < Segments; s++)
                {
                    var n = (s + 1) % Segments;
                    triangles.AddRange(new[] { a + s, a + n, b + n, a + s, b + n, b + s });
                }
            }
        }

        // Main lobed puddle.
        Dome(Vector2.zero, 0.44f, a => 1f + 0.12f * Mathf.Sin(3f * a + p1) + 0.07f * Mathf.Sin(5f * a + p2) + 0.04f * Mathf.Sin(9f * a + p3), 1f);
        // Satellite droplets flung around the edge.
        var drops = 4 + random.Next(4);
        for (var i = 0; i < drops; i++)
        {
            var angle = R() * Mathf.PI * 2f;
            var distance = 0.42f + R() * 0.1f;
            var size = 0.025f + R() * 0.045f;
            Dome(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance, size, _ => 1f, 0.7f);
        }

        var mesh = new Mesh { name = "Goo_Puddle_" + seed };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Goo's own drips and charge spray ----------
    private void Start()
    {
        enemy = GetComponent<PrototypeEnemy>();
        body = GetComponent<Renderer>();
        var reach = body != null ? body.bounds.extents : Vector3.one * 2f;
        drips = MakeParticles("Goo_Drips", new Vector3(0f, -0.1f, 0f), reach.x * 0.8f, false);
        spray = MakeParticles("Goo_Spray", Vector3.zero, reach.x * 0.6f, true);
        SetRate(drips, dripRate);
        SetRate(spray, 0f);
    }

    /// <summary>Spray slime behind Goo while it charges (called by PrototypeGooCharge).</summary>
    public void SetCharging(bool value)
    {
        if (charging == value || spray == null) return;
        charging = value;
        SetRate(spray, value ? sprayRate : 0f);
    }

    private void LateUpdate()
    {
        if (drips == null) return;
        var visible = enemy == null || enemy.IsVisible;
        var alive = enemy == null || enemy.IsAlive;
        SetVisible(drips, visible && alive);
        SetVisible(spray, visible && alive);
        if (!alive) { SetRate(drips, 0f); SetRate(spray, 0f); }
    }

    private static void SetVisible(ParticleSystem system, bool visible)
    {
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        if (renderer.enabled != visible) renderer.enabled = visible;
    }

    private static void SetRate(ParticleSystem system, float rate)
    {
        var emission = system.emission;
        emission.rateOverTime = rate;
    }

    private ParticleSystem MakeParticles(string name, Vector3 localOffset, float radius, bool sprayBehind)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius / Mathf.Max(0.01f, transform.lossyScale.x);
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(0.75f, 1f, 0.35f), 0f), new GradientColorKey(new Color(0.3f, 0.6f, 0.12f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
        var color = system.colorOverLifetime;
        color.enabled = true;
        color.color = gradient;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.3f)));
        if (sprayBehind)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            main.gravityModifier = 2.2f;
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
            main.gravityModifier = 1.4f;
        }
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Particle;
        system.Play();
        return system;
    }

    /// <summary>Splat that pops in, glistens, then shrinks away.</summary>
    private sealed class SplatFade : MonoBehaviour
    {
        private float age;
        private float radius;
        private const float Life = 2.4f;

        public void Begin(float splatRadius) { radius = splatRadius; Apply(); }

        private void Update()
        {
            if (PrototypeGameUI.IsGamePaused) return;
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            Apply();
        }

        private void Apply()
        {
            var grow = EaseOutBack(Mathf.Clamp01(age / 0.18f));
            var shrink = Mathf.Clamp01((Life - age) / 0.8f);
            var d = radius * 2f * grow * shrink;
            transform.localScale = new Vector3(d, 0.06f, d);
        }
    }

    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
