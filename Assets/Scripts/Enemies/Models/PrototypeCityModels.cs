using UnityEngine;

// The sunken city's creatures. All face +Z. Original work (generated in code).

public sealed class PrototypeEmberWispModel : PrototypeCreatureModel
{
    public override string Id => "ember_wisp";

    protected override void Build(Transform rig)
    {
        var core = Glow(new Color(1f, 0.85f, 0.4f), 2.4f);
        var flame = Glow(new Color(1f, 0.42f, 0.08f), 1.5f);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.5f, 0f), Vector3.one * 1.05f, core);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * 60f * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(angle) * 0.6f, 2.65f + (i % 2) * 0.35f, Mathf.Sin(angle) * 0.6f);
            Box(rig, at, new Vector3(0.45f, 1.1f, 0.45f), flame, 14f, i * 60f, 12f);
        }
        Box(rig, new Vector3(0f, 3.65f, 0f), new Vector3(0.4f, 1f, 0.4f), flame, 0f, 45f, 8f);
        Box(rig, new Vector3(0f, 1.6f, 0f), new Vector3(0.3f, 0.8f, 0.3f), flame, 0f, 45f);
        foreach (var side in Sides) Part(rig, PrimitiveType.Sphere, new Vector3(0.22f * side, 2.6f, 0.5f), new Vector3(0.2f, 0.3f, 0.14f), Paint(Black));
    }
}

public sealed class PrototypeClaySentryModel : PrototypeCreatureModel
{
    public override string Id => "clay_sentry";

    protected override void Build(Transform rig)
    {
        var clay = Paint(new Color(0.62f, 0.38f, 0.25f));
        var pale = Paint(new Color(0.76f, 0.52f, 0.36f));
        var rune = Glow(new Color(0.3f, 0.95f, 0.9f));
        Limbs(rig, clay, pale, 0.72f, 1.6f, 0.68f, 1.5f, 3.75f, 1.9f);
        Box(rig, new Vector3(0f, 2.75f, 0f), new Vector3(2.2f, 2.3f, 1.35f), clay);
        Box(rig, new Vector3(0f, 3.7f, 0f), new Vector3(2.7f, 0.5f, 1.5f), pale);
        Box(rig, new Vector3(0f, 2.9f, 0.7f), new Vector3(0.7f, 0.7f, 0.08f), rune, 0f, 0f, 45f);
        Box(rig, new Vector3(0f, 2.9f, 0.73f), new Vector3(0.36f, 0.36f, 0.08f), clay, 0f, 0f, 45f);
        Head(rig, 4.5f, 0.95f, pale, rune, 0.24f);
    }
}

public sealed class PrototypeHexerModel : PrototypeCreatureModel
{
    public override string Id => "hexer";

    protected override void Build(Transform rig)
    {
        var robe = Paint(new Color(0.32f, 0.16f, 0.44f));
        var trim = Paint(Brass, 0.5f);
        var glow = Glow(new Color(0.8f, 0.4f, 1f));
        for (var i = 0; i < 4; i++) // a stepped, widening robe
            Part(rig, PrimitiveType.Cylinder, new Vector3(0f, 0.45f + i * 0.8f, 0f), new Vector3(1.9f - i * 0.28f, 0.42f, 1.7f - i * 0.28f), i == 0 ? trim : robe);
        Limbs(rig, null, robe, 0f, 0f, 0.36f, 0.85f, 3.35f, 1.45f);
        Head(rig, 4f, 0.85f, Paint(new Color(0.42f, 0.52f, 0.5f)), glow, 0.2f);
        Part(rig, PrimitiveType.Cylinder, new Vector3(0f, 4.5f, 0f), new Vector3(1.6f, 0.07f, 1.6f), robe);
        for (var i = 0; i < 3; i++) Part(rig, PrimitiveType.Cylinder, new Vector3(0f, 4.8f + i * 0.42f, -0.06f * i), new Vector3(0.9f - i * 0.28f, 0.24f, 0.9f - i * 0.28f), robe);
        Part(rig, PrimitiveType.Cylinder, new Vector3(1f, 2.5f, 0.75f), new Vector3(0.14f, 2.3f, 0.14f), Paint(new Color(0.3f, 0.2f, 0.12f)));
        Part(rig, PrimitiveType.Sphere, new Vector3(1f, 5f, 0.75f), Vector3.one * 0.55f, glow);
    }
}
