using UnityEngine;

// The bosses below the sewers. All face +Z. Original work (generated in code).

/// <summary>A bigger cell keeper with an iron mask, a cage on the back and a trailing chain.</summary>
public sealed class PrototypeTurnkeyModel : PrototypeCellKeeperModel
{
    public override string Id => "turnkey";
    protected override float Size => 1.55f;

    protected override void Build(Transform rig)
    {
        base.Build(rig);
        var iron = Paint(DarkIron, 0.5f);
        // Iron mask with one barred window, a cage on the back, and a trailing chain.
        Box(rig, new Vector3(0f, 4.15f, 0.1f), new Vector3(1.2f, 1.2f, 1.2f), iron);
        for (var i = 0; i < 4; i++) Box(rig, new Vector3(-0.33f + i * 0.22f, 4.22f, 0.74f), new Vector3(0.08f, 0.5f, 0.06f), Paint(Iron, 0.6f));
        Box(rig, new Vector3(0f, 4.22f, 0.7f), new Vector3(0.85f, 0.42f, 0.03f), Glow(new Color(1f, 0.55f, 0.15f)));
        for (var i = 0; i < 5; i++) Box(rig, new Vector3(-0.8f + i * 0.4f, 3.3f, -1.35f), new Vector3(0.09f, 2.3f, 0.09f), iron);
        Box(rig, new Vector3(0f, 4.45f, -1.2f), new Vector3(1.9f, 0.14f, 0.9f), iron);
        Box(rig, new Vector3(0f, 2.15f, -1.2f), new Vector3(1.9f, 0.14f, 0.9f), iron);
        for (var i = 0; i < 6; i++) Box(rig, new Vector3(-1.4f - i * 0.05f, 2.1f - i * 0.32f, 0.6f + i * 0.1f), new Vector3(0.26f, 0.34f, 0.12f), Paint(Iron, 0.6f), 0f, i * 90f);
        KeyRing(rig, new Vector3(0.95f, 1.75f, 0.85f), 0.8f);
    }
}

/// <summary>A bigger stone brute with crystals growing from its shoulders.</summary>
public sealed class PrototypeOldRumbleModel : PrototypeStoneBruteModel
{
    public override string Id => "old_rumble";
    protected override float Size => 1.55f;
    protected override Color GlowColor => new(1f, 0.5f, 0.12f);

    protected override void Shoulder(Transform rig, float side, Material glow)
    {
        for (var i = 0; i < 3; i++)
            Box(rig, new Vector3((1.3f + i * 0.3f) * side, 3.95f - i * 0.12f, -0.25f + i * 0.15f), new Vector3(0.26f, 1f - i * 0.2f, 0.26f), glow, -12f, 45f, -(15f + i * 14f) * side);
    }
}

public sealed class PrototypeBrassMagistrateModel : PrototypeCreatureModel
{
    public override string Id => "brass_magistrate";

    protected override void Build(Transform rig)
    {
        rig.localScale = Vector3.one * 1.5f;
        var brass = Paint(Brass, 0.55f);
        var robe = Paint(new Color(0.36f, 0.08f, 0.1f));
        var glow = Glow(new Color(1f, 0.85f, 0.35f), 1.8f);
        for (var i = 0; i < 4; i++)
            Part(rig, PrimitiveType.Cylinder, new Vector3(0f, 0.4f + i * 0.7f, 0f), new Vector3(2.4f - i * 0.3f, 0.36f, 2.2f - i * 0.3f), i % 2 == 0 ? robe : Paint(new Color(0.25f, 0.05f, 0.07f)));
        Limbs(rig, null, brass, 0f, 0f, 0.42f, 1.3f, 3.85f, 1.7f);
        Box(rig, new Vector3(0f, 3.4f, 0f), new Vector3(2f, 1.2f, 1.2f), brass);
        // A clock face in the chest.
        Part(rig, PrimitiveType.Cylinder, new Vector3(0f, 3.4f, 0.6f), new Vector3(1f, 0.06f, 1f), Paint(new Color(0.95f, 0.92f, 0.8f)), 90f);
        Box(rig, new Vector3(0f, 3.55f, 0.69f), new Vector3(0.08f, 0.36f, 0.04f), Paint(Black));
        Box(rig, new Vector3(0.13f, 3.4f, 0.69f), new Vector3(0.28f, 0.08f, 0.04f), Paint(Black));
        Head(rig, 4.65f, 0.95f, brass, glow, 0.24f);
        foreach (var side in Sides) // judge's wig in rolled brass
            for (var i = 0; i < 3; i++) Part(rig, PrimitiveType.Sphere, new Vector3(0.6f * side, 4.95f - i * 0.36f, -0.05f), Vector3.one * 0.44f, Paint(new Color(0.92f, 0.9f, 0.82f)));
        Box(rig, new Vector3(0f, 5.2f, -0.05f), new Vector3(1.1f, 0.3f, 1.05f), Paint(new Color(0.92f, 0.9f, 0.82f)));
        // Gavel.
        Part(rig, PrimitiveType.Cylinder, new Vector3(1.4f, 2.7f, 1f), new Vector3(0.16f, 1f, 0.16f), Paint(new Color(0.35f, 0.2f, 0.1f)), 50f);
        Part(rig, PrimitiveType.Cylinder, new Vector3(1.4f, 3.35f, 1.75f), new Vector3(0.7f, 0.65f, 0.7f), brass, -40f);
    }
}

public sealed class PrototypeUnlitModel : PrototypeCreatureModel
{
    public override string Id => "unlit";

    protected override void Build(Transform rig)
    {
        rig.localScale = Vector3.one * 1.5f;
        var dark = Paint(new Color(0.07f, 0.05f, 0.09f), 0.3f);
        var edge = Paint(new Color(0.18f, 0.1f, 0.2f));
        var glow = Glow(new Color(1f, 0.22f, 0.32f), 2f);
        for (var i = 0; i < 5; i++) // a ragged column of shadow that narrows to the shoulders
            Box(rig, new Vector3(0f, 0.75f + i * 0.68f, -0.1f), new Vector3(2f - i * 0.22f, 0.85f, 1.7f - i * 0.18f), i % 2 == 0 ? dark : edge, 0f, i * 17f);
        Box(rig, new Vector3(0f, 4.05f, 0f), new Vector3(2.4f, 0.55f, 1.2f), dark);
        // No face: a dead lantern where the head should be, one coal still burning in it.
        Box(rig, new Vector3(0f, 4.6f, 0.1f), new Vector3(1f, 0.12f, 1f), edge);
        Box(rig, new Vector3(0f, 5.65f, 0.1f), new Vector3(1.1f, 0.16f, 1.1f), edge);
        foreach (var x in Sides)
            foreach (var z in Sides) Box(rig, new Vector3(0.42f * x, 5.12f, 0.1f + 0.42f * z), new Vector3(0.1f, 0.95f, 0.1f), edge);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 5.05f, 0.1f), Vector3.one * 0.5f, glow);
        foreach (var side in Sides)
        {
            Box(rig, new Vector3(1.4f * side, 3.3f, 0.35f), new Vector3(0.34f, 1.7f, 0.34f), dark, -18f, 0f, 10f * side);
            for (var i = 0; i < 3; i++) Box(rig, new Vector3((1.4f + i * 0.14f) * side, 2.05f, 0.75f), new Vector3(0.09f, 1f, 0.09f), edge, -22f, 0f, (i * 9f - 6f) * side);
            for (var i = 0; i < 3; i++) Box(rig, new Vector3((0.9f + i * 0.5f) * side, 4.7f + i * 0.2f, -0.4f), new Vector3(0.18f, 1.2f - i * 0.2f, 0.18f), dark, -25f, 0f, -(18f + i * 14f) * side);
        }
    }
}
