using UnityEngine;

/// <summary>
/// Presentation only: a soft red glow on the floor under an enemy, marking it as a threat. It
/// pulses slowly, is dimmer while the enemy sleeps, follows the enemy, and shows and hides with
/// it in the fog of war. Transparent queue 3000, so the fog overlay still darkens it.
/// </summary>
[RequireComponent(typeof(PrototypeEnemy))]
public sealed class PrototypeThreatGlow : MonoBehaviour
{
    [SerializeField] private Color color = new(1f, 0.08f, 0.04f, 1f);
    [SerializeField] private float sizeScale = 1.5f;
    [SerializeField] private float minSize = 3f;
    [SerializeField] private float awakeStrength = 0.55f;
    [SerializeField] private float asleepStrength = 0.25f;
    [SerializeField] private float pulseSpeed = 2.2f;
    [SerializeField] private float pulseAmount = 0.2f;
    [SerializeField] private float height = 0.12f; // above sewer water (0.09)

    private static Mesh quad;
    private static Material material;
    private static Texture2D texture;

    private PrototypeEnemy enemy;
    private Transform glow;
    private MaterialPropertyBlock block;
    private MeshRenderer glowRenderer;
    private float seed;

    private void Start()
    {
        enemy = GetComponent<PrototypeEnemy>();
        var bounds = enemy.VisualBounds;
        var size = Mathf.Max(minSize, Mathf.Max(bounds.size.x, bounds.size.z) * sizeScale);
        glow = new GameObject($"{name}_Threat_Glow").transform;
        glow.SetParent(transform.parent, false);
        glow.localScale = new Vector3(size, 1f, size);
        glow.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad();
        glowRenderer = glow.gameObject.AddComponent<MeshRenderer>();
        glowRenderer.sharedMaterial = Material();
        glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        glowRenderer.receiveShadows = false;
        block = new MaterialPropertyBlock();
        seed = Random.value * 10f;
        enemy.AttachExtraRenderers(new Renderer[] { glowRenderer });
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (glow == null) return;
        var position = transform.position;
        glow.position = new Vector3(position.x, height, position.z);
        var strength = (enemy.IsAwake ? awakeStrength : asleepStrength) * (1f + Mathf.Sin((Time.time + seed) * pulseSpeed) * pulseAmount);
        var c = color * strength;
        c.a = 1f;
        block.SetColor("_BaseColor", c);
        glowRenderer.SetPropertyBlock(block);
    }

    private void OnDestroy()
    {
        if (glow != null) Destroy(glow.gameObject);
    }

    private static Mesh Quad()
    {
        if (quad != null) return quad;
        quad = new Mesh { name = "Threat Glow" };
        quad.SetVertices(new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
        quad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
        quad.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        quad.RecalculateBounds();
        return quad;
    }

    /// <summary>Additive and unlit; the texture's brightness fades softly to nothing at the edge.</summary>
    private static Material Material()
    {
        if (material != null) return material;
        const int size = 64;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Threat Glow", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
            var a = Mathf.Clamp01(1f - d);
            a *= a;
            pixels[x + y * size] = new Color(a, a, a, a);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        material = new Material(shader) { name = "Threat Glow", mainTexture = texture };
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        return material;
    }
}
