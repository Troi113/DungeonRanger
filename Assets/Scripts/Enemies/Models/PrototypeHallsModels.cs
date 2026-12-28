using UnityEngine;

/// <summary>Succubus: a horned, winged demon in dark plate and a long skirt of cloth.</summary>
public sealed class PrototypeSuccubusModel : PrototypeHumanoidModel
{
    public override string Id => "succubus";
    protected override float Size => 0.82f;

    private static readonly Color Skin = new(0.62f, 0.22f, 0.26f);

    protected override Frame Shape()
    {
        var plate = Paint(0.16f, 0.1f, 0.16f, 0.5f);
        var frame = Frame.Person(plate, plate, plate, Paint(Skin), Paint(Skin * 0.7f));
        frame.Chest = 0.62f;
        frame.Waist = 0.42f;
        frame.Shoulder = 0.72f;
        frame.LegRadius = 0.21f;
        frame.ArmRadius = 0.15f;
        return frame;
    }

    protected override void Dress()
    {
        var skin = Paint(Skin);
        var gold = Paint(Brass, 0.6f);
        var cloth = Paint(0.34f, 0.06f, 0.14f);
        var hair = Paint(0.1f, 0.05f, 0.08f, 0.4f);
        var horn = Paint(0.25f, 0.18f, 0.18f, 0.4f);
        Lathe(Torso, cloth, Vector3.zero, new Vector2(1f, 0.8f), V(0.86f, -1.42f), V(0.74f, -0.9f), V(0.56f, -0.3f), V(0.45f, 0.05f));
        Belt(0.44f, 0.05f, 0.72f, gold, Glow(new Color(1f, 0.3f, 0.45f)));
        Lathe(Torso, gold, V(0f, 1.4f, 0f), new Vector2(1f, 0.75f), V(0.5f, -0.1f), V(0.46f, 0.02f), V(0.3f, 0.14f));
        foreach (var side in Sides)
        {
            Ball(Torso, Paint(0.16f, 0.1f, 0.16f, 0.5f), V(0.74f * side, 1.4f, 0f), V(0.55f, 0.4f, 0.55f));
            Spike(Torso, gold, V(0.85f * side, 1.55f, 0f), V(1.1f * side, 1.85f, -0.1f), 0.09f);
            Wing(Torso, V(0.25f, 1.25f, -0.35f), side, 1.9f, 1.7f, horn, Paint(0.36f, 0.08f, 0.14f));
        }
        Ball(Head, skin, V(0f, 0.36f, 0.04f), V(0.7f, 0.82f, 0.72f));
        Eyes(Head, Glow(new Color(1f, 0.75f, 0.3f)), V(0f, 0.42f, 0.38f), 0.14f, 0.1f);
        Ball(Head, hair, V(0f, 0.52f, -0.1f), V(0.84f, 0.8f, 0.76f));
        for (var i = 0; i < 5; i++) Tube(Head, hair, P((i - 2) * 0.14f, 0.5f, -0.38f, 0.17f), P((i - 2) * 0.2f, -0.2f, -0.55f, 0.15f), P((i - 2) * 0.17f, -0.95f, -0.42f, 0.03f));
        foreach (var side in Sides)
        {
            Tube(Head, horn, P(0.24f * side, 0.76f, 0.05f, 0.12f), P(0.52f * side, 1f, -0.05f, 0.1f), P(0.6f * side, 1.35f, 0.08f, 0.06f), P(0.42f * side, 1.55f, 0.2f, 0.01f));
            for (var i = 0; i < 3; i++) Spike(side < 0f ? ArmLeft : ArmRight, horn, HandAt + V((i - 1) * 0.07f, -0.08f, 0.05f), HandAt + V((i - 1) * 0.11f, -0.32f, 0.2f), 0.035f);
        }
        var tail = Joint("Tail", 0f, 1.7f, -0.3f);
        Tube(tail, skin, P(0f, 0f, 0.1f, 0.12f), P(0.1f, -0.7f, -0.6f, 0.09f), P(-0.1f, -1f, -1.2f, 0.06f), P(0.1f, -0.6f, -1.7f, 0.04f));
        Spike(tail, horn, V(0.1f, -0.62f, -1.65f), V(0.16f, -0.3f, -2f), 0.15f);
    }
}

/// <summary>Evil Eye: one great staring eye in a fleshy orb, trailing tentacles.</summary>
public sealed class PrototypeEyeModel : PrototypeCreatureModel
{
    public override string Id => "eye";
    protected override float Hover => 0.8f;

    protected override void Build()
    {
        var flesh = Paint(0.5f, 0.16f, 0.2f, 0.4f);
        var dark = Paint(0.32f, 0.09f, 0.13f, 0.4f);
        var white = Paint(0.92f, 0.86f, 0.78f, 0.7f);
        var iris = Glow(new Color(1f, 0.45f, 0.08f), 1.3f);
        Ball(Root, flesh, V(0f, 1.9f, -0.1f), V(2.2f, 2.1f, 2.1f));
        var eye = Joint("Head", 0f, 1.9f, 0.1f);
        Ball(eye, white, V(0f, 0f, 0.14f), V(1.75f, 1.65f, 1.7f));
        Ball(eye, iris, V(0f, 0f, 0.8f), V(0.92f, 0.92f, 0.44f));
        Ball(eye, Paint(Black, 0.9f), V(0f, 0f, 0.95f), V(0.28f, 0.7f, 0.22f));
        for (var i = 0; i < 9; i++) // veins
        {
            var turn = Quaternion.Euler(0f, 0f, i * 40f + 12f);
            Thin(eye, Paint(0.75f, 0.15f, 0.15f), P(turn * V(0f, 0.78f, 0.46f), 0.03f), P(turn * V(0.07f, 0.66f, 0.68f), 0.022f), P(turn * V(-0.02f, 0.52f, 0.83f), 0.008f));
        }
        // Heavy lids above and below.
        Tube(Root, dark, P(-1f, 1.95f, 0.55f, 0.14f), P(-0.6f, 2.6f, 0.75f, 0.2f), P(0f, 2.8f, 0.8f, 0.23f), P(0.6f, 2.6f, 0.75f, 0.2f), P(1f, 1.95f, 0.55f, 0.14f));
        Tube(Root, dark, P(-1f, 1.9f, 0.55f, 0.12f), P(-0.6f, 1.25f, 0.72f, 0.15f), P(0f, 1.04f, 0.76f, 0.17f), P(0.6f, 1.25f, 0.72f, 0.15f), P(1f, 1.9f, 0.55f, 0.12f));
        for (var i = 0; i < 7; i++)
        {
            var turn = Quaternion.Euler(0f, 0f, (i - 3) * 20f);
            Spike(Root, dark, V(0f, 1.9f, 0.55f) + turn * V(0f, 1f, 0f), V(0f, 1.9f, 0.85f) + turn * V(0f, 1.4f, 0f), 0.09f);
        }
        for (var i = 0; i < 7; i++)
        {
            var turn = Quaternion.Euler(0f, i * 51.4f, 0f);
            var at = turn * V(0f, 0f, 0.5f);
            var tentacle = Joint($"Tail_{i}", at.x, 1.05f, at.z - 0.2f);
            Tube(tentacle, i % 2 == 0 ? flesh : dark, P(0f, 0.1f, 0f, 0.2f), P(turn * V(0.1f, -0.5f, 0.25f), 0.14f), P(turn * V(-0.12f, -1f, 0.1f), 0.09f), P(turn * V(0.1f, -1.45f, 0.35f), 0.02f));
        }
        for (var i = 0; i < 8; i++) Ball(Root, dark, V(0f, 1.9f, -0.1f) + Quaternion.Euler(-40f - i % 3 * 30f, 90f + i * 25f, 0f) * V(0f, 0f, 1f), 0.3f + i % 3 * 0.1f);
    }
}

/// <summary>Scorpio: an armored scorpion with big pincers and a barbed tail held over its back.</summary>
public class PrototypeScorpioModel : PrototypeCreatureModel
{
    public override string Id => "scorpio";
    protected override float Size => 0.8f;
    protected virtual Color Shell => new(0.46f, 0.16f, 0.1f);
    protected virtual Color Venom => new(1f, 0.7f, 0.2f);

    protected override void Build()
    {
        var shell = Paint(Shell.r, Shell.g, Shell.b, 0.5f);
        var under = Paint(Shell.r * 0.55f, Shell.g * 0.55f, Shell.b * 0.55f, 0.4f);
        var venom = Glow(Venom);
        for (var i = 0; i < 5; i++) Ball(Root, i % 2 == 0 ? shell : under, V(0f, 0.95f, 0.6f - i * 0.48f), V(1.5f - i * 0.16f, 0.85f - i * 0.05f, 0.85f));
        Ball(Root, under, V(0f, 0.75f, -0.4f), V(1.05f, 0.6f, 2.4f));
        var head = Joint("Head", 0f, 0.95f, 1.05f);
        Ball(head, shell, V(0f, 0f, 0f), V(1.15f, 0.72f, 0.8f));
        Eyes(head, venom, V(0f, 0.28f, 0.22f), 0.14f, 0.17f);
        Eyes(head, venom, V(0f, 0.18f, 0.3f), 0.36f, 0.11f);
        foreach (var side in Sides)
        {
            Tube(head, under, P(0.14f * side, -0.12f, 0.35f, 0.12f), P(0.12f * side, -0.22f, 0.6f, 0.04f));
            var claw = Joint(side < 0f ? "Arm_L" : "Arm_R", 0.55f * side, 0.9f, 0.85f);
            Tube(claw, shell, P(0f, 0f, 0f, 0.18f), P(0.65f * side, 0.15f, 0.35f, 0.17f), P(0.72f * side, 0.1f, 0.85f, 0.18f));
            Ball(claw, shell, V(0.68f * side, 0.1f, 1.25f), V(0.62f, 0.5f, 0.9f), 0f, -8f * side);
            Tube(claw, shell, P(0.86f * side, 0.1f, 1.5f, 0.17f), P(0.92f * side, 0.1f, 1.95f, 0.12f), P(0.7f * side, 0.1f, 2.3f, 0.02f));
            Tube(claw, under, P(0.5f * side, 0.1f, 1.5f, 0.14f), P(0.4f * side, 0.1f, 1.85f, 0.1f), P(0.56f * side, 0.1f, 2.2f, 0.02f));
            for (var i = 0; i < 4; i++)
            {
                var leg = Joint($"Crawl_{(side < 0f ? "L" : "R")}", 0.55f * side, 0.8f, 0.45f - i * 0.4f, Root, 0f, (-24f + i * 20f) * side);
                Tube(leg, under, P(0f, 0f, 0f, 0.13f), P(0.6f * side, 0.45f, 0f, 0.11f), P(1f * side, 0.1f, 0f, 0.085f), P(1.3f * side, -0.78f, 0f, 0.025f));
                Ball(leg, shell, V(0.6f * side, 0.45f, 0f), 0.27f);
            }
        }
        var tail = Joint("Tail", 0f, 1f, -1.6f);
        Vector3[] arc = { V(0f, 0f, 0f), V(0f, 0.35f, -0.55f), V(0f, 1f, -0.85f), V(0f, 1.75f, -0.75f), V(0f, 2.3f, -0.3f), V(0f, 2.5f, 0.3f) };
        Tube(tail, under, P(0f, -0.1f, 0.3f, 0.34f), P(arc[0], 0.28f), P(arc[1], 0.26f), P(arc[2], 0.24f), P(arc[3], 0.22f), P(arc[4], 0.2f), P(arc[5], 0.19f), P(0f, 2.42f, 0.7f, 0.18f));
        for (var i = 0; i < arc.Length; i++) Ball(tail, i % 2 == 0 ? shell : under, arc[i], V(0.66f - i * 0.05f, 0.7f - i * 0.05f, 0.7f - i * 0.05f));
        Ball(tail, venom, V(0f, 2.4f, 0.75f), V(0.46f, 0.46f, 0.56f));
        Tube(tail, under, P(0f, 2.38f, 0.95f, 0.13f), P(0f, 2.2f, 1.25f, 0.08f), P(0f, 1.85f, 1.35f, 0.01f));
    }
}

/// <summary>Acidic Scorpio: sickly green, dripping.</summary>
public sealed class PrototypeAcidicScorpioModel : PrototypeScorpioModel
{
    public override string Id => "acidic_scorpio";
    protected override Color Shell => new(0.25f, 0.4f, 0.12f);
    protected override Color Venom => new(0.7f, 1f, 0.2f);
}

/// <summary>God's Larva: a pale segmented grub that is mostly mouth.</summary>
public sealed class PrototypeLarvaModel : PrototypeCreatureModel
{
    public override string Id => "larva";
    protected override float Size => 0.7f;

    protected override void Build()
    {
        var pale = Paint(0.85f, 0.62f, 0.55f, 0.5f);
        var fold = Paint(0.62f, 0.34f, 0.34f, 0.5f);
        for (var i = 0; i < 6; i++)
        {
            var at = V(Mathf.Sin(i * 0.9f) * 0.12f, 0.75f - i * 0.05f, 0.5f - i * 0.5f);
            Ball(Root, pale, at, V(1.35f - i * 0.15f, 1.3f - i * 0.15f, 0.72f));
            Ball(Root, fold, at + V(0f, 0f, -0.25f), V(1.15f - i * 0.15f, 1.1f - i * 0.15f, 0.35f));
            foreach (var side in Sides)
            {
                var leg = Joint($"Crawl_{(side < 0f ? "L" : "R")}", at.x + (0.5f - i * 0.05f) * side, 0.45f, at.z);
                Tube(leg, fold, P(0f, 0f, 0f, 0.13f), P(0.24f * side, -0.12f, 0f, 0.09f), P(0.28f * side, -0.42f, 0f, 0.03f));
            }
        }
        var head = Joint("Head", 0f, 0.95f, 0.85f);
        Ball(head, pale, V(0f, 0f, 0f), V(1.4f, 1.35f, 1.05f));
        LatheTurned(head, fold, V(0f, -0.05f, 0.45f), V(90f, 0f, 0f), V(0.32f, 0f), V(0.46f, 0.08f), V(0.52f, 0f), V(0.44f, -0.12f));
        Ball(head, Paint(0.2f, 0.02f, 0.04f), V(0f, -0.05f, 0.42f), V(0.8f, 0.8f, 0.22f));
        for (var i = 0; i < 10; i++)
        {
            var turn = Quaternion.Euler(0f, 0f, i * 36f);
            Spike(head, Paint(Bone), V(0f, -0.05f, 0.5f) + turn * V(0f, 0.4f, 0f), V(0f, -0.05f, 0.64f) + turn * V(0f, 0.12f, 0f), 0.07f);
        }
        for (var i = 0; i < 6; i++) Bead(head, Glow(new Color(1f, 0.2f, 0.15f)), V((i % 3 - 1) * 0.3f, 0.5f + i / 3 * 0.12f, 0.36f - i / 3 * 0.16f), 0.15f);
    }
}

/// <summary>A giant clenched fist on a stump of an arm: Yog-Dzewa's hands.</summary>
public abstract class PrototypeFistModel : PrototypeCreatureModel
{
    protected override float Size => 1.05f;
    protected override float Hover => 0.25f;

    protected abstract Material Flesh { get; }
    protected abstract Material Nail { get; }
    protected abstract void Afflict();

    protected override void Build()
    {
        Block(Root, Flesh, V(0f, 1.75f, -0.15f), V(2f, 1.7f, 1.6f), 0.55f);
        for (var i = 0; i < 4; i++) // fingers curled over the front
        {
            var x = -0.75f + i * 0.5f;
            Tube(Root, Flesh, P(x, 2.4f, 0.35f, 0.3f), P(x, 2.35f, 0.9f, 0.32f), P(x, 1.75f, 1.12f, 0.29f), P(x, 1.35f, 0.85f, 0.26f));
            Ball(Root, Flesh, V(x, 2.5f, 0.55f), V(0.58f, 0.5f, 0.6f)); // knuckle
            Ball(Root, Nail, V(x, 1.42f, 1.06f), V(0.3f, 0.36f, 0.16f), 25f);
        }
        Tube(Root, Flesh, P(1.05f, 1.45f, 0f, 0.36f), P(0.95f, 1.2f, 0.75f, 0.33f), P(0.2f, 1.22f, 1.18f, 0.28f));
        Ball(Root, Nail, V(0.1f, 1.28f, 1.4f), V(0.36f, 0.3f, 0.16f));
        var tail = Joint("Tail", 0f, 1.7f, -0.8f);
        Tube(tail, Flesh, P(0f, 0f, 0.1f, 0.72f), P(0f, -0.15f, -0.7f, 0.6f), P(0.1f, -0.45f, -1.3f, 0.42f), P(0f, -0.7f, -1.8f, 0.1f));
        Afflict();
    }
}

/// <summary>Rotting Fist: grey-green, boils and bare bone.</summary>
public sealed class PrototypeRottingFistModel : PrototypeFistModel
{
    public override string Id => "rotting_fist";
    protected override Material Flesh => Paint(0.42f, 0.46f, 0.26f, 0.4f);
    protected override Material Nail => Paint(0.2f, 0.17f, 0.1f);

    protected override void Afflict()
    {
        for (var i = 0; i < 16; i++)
            Ball(Root, i % 3 == 0 ? Glow(new Color(0.75f, 0.95f, 0.25f), 0.7f) : Paint(0.55f, 0.34f, 0.26f, 0.5f),
                V(0f, 1.75f, -0.15f) + Quaternion.Euler(-10f - i % 4 * 32f, 60f + i * 47f, 0f) * V(0f, 0f, 0.98f), 0.24f + i % 4 * 0.09f);
        foreach (var x in new[] { -0.75f, 0.25f }) Ball(Root, Paint(Bone), V(x, 2.68f, 0.6f), V(0.36f, 0.26f, 0.4f));
        for (var i = 0; i < 5; i++) Tube(Root, Glow(new Color(0.6f, 0.8f, 0.2f), 0.6f), P(-0.7f + i * 0.35f, 1.05f, 0.3f - i % 2 * 0.6f, 0.1f), P(-0.7f + i * 0.35f, 0.5f + i % 2 * 0.2f, 0.3f - i % 2 * 0.6f, 0.05f));
    }
}

/// <summary>Burning Fist: charred black, cracked with fire.</summary>
public sealed class PrototypeBurningFistModel : PrototypeFistModel
{
    public override string Id => "burning_fist";
    protected override Material Flesh => Paint(0.2f, 0.09f, 0.07f, 0.3f);
    protected override Material Nail => Glow(new Color(1f, 0.6f, 0.15f));

    protected override void Afflict()
    {
        var fire = Glow(new Color(1f, 0.4f, 0.08f), 2f);
        for (var i = 0; i < 9; i++)
        {
            var turn = Quaternion.Euler(-25f - i % 3 * 30f, 70f + i * 28f, 0f);
            Thin(Root, fire, P(V(0f, 1.75f, -0.15f) + turn * V(-0.3f, 0.1f, 0.98f), 0.04f), P(V(0f, 1.75f, -0.15f) + turn * V(0f, -0.08f, 1.05f), 0.06f), P(V(0f, 1.75f, -0.15f) + turn * V(0.3f, 0.1f, 0.96f), 0.03f));
            var x = -0.9f + i * 0.225f;
            Tube(Root, i % 2 == 0 ? fire : Glow(new Color(1f, 0.7f, 0.2f), 2f), P(x, 2.4f, -0.4f, 0.22f), P(x * 1.1f, 2.95f, -0.6f, 0.18f), P(x * 0.9f, 3.3f + i % 3 * 0.3f, -0.75f, 0.02f));
        }
    }
}
