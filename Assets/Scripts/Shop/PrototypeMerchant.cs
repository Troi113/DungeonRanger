using UnityEngine;

/// <summary>The shopkeeper: a small hooded trader with a huge pack. Space opens the sell panel.</summary>
public sealed class PrototypeMerchant : PrototypeInteractable
{
    [SerializeField] private float swayDegrees = 3f;

    private Transform rig;
    private Transform hero;

    public override bool RequiresFacing => false;
    public override string InteractionPrompt => "Space: Sell to the merchant";

    public override void Interact(PrototypePlayerMovement player) => PrototypeShopPanel.Open(player.gameObject);

    public override bool CanInteract(PrototypePlayerMovement player)
    {
        if (player != null) hero = player.transform;
        return player != null;
    }

    public static void Create(Transform shop)
    {
        var merchant = new GameObject("Merchant");
        merchant.transform.SetParent(shop, false);
        var body = merchant.AddComponent<PrototypeMerchant>();
        body.rig = new GameObject("Rig").transform;
        body.rig.SetParent(merchant.transform, false);
        body.rig.localRotation = Quaternion.Euler(0f, 180f, 0f); // toward the camera

        var robe = PrototypeModelPaint.Get(new Color(0.16f, 0.34f, 0.36f));
        var trim = PrototypeModelPaint.Get(new Color(0.85f, 0.65f, 0.25f), 0.5f);
        var skin = PrototypeModelPaint.Get(new Color(0.55f, 0.7f, 0.45f));
        var leather = PrototypeModelPaint.Get(new Color(0.42f, 0.27f, 0.15f));
        var eyes = PrototypeModelPaint.Get(new Color(1f, 0.9f, 0.4f), new Color(1f, 0.8f, 0.3f), 0.5f);
        void Part(PrimitiveType type, Vector3 at, Vector3 size, Material paint, Vector3 turn = default) =>
            PrototypeModelPaint.Part(body.rig, type, at, size, paint, Quaternion.Euler(turn));

        for (var i = 0; i < 3; i++)
            Part(PrimitiveType.Cylinder, new Vector3(0f, 0.4f + i * 0.7f, 0f), new Vector3(1.9f - i * 0.3f, 0.38f, 1.7f - i * 0.3f), i == 0 ? trim : robe);
        Part(PrimitiveType.Cube, new Vector3(0f, 2.75f, 0.1f), new Vector3(0.9f, 0.8f, 0.85f), skin);
        Part(PrimitiveType.Cube, new Vector3(0f, 2.95f, -0.12f), new Vector3(1.15f, 1f, 0.9f), robe);
        Part(PrimitiveType.Cube, new Vector3(0f, 2.65f, 0.65f), new Vector3(0.24f, 0.24f, 0.5f), skin);
        Part(PrimitiveType.Sphere, new Vector3(-0.22f, 2.85f, 0.55f), new Vector3(0.18f, 0.18f, 0.1f), eyes);
        Part(PrimitiveType.Sphere, new Vector3(0.22f, 2.85f, 0.55f), new Vector3(0.18f, 0.18f, 0.1f), eyes);
        foreach (var side in new[] { -1f, 1f })
            Part(PrimitiveType.Cube, new Vector3(0.75f * side, 1.75f, 0.45f), new Vector3(0.36f, 0.36f, 1.1f), robe, new Vector3(18f, -22f * side, 0f));
        // The pack towers over them: bedroll, bags, a lantern.
        Part(PrimitiveType.Cube, new Vector3(0f, 2.3f, -1f), new Vector3(1.6f, 1.9f, 0.9f), leather);
        Part(PrimitiveType.Cylinder, new Vector3(0f, 3.5f, -1f), new Vector3(0.65f, 0.95f, 0.65f), trim, new Vector3(0f, 0f, 90f));
        Part(PrimitiveType.Sphere, new Vector3(0.95f, 1.9f, -0.9f), new Vector3(0.6f, 0.75f, 0.6f), trim);
        Part(PrimitiveType.Cube, new Vector3(-1f, 2.7f, -0.7f), new Vector3(0.34f, 0.5f, 0.34f), eyes);

        var lamp = new GameObject("Shop_Lantern").AddComponent<Light>();
        lamp.transform.SetParent(merchant.transform, false);
        lamp.transform.localPosition = new Vector3(0f, 4f, 0f);
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.82f, 0.5f);
        lamp.intensity = 3f;
        lamp.range = 14f;
        lamp.shadows = LightShadows.None;
    }

    private void Update()
    {
        // Turns to whoever is shopping, swaying under the pack.
        if (hero == null) return;
        var toHero = hero.position - transform.position;
        toHero.y = 0f;
        if (toHero.sqrMagnitude < 0.1f) return;
        rig.localRotation = Quaternion.RotateTowards(rig.localRotation,
            Quaternion.LookRotation(toHero) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * swayDegrees), 180f * Time.deltaTime);
    }
}
