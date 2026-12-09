using UnityEngine;

/// <summary>
/// Presentation only: an original cute-slime look for Goo built from primitives (a glossy
/// teardrop tip, big glowing yellow eyes with slit pupils and angry brows, and a mouth on the body's +Z side). When Goo is hit it
/// squashes and briefly pulls a random silly face: squinting (> <), shocked (O O with an
/// open mouth), or derpy (mismatched eyes, tongue out). The boss intro also uses a cute face
/// (big shiny eyes, blush, a little smile) and a scary one (slit eyes, fanged maw, red glow).
/// </summary>
[RequireComponent(typeof(PrototypeEnemy))]
public sealed class PrototypeGooFace : MonoBehaviour
{
    [SerializeField] private float faceSeconds = 0.8f;
    [SerializeField] private float squashSeconds = 0.35f;

    private PrototypeEnemy enemy;
    private Transform face;
    private GameObject normal;
    private GameObject[] silly;
    private GameObject cute;
    private GameObject scary;
    private Vector3 baseScale;
    private float faceTimer;
    private float squashTimer;
    private int sillyIndex;
    private float squeeze = 1f;

    private void Start() => BuildLook();

    /// <summary>Builds the face once. Also called by the editor showcase, outside Play mode.</summary>
    public void BuildLook()
    {
        if (face != null) return;
        enemy = GetComponent<PrototypeEnemy>();
        baseScale = transform.localScale;
        enemy.Damaged += OnDamaged;
        enemy.Defeated += OnDefeated;

        // Children of a non-uniformly scaled body: a holder undoes the scale so parts keep their shape.
        face = new GameObject("Goo_Face").transform;
        face.SetParent(transform, false);
        face.localScale = new Vector3(1f / baseScale.x, 1f / baseScale.y, 1f / baseScale.z);
        var r = baseScale.x * 0.5f;
        var h = baseScale.y * 0.5f;
        var front = r * 0.93f;

        var white = PrototypeBootstrap.CreateMaterial("Goo Eye White", Color.white);
        // Big, menacing yellow eyes that glow a little.
        var glow = PrototypeBootstrap.CreateMaterial("Goo Eye Glow", new Color(1f, 0.86f, 0.12f));
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.05f) * 1.4f);
        glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var black = PrototypeBootstrap.CreateMaterial("Goo Eye Black", new Color(0.08f, 0.04f, 0.04f));
        var mouthColor = PrototypeBootstrap.CreateMaterial("Goo Mouth", new Color(0.12f, 0.3f, 0.12f));
        var tongue = PrototypeBootstrap.CreateMaterial("Goo Tongue", new Color(0.95f, 0.4f, 0.5f));
        var body = GetComponent<Renderer>() != null ? GetComponent<Renderer>().sharedMaterial : white;
        // Only the runtime copy; in edit mode this could be a shared project material.
        if (body != white && Application.isPlaying) MakeSeeThrough(body);

        // Teardrop tip and a little droplet on top.
        Part("Tip", face, PrimitiveType.Sphere, new Vector3(0f, h * 0.85f, -r * 0.1f), new Vector3(r * 0.7f, h * 0.7f, r * 0.7f), body);
        Part("Droplet", face, PrimitiveType.Sphere, new Vector3(r * 0.25f, h * 1.35f, -r * 0.1f), Vector3.one * r * 0.18f, body);

        normal = new GameObject("Face_Normal");
        normal.transform.SetParent(face, false);
        // Narrowed slit pupils and heavy brows slanting down to the middle.
        Eye(normal.transform, -0.34f, r, h, front, 0.42f, glow, black, 0.2f, default, 2.6f);
        Eye(normal.transform, 0.34f, r, h, front, 0.42f, glow, black, 0.2f, default, 2.6f);
        foreach (var side in new[] { -1f, 1f })
        {
            var brow = Part("Brow", normal.transform, PrimitiveType.Cube, new Vector3(side * r * 0.34f, h * 0.34f, front + 0.05f),
                new Vector3(r * 0.46f, h * 0.07f, 0.08f), black);
            brow.localRotation = Quaternion.Euler(0f, 0f, side * 22f);
        }
        Part("Mouth", normal.transform, PrimitiveType.Cube, new Vector3(0f, -h * 0.22f, front), new Vector3(r * 0.4f, h * 0.05f, 0.05f), mouthColor);
        // A soft yellow light from the eyes.
        var eyeLight = new GameObject("Eye_Glow").AddComponent<Light>();
        eyeLight.transform.SetParent(normal.transform, false);
        eyeLight.transform.localPosition = new Vector3(0f, h * 0.12f, front + r * 0.35f);
        eyeLight.type = LightType.Point;
        eyeLight.color = new Color(1f, 0.8f, 0.2f);
        eyeLight.range = r * 1.6f;
        eyeLight.intensity = 1.2f;
        eyeLight.shadows = LightShadows.None;

        silly = new GameObject[3];
        // Squint: > <
        silly[0] = new GameObject("Face_Squint");
        silly[0].transform.SetParent(face, false);
        foreach (var side in new[] { -1f, 1f })
            foreach (var tilt in new[] { 30f, -30f })
            {
                var bar = Part("Squint", silly[0].transform, PrimitiveType.Cube,
                    new Vector3(side * r * 0.32f, h * 0.12f + tilt / 30f * h * 0.05f, front), new Vector3(r * 0.24f, h * 0.05f, 0.05f), black);
                bar.localRotation = Quaternion.Euler(0f, 0f, side * tilt);
            }
        Part("Grit", silly[0].transform, PrimitiveType.Cube, new Vector3(0f, -h * 0.22f, front), new Vector3(r * 0.35f, h * 0.08f, 0.05f), mouthColor);
        // Shocked: O O with an open O mouth.
        silly[1] = new GameObject("Face_Shocked");
        silly[1].transform.SetParent(face, false);
        Eye(silly[1].transform, -0.32f, r, h, front, 0.42f, glow, black, 0.35f);
        Eye(silly[1].transform, 0.32f, r, h, front, 0.42f, glow, black, 0.35f);
        Part("O_Mouth", silly[1].transform, PrimitiveType.Sphere, new Vector3(0f, -h * 0.28f, front), new Vector3(r * 0.2f, h * 0.26f, 0.1f), mouthColor);
        // Derp: mismatched eyes looking different ways, tongue out.
        silly[2] = new GameObject("Face_Derp");
        silly[2].transform.SetParent(face, false);
        Eye(silly[2].transform, -0.3f, r, h, front, 0.38f, glow, black, 0.4f, new Vector2(-0.4f, 0.3f));
        Eye(silly[2].transform, 0.34f, r, h, front, 0.22f, glow, black, 0.5f, new Vector2(0.4f, -0.3f));
        Part("Grin", silly[2].transform, PrimitiveType.Cube, new Vector3(0f, -h * 0.2f, front), new Vector3(r * 0.4f, h * 0.05f, 0.05f), mouthColor);
        Part("Tongue", silly[2].transform, PrimitiveType.Sphere, new Vector3(r * 0.1f, -h * 0.32f, front), new Vector3(r * 0.14f, h * 0.2f, 0.12f), tongue);

        BuildIntroFaces(r, h, front, white, glow, black, mouthColor, tongue);
        ShowFace(-1);
        enemy.AttachExtraRenderers(face.GetComponentsInChildren<Renderer>(true));
    }

    private void OnDestroy()
    {
        if (enemy != null)
        {
            enemy.Damaged -= OnDamaged;
            enemy.Defeated -= OnDefeated;
        }
    }

    /// <summary>Goo bursts into little bits of goo (the boss object itself is removed right after).</summary>
    private void OnDefeated()
    {
        PrototypeGooExplosion.Spawn(transform.parent, transform.position, baseScale, new Color(0.25f, 0.78f, 0.35f));
    }

    private void OnDamaged()
    {
        if (silly == null) return;
        sillyIndex = (sillyIndex + 1 + Random.Range(0, silly.Length - 1)) % silly.Length;
        ShowFace(sillyIndex);
        faceTimer = faceSeconds;
        squashTimer = squashSeconds;
    }

    private void Update()
    {
        if (silly == null || PrototypeGameUI.IsGamePaused) return;
        if (faceTimer > 0f)
        {
            faceTimer -= Time.deltaTime;
            if (faceTimer <= 0f) ShowFace(-1);
        }

        // Squash-and-stretch wobble after a hit.
        var squash = 0f;
        if (squashTimer > 0f)
        {
            squashTimer -= Time.deltaTime;
            squash = Mathf.Sin((1f - squashTimer / squashSeconds) * Mathf.PI * 2f) * 0.18f * (squashTimer / squashSeconds);
        }
        // Squeeze thin (and a bit taller) to fit through one-tile corridors.
        var cell = PrototypeLevelGenerator.WorldToGrid(transform.position);
        var corridor = (!enemy.IsWalkableCell(cell + Vector2Int.right) && !enemy.IsWalkableCell(cell + Vector2Int.left))
                    || (!enemy.IsWalkableCell(cell + Vector2Int.up) && !enemy.IsWalkableCell(cell + Vector2Int.down));
        squeeze = Mathf.MoveTowards(squeeze, corridor ? 0.42f : 1f, Time.deltaTime * 2.5f);
        var stretch = 1f + (1f - squeeze) * 0.45f;
        transform.localScale = new Vector3(baseScale.x * (1f + squash) * squeeze, baseScale.y * (1f - squash) * stretch, baseScale.z * (1f + squash) * squeeze);
    }

    private void ShowFace(int index)
    {
        normal.SetActive(index < 0);
        for (var i = 0; i < silly.Length; i++) silly[i].SetActive(i == index);
        if (cute != null) cute.SetActive(false);
        if (scary != null) scary.SetActive(false);
    }

    public enum IntroFace { Normal, Cute, Scary }

    /// <summary>The boss intro's faces: big sparkly eyes and blush, then slit eyes and a fanged maw.</summary>
    public void SetIntroFace(IntroFace kind)
    {
        if (normal == null) return;
        ShowFace(-1);
        if (kind == IntroFace.Normal) return;
        normal.SetActive(false);
        (kind == IntroFace.Cute ? cute : scary).SetActive(true);
    }

    /// <summary>Scales the body for the intro (squishy bounce, menacing stretch); normal play overwrites it.</summary>
    public void SetIntroScale(float squashX, float stretchY) =>
        transform.localScale = new Vector3(baseScale.x * squashX, baseScale.y * stretchY, baseScale.z * squashX);

    private void BuildIntroFaces(float r, float h, float front, Material white, Material glow, Material black, Material mouthColor, Material tongue)
    {
        var blush = PrototypeBootstrap.CreateMaterial("Goo Blush", new Color(1f, 0.55f, 0.7f));
        cute = new GameObject("Face_Cute");
        cute.transform.SetParent(face, false);
        foreach (var side in new[] { -1f, 1f })
        {
            // Big round shiny eyes: dark, with two white highlights.
            var center = new Vector3(side * r * 0.32f, h * 0.1f, front);
            Part("Eye", cute.transform, PrimitiveType.Sphere, center, new Vector3(r * 0.42f, r * 0.5f, r * 0.2f), black);
            Part("Shine", cute.transform, PrimitiveType.Sphere, center + new Vector3(-r * 0.07f, r * 0.1f, r * 0.08f), Vector3.one * r * 0.15f, white);
            Part("Shine_Small", cute.transform, PrimitiveType.Sphere, center + new Vector3(r * 0.08f, -r * 0.1f, r * 0.08f), Vector3.one * r * 0.07f, white);
            Part("Blush", cute.transform, PrimitiveType.Sphere, new Vector3(side * r * 0.55f, -h * 0.1f, front * 0.97f), new Vector3(r * 0.22f, r * 0.11f, 0.06f), blush);
            // A little "w" smile.
            var smile = Part("Smile", cute.transform, PrimitiveType.Cube, new Vector3(side * r * 0.06f, -h * 0.2f, front), new Vector3(r * 0.13f, h * 0.035f, 0.05f), mouthColor);
            smile.localRotation = Quaternion.Euler(0f, 0f, side * -28f);
        }
        Part("Tongue_Tip", cute.transform, PrimitiveType.Sphere, new Vector3(0f, -h * 0.25f, front), new Vector3(r * 0.08f, h * 0.06f, 0.05f), tongue);

        scary = new GameObject("Face_Scary");
        scary.transform.SetParent(face, false);
        Eye(scary.transform, -0.34f, r, h, front, 0.44f, glow, black, 0.16f, default, 4f);
        Eye(scary.transform, 0.34f, r, h, front, 0.44f, glow, black, 0.16f, default, 4f);
        foreach (var side in new[] { -1f, 1f })
        {
            var brow = Part("Brow", scary.transform, PrimitiveType.Cube, new Vector3(side * r * 0.3f, h * 0.36f, front + 0.06f),
                new Vector3(r * 0.52f, h * 0.09f, 0.1f), black);
            brow.localRotation = Quaternion.Euler(0f, 0f, side * 34f);
        }
        // A wide gaping maw lined with fangs.
        Part("Maw", scary.transform, PrimitiveType.Sphere, new Vector3(0f, -h * 0.3f, front * 0.98f), new Vector3(r * 0.8f, h * 0.36f, 0.12f), black);
        for (var i = 0; i < 6; i++)
        {
            var x = (i - 2.5f) / 2.5f;
            var top = Part("Fang", scary.transform, PrimitiveType.Cube, new Vector3(x * r * 0.3f, -h * 0.17f, front + 0.04f), Vector3.one * r * 0.09f, white);
            top.localRotation = Quaternion.Euler(0f, 0f, 45f);
            top.localScale = new Vector3(r * 0.08f, r * 0.08f * (1f + (1f - Mathf.Abs(x)) * 0.8f), 0.04f);
            if (i % 2 == 0) continue;
            var bottom = Part("Fang_Low", scary.transform, PrimitiveType.Cube, new Vector3(x * r * 0.26f, -h * 0.43f, front + 0.04f), Vector3.one * r * 0.07f, white);
            bottom.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        var light = new GameObject("Scary_Glow").AddComponent<Light>();
        light.transform.SetParent(scary.transform, false);
        light.transform.localPosition = new Vector3(0f, 0f, front + r * 0.5f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.35f, 0.1f);
        light.range = r * 2.5f;
        light.intensity = 3f;
        light.shadows = LightShadows.None;
        cute.SetActive(false);
        scary.SetActive(false);
    }

    /// <summary>`slit` stretches the pupil tall and thin (1 is round).</summary>
    private static void Eye(Transform parent, float x, float r, float h, float front, float size, Material eye, Material black,
        float pupil = 0.55f, Vector2 look = default, float slit = 1f)
    {
        var center = new Vector3(x * r, h * 0.12f, front);
        Part("Eye", parent, PrimitiveType.Sphere, center, new Vector3(r * size, r * size * 1.1f, r * size * 0.5f), eye);
        var offset = new Vector3(look.x, look.y, 0f) * r * size * 0.25f;
        Part("Pupil", parent, PrimitiveType.Sphere, center + offset + Vector3.forward * r * size * 0.2f,
            new Vector3(r * size * pupil, Mathf.Min(r * size * 0.95f, r * size * pupil * 1.1f * slit), r * size * 0.3f), black);
    }

    /// <summary>Goo's body becomes a little see-through (its colour's alpha, set by the enemy, says how much).</summary>
    private static void MakeSeeThrough(Material material)
    {
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetFloat("_Smoothness", 0.8f);
        material.renderQueue = 3000;
    }

    private static Transform Part(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        PrototypeShowcase.RemoveObject(part.GetComponent<Collider>());
        return part.transform;
    }
}
