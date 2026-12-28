using UnityEngine;

/// <summary>Skeleton: bare bones, a slack jaw and a notched sword.</summary>
public sealed class PrototypeSkeletonModel : PrototypeCreatureModel
{
    public override string Id => "skeleton";

    protected override void Build()
    {
        var bone = Paint(Bone, 0.25f);
        var dark = Paint(Black);
        var glow = Glow(new Color(0.4f, 0.8f, 1f));
        foreach (var side in Sides)
        {
            var leg = Joint(side < 0f ? "Leg_L" : "Leg_R", 0.28f * side, 1.75f, 0f);
            Thin(leg, bone, P(0f, 0f, 0f, 0.13f), P(0.02f * side, -0.2f, 0.02f, 0.085f), P(0.03f * side, -0.7f, 0.07f, 0.08f), P(0.03f * side, -0.85f, 0.08f, 0.13f));
            Thin(leg, bone, P(0.03f * side, -0.9f, 0.07f, 0.11f), P(0.02f * side, -1.1f, 0.04f, 0.07f), P(0f, -1.55f, 0f, 0.08f));
            Ball(leg, bone, V(0f, -1.65f, 0.16f), V(0.26f, 0.2f, 0.56f));
        }
        var torso = Joint("Torso", 0f, 1.75f, 0f, Root, 5f);
        Ball(torso, bone, V(0f, 0.02f, 0f), V(0.8f, 0.34f, 0.44f));
        for (var i = 0; i < 8; i++) Ball(torso, bone, V(0f, 0.2f + i * 0.18f, -0.1f), V(0.2f, 0.15f, 0.22f));
        for (var i = 0; i < 5; i++) // ribs
            foreach (var side in Sides)
            {
                var y = 0.62f + i * 0.17f;
                var wide = 0.38f + 0.05f * i - (i == 4 ? 0.08f : 0f);
                Thin(torso, bone, P(0.05f * side, y + 0.05f, -0.14f, 0.055f), P(wide * side, y, -0.05f, 0.055f), P(wide * 0.85f * side, y - 0.08f, 0.26f, 0.05f), P(0.07f * side, y - 0.06f, 0.36f, 0.045f));
            }
        Block(torso, bone, V(0f, 0.9f, 0.37f), V(0.16f, 0.75f, 0.08f), 0.04f);
        foreach (var side in Sides)
        {
            Thin(torso, bone, P(0.05f * side, 1.46f, 0.18f, 0.06f), P(0.62f * side, 1.48f, 0f, 0.075f));
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", 0.66f * side, 1.42f, 0f, torso);
            Ball(arm, bone, Vector3.zero, 0.28f);
            Thin(arm, bone, P(0f, 0f, 0f, 0.1f), P(0.07f * side, -0.6f, 0f, 0.07f), P(0.08f * side, -0.72f, 0.01f, 0.11f));
            Thin(arm, bone, P(0.08f * side, -0.76f, 0.02f, 0.09f), P(0.05f * side, -1.3f, 0.34f, 0.065f));
            Ball(arm, bone, V(0.05f * side, -1.42f, 0.4f), V(0.24f, 0.28f, 0.24f));
            if (side > 0f) Blade(arm, V(0.05f, -1.42f, 0.45f), 1.8f, Paint(0.5f, 0.45f, 0.42f, 0.4f), Paint(Leather));
        }
        var head = Joint("Head", 0f, 1.72f, 0.05f, torso);
        Ball(head, bone, V(0f, 0.46f, -0.02f), V(0.84f, 0.84f, 0.92f));
        Block(head, bone, V(0f, 0.2f, 0.28f), V(0.52f, 0.36f, 0.4f), 0.12f);
        foreach (var side in Sides)
        {
            Ball(head, dark, V(0.19f * side, 0.42f, 0.36f), V(0.27f, 0.28f, 0.2f));
            Bead(head, glow, V(0.19f * side, 0.42f, 0.44f), 0.1f);
        }
        Ball(head, dark, V(0f, 0.24f, 0.47f), V(0.12f, 0.15f, 0.08f));
        Block(head, bone, V(0f, -0.09f, 0.24f), V(0.46f, 0.14f, 0.4f), 0.06f, 10f); // jaw
        for (var i = 0; i < 6; i++) Block(head, bone, V(-0.17f + i * 0.068f, 0f, 0.46f), V(0.05f, 0.11f, 0.05f), 0.02f);
    }
}

/// <summary>Crazy Thief: hunched in a hood and scarf, a sack on the back and a knife in hand.</summary>
public class PrototypeThiefModel : PrototypeHumanoidModel
{
    public override string Id => "thief";

    protected virtual Color Cloth => new(0.24f, 0.27f, 0.36f);
    protected virtual Color Scarf => new(0.5f, 0.42f, 0.22f);

    protected override Frame Shape()
    {
        var frame = Frame.Person(Paint(0.2f, 0.18f, 0.17f), Paint(Leather), Paint(Cloth), Paint(Cloth), Paint(0.72f, 0.54f, 0.42f));
        frame.Hunch = 16f;
        frame.Chest = 0.64f;
        frame.LegRadius = 0.2f;
        frame.ArmRadius = 0.17f;
        return frame;
    }

    protected override void Dress()
    {
        var cloth = Paint(Cloth * 0.85f);
        Belt(0.5f, 0.12f, 0.7f, Paint(Leather), Paint(Brass, 0.6f));
        Hood(cloth, 0.86f);
        Ball(Head, Paint(0.72f, 0.54f, 0.42f), V(0f, 0.36f, 0.12f), V(0.72f, 0.76f, 0.66f));
        Lathe(Head, Paint(Scarf), V(0f, 0.12f, 0.08f), new Vector2(1f, 1f), V(0.36f, -0.24f), V(0.45f, -0.1f), V(0.43f, 0.1f), V(0.36f, 0.2f));
        Tube(Head, Paint(Scarf), P(0.2f, 0.02f, -0.35f, 0.13f), P(0.4f, -0.3f, -0.7f, 0.12f), P(0.32f, -0.8f, -0.75f, 0.05f));
        Eyes(Head, Glow(new Color(1f, 0.92f, 0.6f), 0.7f), V(0f, 0.46f, 0.42f), 0.15f, 0.12f);
        // The sack, tied at the neck.
        var sack = Paint(0.5f, 0.4f, 0.26f);
        Lathe(Torso, sack, V(-0.12f, 0.35f, -0.78f), Vector2.one, V(0f, -0.1f), V(0.45f, -0.02f), V(0.62f, 0.32f), V(0.48f, 0.72f), V(0.16f, 0.98f), V(0.26f, 1.16f), V(0f, 1.1f));
        Thin(Torso, Paint(Leather), P(-0.45f, 1.35f, -0.5f, 0.06f), P(-0.1f, 1.32f, 0.46f, 0.06f), P(0.5f, 0.3f, 0.42f, 0.06f));
        Blade(ArmRight, HandAt, 0.75f, Paint(0.7f, 0.74f, 0.8f, 0.7f), Paint(Leather));
    }
}

/// <summary>Crazy Bandit: the thief's redder, meaner colleague.</summary>
public sealed class PrototypeBanditModel : PrototypeThiefModel
{
    public override string Id => "bandit";
    protected override Color Cloth => new(0.42f, 0.13f, 0.12f);
    protected override Color Scarf => new(0.12f, 0.11f, 0.13f);
}

/// <summary>Gnoll Shaman: a hyena snout under a feathered bone mask, beads, and a crackling staff.</summary>
public sealed class PrototypeShamanModel : PrototypeHumanoidModel
{
    public override string Id => "shaman";

    protected override Frame Shape()
    {
        var fur = Paint(0.55f, 0.4f, 0.24f);
        var frame = Frame.Person(fur, Paint(0.35f, 0.25f, 0.16f), fur, fur, Paint(0.38f, 0.27f, 0.17f));
        frame.Hunch = 14f;
        return frame;
    }

    protected override void Dress()
    {
        var fur = Paint(0.55f, 0.4f, 0.24f);
        var cloth = Paint(0.2f, 0.32f, 0.5f);
        var bone = Paint(Bone);
        var spark = Glow(new Color(0.5f, 0.85f, 1f), 2.2f);
        Lathe(Torso, cloth, V(0f, 0.1f, 0f), new Vector2(1f, 0.74f), V(0.66f, -0.75f), V(0.62f, -0.4f), V(0.54f, 0f), V(0.5f, 0.12f));
        Lathe(Torso, cloth, V(0f, 1.2f, 0f), new Vector2(1f, 0.8f), V(0.96f, -0.3f), V(0.84f, 0f), V(0.5f, 0.32f), V(0.3f, 0.38f));
        for (var i = 0; i < 9; i++)
        {
            var angle = Mathf.PI * (0.12f + i * 0.095f);
            Bead(Torso, i % 2 == 0 ? bone : spark, V(Mathf.Cos(angle) * 0.62f, 1.25f - Mathf.Sin(angle) * 0.38f, 0.5f + Mathf.Sin(angle) * 0.16f), 0.13f);
        }
        Tube(Head, fur, P(0f, 0.36f, -0.1f, 0.42f), P(0f, 0.36f, 0.25f, 0.36f), P(0f, 0.22f, 0.62f, 0.2f), P(0f, 0.18f, 0.84f, 0.14f));
        Ball(Head, Paint(Black, 0.5f), V(0f, 0.27f, 0.97f), V(0.18f, 0.14f, 0.12f));
        Ball(Head, bone, V(0f, 0.56f, 0.2f), V(0.8f, 0.5f, 0.52f), 15f);
        Eyes(Head, spark, V(0f, 0.5f, 0.45f), 0.2f, 0.12f);
        foreach (var side in Sides)
        {
            Ball(Head, fur, V(0.38f * side, 0.76f, -0.12f), V(0.3f, 0.5f, 0.14f), 0f, 0f, -28f * side);
            Spike(Head, bone, V(0.09f * side, 0.12f, 0.8f), V(0.1f * side, -0.05f, 0.84f), 0.04f);
        }
        Color[] feathers = { new(0.8f, 0.25f, 0.15f), new(0.95f, 0.75f, 0.25f), new(0.25f, 0.6f, 0.75f), new(0.95f, 0.75f, 0.25f), new(0.8f, 0.25f, 0.15f) };
        for (var i = 0; i < 5; i++) Ball(Head, Paint(feathers[i]), V((i - 2) * 0.16f, 1.1f - Mathf.Abs(i - 2) * 0.08f, -0.12f), V(0.15f, 0.8f, 0.06f), -15f, 0f, (2 - i) * 14f);
        // The staff, upright in the hand, holding a crystal in its fork.
        var staff = Joint("Staff", HandAt.x, HandAt.y, HandAt.z, ArmRight);
        Tube(staff, Paint(Wood), P(0f, -1.3f, 0.05f, 0.07f), P(0.04f, 0f, 0f, 0.075f), P(-0.02f, 1.5f, 0.02f, 0.07f), P(0f, 2.1f, 0f, 0.09f));
        foreach (var side in Sides) Thin(staff, Paint(Wood), P(0f, 2.05f, 0f, 0.07f), P(0.26f * side, 2.3f, 0f, 0.055f), P(0.16f * side, 2.68f, 0f, 0.025f));
        Lathe(staff, spark, V(0f, 2.45f, 0f), Vector2.one, V(0f, -0.26f), V(0.15f, 0f), V(0f, 0.3f));
    }
}
