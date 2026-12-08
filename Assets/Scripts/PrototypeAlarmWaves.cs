using UnityEngine;

/// <summary>
/// Presentation only: red sound-wave rings spreading out from an alarm trap, in time with the
/// horn's two blasts. Each ring is a glowing circle that grows, thins and fades.
/// </summary>
public sealed class PrototypeAlarmWaves : MonoBehaviour
{
    private const int Segments = 56;
    private static readonly float[] RingStarts = { 0f, 0.25f, 0.5f, 1.05f, 1.3f, 1.55f, 1.8f, 2.05f };
    private static Material material;

    [SerializeField] private float ringSeconds = 1.1f;
    [SerializeField] private float maxRadius = PrototypeLevelGenerator.TileSize * 3f;
    [SerializeField] private Color color = new(1f, 0.15f, 0.1f, 1f);

    private LineRenderer[] rings;
    private float age;

    public static void Play(Vector3 position)
    {
        var obj = new GameObject("Alarm_Waves");
        obj.transform.position = position + Vector3.up * 0.4f;
        obj.AddComponent<PrototypeAlarmWaves>();
    }

    private void Awake()
    {
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            material = new Material(shader) { name = "Alarm Wave" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f); // additive
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = 3100;
        }
        rings = new LineRenderer[RingStarts.Length];
        for (var i = 0; i < rings.Length; i++)
        {
            var line = new GameObject($"Ring_{i}").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = Segments;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            rings[i] = line;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        var alive = false;
        for (var i = 0; i < rings.Length; i++)
        {
            var t = (age - RingStarts[i]) / ringSeconds;
            var line = rings[i];
            line.enabled = t >= 0f && t < 1f;
            if (t < 1f) alive = true;
            if (!line.enabled) continue;
            var radius = Mathf.Lerp(0.6f, maxRadius, 1f - (1f - t) * (1f - t));
            for (var s = 0; s < Segments; s++)
            {
                var angle = s * Mathf.PI * 2f / Segments;
                line.SetPosition(s, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
            line.widthMultiplier = Mathf.Lerp(0.35f, 0.08f, t);
            var faded = color;
            faded.a = 1f - t;
            line.startColor = line.endColor = faded;
        }
        if (!alive) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        foreach (var ring in rings) if (ring != null) Destroy(ring.gameObject);
    }
}
