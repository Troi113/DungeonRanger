using UnityEngine;

// The ember halls' creatures. All face +Z. Original work (generated in code).

public sealed class PrototypeGloomHoundModel : PrototypeCreatureModel
{
    public override string Id => "gloom_hound";

    protected override void Build(Transform rig)
    {
        var hide = Paint(new Color(0.15f, 0.1f, 0.13f));
        var ember = Glow(new Color(1f, 0.3f, 0.1f));
        Box(rig, new Vector3(0f, 1.95f, -0.2f), new Vector3(1.1f, 1.1f, 2.7f), hide, -4f);
        Box(rig, new Vector3(0f, 2.2f, 0.85f), new Vector3(1.35f, 1.35f, 1.1f), hide);
        Head(rig, 2.75f, 0.95f, hide, ember, 0.2f, 1.65f);
        Box(rig, new Vector3(0f, 2.55f, 2.4f), new Vector3(0.55f, 0.45f, 0.85f), hide);
        Box(rig, new Vector3(0f, 2.3f, 2.35f), new Vector3(0.45f, 0.1f, 0.75f), ember);
        for (var i = 0; i < 5; i++) Box(rig, new Vector3(0f, 2.75f - i * 0.05f, 0.9f - i * 0.5f), new Vector3(0.16f, 0.6f, 0.3f), ember, -30f);
        foreach (var side in Sides)
        {
            Box(rig, new Vector3(0.34f * side, 3.4f, 1.45f), new Vector3(0.24f, 0.55f, 0.16f), hide, -10f);
            Box(rig, new Vector3(0.48f * side, 0.85f, 0.95f), new Vector3(0.36f, 1.7f, 0.42f), hide);
            Box(rig, new Vector3(0.48f * side, 0.85f, -1.2f), new Vector3(0.4f, 1.7f, 0.5f), hide, 6f);
        }
        Box(rig, new Vector3(0f, 2.4f, -2f), new Vector3(0.18f, 0.18f, 1.3f), hide, 25f);
    }
}

public sealed class PrototypeHollowEyeModel : PrototypeCreatureModel
{
    public override string Id => "hollow_eye";

    protected override void Build(Transform rig)
    {
        var flesh = Paint(new Color(0.72f, 0.62f, 0.58f), 0.4f);
        var iris = Glow(new Color(1f, 0.12f, 0.15f), 1.8f);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.9f, 0f), Vector3.one * 2.1f, flesh);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.9f, 0.62f), new Vector3(1.25f, 1.25f, 0.95f), iris);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.9f, 0.98f), new Vector3(0.38f, 0.85f, 0.36f), Paint(Black, 0.7f));
        Box(rig, new Vector3(0f, 3.72f, 0.45f), new Vector3(1.7f, 0.42f, 1.15f), Paint(new Color(0.35f, 0.16f, 0.18f)), 24f);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * 60f * Mathf.Deg2Rad;
            Box(rig, new Vector3(Mathf.Cos(angle) * 0.55f, 1.35f - (i % 2) * 0.2f, Mathf.Sin(angle) * 0.5f - 0.15f), new Vector3(0.18f, 1.4f, 0.18f), Paint(new Color(0.42f, 0.2f, 0.22f)), Mathf.Sin(angle) * 14f, 0f, -Mathf.Cos(angle) * 14f);
        }
    }
}

public sealed class PrototypeCinderFiendModel : PrototypeCreatureModel
{
    public override string Id => "cinder_fiend";

    protected override void Build(Transform rig)
    {
        var skin = Paint(new Color(0.42f, 0.1f, 0.08f));
        var crust = Paint(new Color(0.13f, 0.08f, 0.08f));
        var lava = Glow(new Color(1f, 0.42f, 0.06f), 1.8f);
        Limbs(rig, crust, skin, 0.6f, 1.8f, 0.62f, 1.4f, 3.8f, 1.8f);
        Box(rig, new Vector3(0f, 2.75f, 0f), new Vector3(2f, 2.1f, 1.25f), skin, 10f);
        Box(rig, new Vector3(0f, 3.7f, 0.05f), new Vector3(2.5f, 0.55f, 1.4f), crust, 10f);
        Box(rig, new Vector3(0f, 2.6f, 0.62f), new Vector3(0.18f, 1.5f, 0.12f), lava, 10f, 0f, 12f);
        Box(rig, new Vector3(0.4f, 2.9f, 0.66f), new Vector3(0.14f, 0.8f, 0.12f), lava, 10f, 0f, -40f);
        Head(rig, 4.5f, 1f, skin, lava, 0.22f, 0.2f);
        foreach (var side in Sides)
        {
            Box(rig, new Vector3(0.6f * side, 5.1f, 0.15f), new Vector3(0.24f, 0.8f, 0.24f), crust, 0f, 0f, -32f * side);
            Box(rig, new Vector3(0.85f * side, 5.65f, 0.15f), new Vector3(0.18f, 0.6f, 0.18f), Paint(Bone), 0f, 0f, 8f * side);
            Part(rig, PrimitiveType.Sphere, new Vector3(1.4f * side, 1.85f, 0.4f), Vector3.one * 0.72f, lava);
        }
    }
}
