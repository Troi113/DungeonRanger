using UnityEngine;

/// <summary>
/// Presentation only: a summoned creature appearing out of nowhere, like a trap being revealed:
/// the dust-and-sparkle burst, and the creature fading in from see-through to solid (each
/// renderer briefly gets a transparent copy of its materials, then its own come back).
/// It also leaps into the battlefield: the model springs up out of the trap in an arc, lands on
/// its cell with a squash, a dust puff and a thump. Only the model children move (after their own
/// animators each frame); the enemy itself is already on its cell.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class PrototypeSummonAppear : MonoBehaviour
{
    [SerializeField] private float fadeSeconds = 1f;
    [SerializeField] private float leapSeconds = 0.55f;
    [SerializeField] private float leapHeight = 3.5f;
    [SerializeField] private float squashSeconds = 0.18f;

    private Transform[] parts;
    private Vector3[] restPositions;
    private Vector3[] restScales;
    private Vector3 leapFrom;
    private bool landed;

    private Renderer[] renderers;
    private Material[][] originals;
    private Material[][] fades;
    private float age;

    /// <param name="from">Where it leaps from (the trap); its height is ignored.</param>
    public static void Play(GameObject creature, Vector3 from)
    {
        PrototypeTrapRevealEffect.Play(creature.transform.position, PrototypeLevelGenerator.TileSize * 0.35f);
        var appear = creature.AddComponent<PrototypeSummonAppear>();
        var offset = from - creature.transform.position;
        offset.y = 0f;
        appear.leapFrom = offset;
    }

    private void Start()
    {
        parts = new Transform[transform.childCount];
        restPositions = new Vector3[parts.Length];
        restScales = new Vector3[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = transform.GetChild(i);
            restPositions[i] = parts[i].localPosition;
            restScales[i] = parts[i].localScale;
        }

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
        RestoreParts();
        age += Time.deltaTime;
        SetAlpha(Mathf.SmoothStep(0f, 1f, age / fadeSeconds));
        if (age >= Mathf.Max(fadeSeconds, leapSeconds + squashSeconds)) Destroy(this);
    }

    /// <summary>Runs after the models' own animators: lifts them onto the arc, then squashes on landing.</summary>
    private void LateUpdate()
    {
        if (parts == null) return;
        var x = Mathf.Clamp01(age / leapSeconds);
        var offset = Vector3.Lerp(leapFrom, Vector3.zero, x) + Vector3.up * (leapHeight * 4f * x * (1f - x));
        var squash = age > leapSeconds ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - leapSeconds) / squashSeconds)) : 0f;
        var scale = new Vector3(1f + 0.25f * squash, 1f - 0.3f * squash, 1f + 0.25f * squash);
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            restPositions[i] = parts[i].localPosition;
            parts[i].position += offset;
            parts[i].localScale = Vector3.Scale(restScales[i], scale);
        }
        if (!landed && x >= 1f)
        {
            landed = true;
            PrototypeGameFeel.Sparks(transform.position + Vector3.up * 0.2f, new Color(0.55f, 0.5f, 0.45f), 12);
            PrototypeGameFeel.Shake(0.08f, 0.12f);
            PrototypeCombatSounds.Land();
        }
    }

    private void RestoreParts()
    {
        if (parts == null) return;
        for (var i = 0; i < parts.Length; i++)
        {
            // A model may have been detached (a crab's death) or destroyed since.
            if (parts[i] == null || parts[i].parent != transform) continue;
            parts[i].localPosition = restPositions[i];
            parts[i].localScale = restScales[i];
        }
    }

    private void OnDestroy()
    {
        RestoreParts();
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
