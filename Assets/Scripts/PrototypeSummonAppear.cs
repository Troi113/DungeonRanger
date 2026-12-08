using UnityEngine;

/// <summary>
/// Presentation only: a summoned creature appearing out of nowhere, like a trap being revealed:
/// the dust-and-sparkle burst, and the creature fading in from see-through to solid (each
/// renderer briefly gets a transparent copy of its materials, then its own come back).
/// </summary>
public sealed class PrototypeSummonAppear : MonoBehaviour
{
    [SerializeField] private float fadeSeconds = 1f;

    private Renderer[] renderers;
    private Material[][] originals;
    private Material[][] fades;
    private float age;

    public static void Play(GameObject creature)
    {
        PrototypeTrapRevealEffect.Play(creature.transform.position, PrototypeLevelGenerator.TileSize * 0.35f);
        creature.AddComponent<PrototypeSummonAppear>();
    }

    private void Start()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        originals = new Material[renderers.Length][];
        fades = new Material[renderers.Length][];
        for (var i = 0; i < renderers.Length; i++)
        {
            originals[i] = renderers[i].sharedMaterials;
            fades[i] = new Material[originals[i].Length];
            for (var m = 0; m < originals[i].Length; m++)
                if (originals[i][m] != null) fades[i][m] = TransparentCopy(originals[i][m]);
            renderers[i].sharedMaterials = fades[i];
        }
        SetAlpha(0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        SetAlpha(Mathf.SmoothStep(0f, 1f, age / fadeSeconds));
        if (age >= fadeSeconds) Destroy(this);
    }

    private void OnDestroy()
    {
        if (renderers == null) return;
        for (var i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].sharedMaterials = originals[i];
            foreach (var material in fades[i]) if (material != null) Destroy(material);
        }
    }

    private void SetAlpha(float alpha)
    {
        foreach (var set in fades)
            foreach (var material in set)
            {
                if (material == null) continue;
                var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                color.a = alpha;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                else material.color = color;
            }
    }

    private static Material TransparentCopy(Material source)
    {
        var material = new Material(source);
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
}
