using UnityEngine;

/// <summary>The merchant: a small hooded trader under a towering pack.</summary>
public sealed class PrototypeMerchantModel : PrototypeHumanoidModel
{
    public override string Id => "merchant";
    protected override float Size => 0.85f;
    protected override bool HasLegs => false;

    protected override Frame Shape()
    {
        var robe = Paint(0.16f, 0.34f, 0.36f);
        var frame = Frame.Person(robe, robe, robe, robe, Paint(0.55f, 0.7f, 0.45f));
        frame.Hip = 1.2f;
        frame.Torso = 1.4f;
        frame.Hunch = 10f;
        return frame;
    }

    protected override void Dress()
    {
        var robe = Paint(0.16f, 0.34f, 0.36f);
        var gold = Paint(0.85f, 0.65f, 0.25f, 0.6f);
        var skin = Paint(0.55f, 0.7f, 0.45f);
        var leather = Paint(0.42f, 0.27f, 0.15f);
        var lantern = Glow(new Color(1f, 0.8f, 0.35f), 1.6f);
        Robe(robe, gold, 1f, 1.3f);
        Belt(0.53f, 0.05f, 0.72f, leather, gold);
        Ball(Torso, leather, V(0.52f, 0f, 0.28f), V(0.36f, 0.42f, 0.3f));
        Ball(Head, skin, V(0f, 0.38f, 0.1f), V(0.78f, 0.82f, 0.72f));
        Tube(Head, skin, P(0f, 0.36f, 0.38f, 0.12f), P(0f, 0.28f, 0.68f, 0.1f), P(0f, 0.18f, 0.82f, 0.07f));
        Eyes(Head, lantern, V(0f, 0.48f, 0.42f), 0.17f, 0.12f);
        Hood(robe, 0.9f);
        // The pack: a stuffed frame, a bedroll on top, pouches and a lamp.
        Block(Torso, leather, V(0f, 0.95f, -1f), V(1.5f, 1.8f, 0.9f), 0.28f);
        Block(Torso, Paint(0.33f, 0.2f, 0.11f), V(0f, 1.45f, -1.05f), V(1.56f, 0.5f, 0.98f), 0.2f);
        LatheTurned(Torso, Paint(0.62f, 0.3f, 0.22f), V(0f, 2.15f, -1f), V(0f, 0f, 90f), V(0f, -0.92f), V(0.3f, -0.9f), V(0.36f, -0.7f), V(0.36f, 0.7f), V(0.3f, 0.9f), V(0f, 0.92f));
        foreach (var side in Sides)
        {
            Lathe(Torso, gold, V(0.5f * side, 2.15f, -1f), Vector2.one, V(0.36f, -0.06f), V(0.4f, 0f), V(0.36f, 0.06f));
            Ball(Torso, leather, V(0.85f * side, 0.55f, -1f), V(0.5f, 0.7f, 0.6f));
            Thin(Torso, Paint(0.33f, 0.2f, 0.11f), P(0.45f * side, 1.7f, -0.7f, 0.07f), P(0.5f * side, 1.35f, 0.3f, 0.07f), P(0.55f * side, 0.4f, -0.4f, 0.07f));
        }
        Thin(Torso, gold, P(-0.75f, 1.9f, -0.8f, 0.04f), P(-1.1f, 2f, -0.5f, 0.04f), P(-1.12f, 1.8f, -0.45f, 0.03f));
        Lathe(Torso, lantern, V(-1.12f, 1.5f, -0.45f), Vector2.one, V(0f, -0.2f), V(0.17f, -0.16f), V(0.19f, 0.05f), V(0.08f, 0.24f));
        Lathe(Torso, gold, V(-1.12f, 1.5f, -0.45f), Vector2.one, V(0.2f, 0.12f), V(0.13f, 0.28f), V(0f, 0.32f));
    }
}

/// <summary>Sad Ghost: a pale ranger's shroud with a drooping light.</summary>
public sealed class PrototypeGhostModel : PrototypeShroudModel
{
    public override string Id => "ghost";
    protected override Material Cloth => PrototypeModelPaint.Get(new Color(0.7f, 0.85f, 0.95f), new Color(0.12f, 0.2f, 0.28f), 0.3f);
    protected override Material Inside => Paint(0.25f, 0.38f, 0.5f);
    protected override Material Light => Glow(new Color(0.85f, 0.97f, 1f), 1.6f);
    protected override Material Hand => Cloth;

    protected override void Dress()
    {
        // Sad brows, and a broken bow on the back.
        foreach (var side in Sides) Ball(Head, Cloth, V(0.17f * side, 0.62f, 0.4f), V(0.24f, 0.07f, 0.1f), 0f, 0f, -24f * side);
        Thin(Root, Paint(0.5f, 0.6f, 0.65f), P(-0.7f, 1.4f, -0.6f, 0.04f), P(-0.45f, 2.1f, -0.85f, 0.06f), P(0f, 2.6f, -0.8f, 0.04f));
    }
}

/// <summary>Old Wandmaker: stooped, long white beard, a crooked pointed hat and a staff to lean on.</summary>
public sealed class PrototypeWandmakerModel : PrototypeHumanoidModel
{
    public override string Id => "wandmaker";
    protected override float Size => 0.85f;
    protected override bool HasLegs => false;

    protected override Frame Shape()
    {
        var robe = Paint(0.36f, 0.26f, 0.5f);
        var frame = Frame.Person(robe, robe, robe, robe, Paint(0.8f, 0.62f, 0.5f));
        frame.Hip = 1.45f;
        frame.Chest = 0.62f;
        frame.Shoulder = 0.68f;
        frame.Hunch = 16f;
        return frame;
    }

    protected override void Dress()
    {
        var robe = Paint(0.36f, 0.26f, 0.5f);
        var hat = Paint(0.27f, 0.19f, 0.4f);
        var gold = Paint(Brass, 0.6f);
        var skin = Paint(0.8f, 0.62f, 0.5f);
        var white = Paint(0.92f, 0.91f, 0.88f);
        Robe(robe, gold, 0.98f, 1.5f);
        Belt(0.52f, 0.05f, 0.72f, Paint(Leather), gold);
        Color[] tips = { new(1f, 0.45f, 0.15f), new(0.5f, 0.8f, 1f), new(0.6f, 1f, 0.35f) };
        for (var i = 0; i < 3; i++) // wands in the belt
        {
            Thin(Torso, Paint(Wood), P(-0.42f + i * 0.13f, -0.25f, 0.42f, 0.035f), P(-0.5f + i * 0.13f, 0.4f, 0.46f, 0.04f));
            Bead(Torso, Glow(tips[i]), V(-0.51f + i * 0.13f, 0.47f, 0.46f), 0.13f);
        }
        Ball(Head, skin, V(0f, 0.36f, 0.02f), V(0.76f, 0.84f, 0.76f));
        Ball(Head, skin, V(0f, 0.32f, 0.44f), V(0.18f, 0.22f, 0.26f));
        Eyes(Head, Paint(Black, 0.8f), V(0f, 0.46f, 0.36f), 0.16f, 0.09f);
        foreach (var side in Sides)
        {
            Ball(Head, white, V(0.17f * side, 0.58f, 0.38f), V(0.26f, 0.1f, 0.14f), 0f, 0f, -10f * side);
            LatheTurned(Head, gold, V(0.16f * side, 0.45f, 0.42f), V(90f, 0f, 0f), V(0.1f, -0.015f), V(0.125f, 0f), V(0.1f, 0.015f)); // spectacles
            Ball(Head, white, V(0.36f * side, 0.34f, -0.05f), V(0.2f, 0.6f, 0.5f));
        }
        Beard(white, 0.72f, 1.5f, V(0f, 0.1f, 0.34f));
        Lathe(Head, hat, V(0f, 0.66f, -0.03f), Vector2.one, V(0f, 0f), V(0.92f, -0.06f), V(0.95f, 0f), V(0.5f, 0.1f), V(0.42f, 0.3f));
        Tube(Head, hat, P(0f, 0.86f, -0.04f, 0.4f), P(0.05f, 1.3f, -0.1f, 0.26f), P(0.02f, 1.7f, -0.3f, 0.14f), P(-0.12f, 1.85f, -0.65f, 0.03f));
        Lathe(Head, gold, V(0f, 0.82f, -0.03f), Vector2.one, V(0.43f, -0.08f), V(0.47f, 0f), V(0.42f, 0.08f));
        var staff = Joint("Staff", HandAt.x + 0.05f, HandAt.y, HandAt.z + 0.05f, ArmRight);
        Tube(staff, Paint(Wood), P(0f, -1.35f, 0.05f, 0.07f), P(0.05f, 0f, 0f, 0.08f), P(-0.05f, 1.3f, 0f, 0.08f), P(0.12f, 1.8f, 0f, 0.09f), P(0.36f, 1.72f, 0f, 0.07f), P(0.32f, 1.46f, 0f, 0.04f));
        Ball(staff, Glow(new Color(0.8f, 0.6f, 1f)), V(0.14f, 1.52f, 0f), 0.24f);
    }
}

/// <summary>Troll Blacksmith: broad, green, tusked, in a scorched apron, with a hammer over an anvil.</summary>
public sealed class PrototypeBlacksmithModel : PrototypeHumanoidModel
{
    public override string Id => "blacksmith";
    protected override float Size => 0.92f;

    private static readonly Color Skin = new(0.36f, 0.5f, 0.34f);

    protected override Frame Shape()
    {
        var skin = Paint(Skin);
        var frame = Frame.Person(Paint(0.3f, 0.24f, 0.2f), Paint(Leather), skin, skin, skin);
        frame.Hip = 1.45f;
        frame.HipWidth = 0.42f;
        frame.Chest = 1f;
        frame.Waist = 0.82f;
        frame.Depth = 0.8f;
        frame.Shoulder = 1.08f;
        frame.LegRadius = 0.34f;
        frame.ArmRadius = 0.31f;
        frame.Hunch = 10f;
        return frame;
    }

    protected override void Dress()
    {
        var skin = Paint(Skin);
        var apron = Paint(0.3f, 0.18f, 0.11f);
        var iron = Paint(DarkIron, 0.6f);
        var hot = Glow(new Color(1f, 0.45f, 0.1f), 2f);
        Lathe(Torso, apron, Vector3.zero, new Vector2(1f, 0.84f), V(0.94f, -0.8f), V(0.88f, -0.4f), V(0.85f, 0.1f), V(0.85f, 0.4f));
        Block(Torso, apron, V(0f, 0.8f, 0.72f), V(1f, 1f, 0.2f), 0.09f, -6f);
        Belt(0.86f, 0.05f, 0.84f, Paint(Leather), iron);
        foreach (var side in Sides) Thin(Torso, apron, P(0.4f * side, 1.2f, 0.72f, 0.07f), P(0.5f * side, 1.62f, 0.1f, 0.07f), P(0.35f * side, 1.1f, -0.75f, 0.07f));
        Ball(Head, skin, V(0f, 0.32f, 0.06f), V(1f, 0.92f, 0.94f));
        Block(Head, skin, V(0f, 0.05f, 0.24f), V(0.88f, 0.42f, 0.7f), 0.18f);
        Tube(Head, skin, P(0f, 0.4f, 0.48f, 0.13f), P(0f, 0.26f, 0.74f, 0.15f), P(0f, 0.12f, 0.8f, 0.1f));
        Ball(Head, skin, V(0f, 0.56f, 0.4f), V(0.82f, 0.18f, 0.28f));
        Eyes(Head, Glow(new Color(1f, 0.85f, 0.3f), 0.7f), V(0f, 0.43f, 0.48f), 0.24f, 0.13f);
        Lathe(Head, iron, V(0f, 0.74f, 0f), Vector2.one, V(0.44f, -0.1f), V(0.4f, 0.06f), V(0.2f, 0.16f), V(0f, 0.18f)); // goggles' cap
        foreach (var side in Sides)
        {
            Tube(Head, skin, P(0.45f * side, 0.38f, 0f, 0.13f), P(0.75f * side, 0.46f, -0.08f, 0.1f), P(1f * side, 0.62f, -0.15f, 0.02f));
            Spike(Head, Paint(Bone), V(0.28f * side, 0.05f, 0.56f), V(0.34f * side, 0.42f, 0.66f), 0.09f);
            Lathe(side < 0f ? ArmLeft : ArmRight, Paint(Leather), HandAt + V(0.02f * side, 0.32f, -0.12f), Vector2.one, V(0.28f, -0.2f), V(0.3f, 0f), V(0.32f, 0.2f));
        }
        var hammer = Joint("Hammer", HandAt.x, HandAt.y, HandAt.z, ArmRight);
        Tube(hammer, Paint(Wood), P(0f, 0f, -0.3f, 0.07f), P(0f, 0f, 0.95f, 0.08f));
        Block(hammer, iron, V(0f, 0f, 1f), V(0.38f, 0.8f, 0.4f), 0.08f);
        // The anvil stands beside him, a blade still glowing on it.
        LatheTurned(Root, Paint(Wood), V(1.9f, 0f, 0.7f), Vector3.zero, V(0f, 0f), V(0.52f, 0f), V(0.5f, 0.6f), V(0f, 0.62f));
        Block(Root, iron, V(1.9f, 0.78f, 0.7f), V(0.7f, 0.4f, 0.5f), 0.1f);
        Block(Root, iron, V(1.9f, 1.1f, 0.7f), V(1.3f, 0.3f, 0.55f), 0.09f);
        Spike(Root, iron, V(2.5f, 1.12f, 0.7f), V(3f, 1.2f, 0.7f), 0.2f);
        Block(Root, hot, V(1.8f, 1.29f, 0.7f), V(1f, 0.06f, 0.16f), 0.025f, 0f, 20f);
    }
}
