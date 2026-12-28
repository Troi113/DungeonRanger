using UnityEngine;

/// <summary>Animated Statue: a knight carved from grey stone, on a broken plinth's worth of moss.</summary>
public sealed class PrototypeStatueModel : PrototypeHumanoidModel
{
    public override string Id => "statue";
    protected override float Size => 0.86f;

    protected override Frame Shape()
    {
        var stone = Paint(0.52f, 0.54f, 0.55f, 0.1f);
        var frame = Frame.Person(stone, stone, stone, stone, stone);
        frame.Chest = 0.82f;
        frame.Waist = 0.6f;
        frame.Shoulder = 0.9f;
        frame.LegRadius = 0.29f;
        frame.ArmRadius = 0.24f;
        return frame;
    }

    protected override void Dress()
    {
        var stone = Paint(0.52f, 0.54f, 0.55f, 0.1f);
        var pale = Paint(0.66f, 0.68f, 0.68f, 0.1f);
        var dark = Paint(0.2f, 0.21f, 0.23f, 0.1f);
        var moss = Paint(0.3f, 0.42f, 0.2f);
        Belt(0.62f, 0.08f, 0.7f, pale, pale);
        Lathe(Torso, stone, Vector3.zero, new Vector2(1f, 0.74f), V(0.8f, -0.7f), V(0.74f, -0.35f), V(0.6f, 0f));
        for (var i = 0; i < 8; i++) Thin(Torso, pale, P(Quaternion.Euler(0f, i * 45f, 0f) * V(0f, -0.02f, 0.5f), 0.05f), P(Quaternion.Euler(0f, i * 45f, 0f) * V(0f, -0.66f, 0.7f), 0.06f));
        Lathe(Torso, pale, V(0f, 0.95f, 0.42f), new Vector2(1f, 0.6f), V(0f, -0.4f), V(0.3f, 0f), V(0.24f, 0.28f), V(0f, 0.34f));
        Lathe(Head, stone, V(0f, 0.05f, 0f), new Vector2(1f, 1.1f), V(0.3f, -0.12f), V(0.45f, 0f), V(0.47f, 0.45f), V(0.32f, 0.78f), V(0f, 0.9f));
        Block(Head, dark, V(0f, 0.46f, 0.44f), V(0.6f, 0.08f, 0.14f), 0.03f);
        Block(Head, dark, V(0f, 0.24f, 0.46f), V(0.07f, 0.34f, 0.12f), 0.03f);
        Tube(Head, pale, P(0f, 0.75f, 0.38f, 0.09f), P(0f, 1.05f, 0.05f, 0.13f), P(0f, 0.8f, -0.5f, 0.09f));
        foreach (var side in Sides)
        {
            Ball(Torso, pale, V(0.93f * side, 1.42f, 0f), V(0.72f, 0.55f, 0.72f));
            Ball(Torso, moss, V(0.85f * side, 1.62f, -0.12f), V(0.5f, 0.2f, 0.45f));
        }
        Ball(Head, moss, V(-0.2f, 0.88f, -0.1f), V(0.4f, 0.14f, 0.36f));
        Thin(Torso, dark, P(0.2f, 1.25f, 0.6f, 0.02f), P(0.35f, 0.95f, 0.6f, 0.03f), P(0.25f, 0.6f, 0.52f, 0.02f));
        Blade(ArmRight, HandAt, 1.9f, Paint(Iron, 0.6f), Paint(Leather));
    }
}

/// <summary>Giant Piranha: swims half out of the water, all teeth and fins.</summary>
public sealed class PrototypePiranhaModel : PrototypeCreatureModel
{
    public override string Id => "piranha";
    protected override float Size => 0.85f;
    protected override float Hover => 0.15f;

    protected override void Build()
    {
        var back = Paint(0.2f, 0.36f, 0.42f, 0.7f);
        var belly = Paint(0.75f, 0.28f, 0.2f, 0.7f);
        var fin = Paint(0.55f, 0.16f, 0.14f, 0.5f);
        var body = Joint("Body", 0f, 0.95f, 0f);
        Ball(body, back, V(0f, 0.1f, -0.1f), V(1.05f, 1.55f, 2.3f));
        Ball(body, belly, V(0f, -0.15f, 0f), V(0.98f, 1.25f, 1.9f));
        for (var i = 0; i < 15; i++) // scales
            foreach (var side in Sides)
                Ball(body, Paint(0.32f, 0.5f, 0.54f, 0.8f), V(0.49f * side, 0.42f - i / 5 * 0.24f, 0.35f - i % 5 * 0.28f), V(0.08f, 0.22f, 0.28f), 0f, 0f, 8f * side);
        Sheet(body, fin, V(0f, 0.75f, 0.35f), V(0f, 1.3f, 0f), V(0f, 1.42f, -0.35f), V(0f, 1.05f, -0.5f), V(0f, 1.15f, -0.8f), V(0f, 0.65f, -0.8f));
        for (var i = 0; i < 4; i++) Thin(body, back, P(0f, 0.7f, 0.25f - i * 0.28f, 0.05f), P(0f, 1.3f - i % 2 * 0.1f, -0.05f - i * 0.26f, 0.02f));
        foreach (var side in Sides)
        {
            var wing = Joint(side < 0f ? "Wing_L" : "Wing_R", 0.45f * side, 0.8f, 0.25f);
            Sheet(wing, fin, V(0f, 0f, 0.1f), V(0.55f * side, -0.1f, -0.1f), V(0.62f * side, -0.2f, -0.45f), V(0.25f * side, -0.12f, -0.35f), V(0f, -0.08f, -0.2f));
        }
        var head = Joint("Head", 0f, 0.95f, 0.75f);
        Ball(head, back, V(0f, 0.22f, 0.1f), V(0.98f, 0.9f, 1f));
        Block(head, belly, V(0f, -0.3f, 0.32f), V(0.82f, 0.32f, 0.9f), 0.15f, -12f);
        Ball(head, Paint(0.25f, 0.03f, 0.05f), V(0f, -0.06f, 0.42f), V(0.74f, 0.34f, 0.7f));
        for (var i = 0; i < 9; i++)
        {
            var angle = (i - 4) * 19f * Mathf.Deg2Rad;
            float x = Mathf.Sin(angle) * 0.38f, z = 0.28f + Mathf.Cos(angle) * 0.44f;
            Spike(head, Paint(Bone, 0.6f), V(x, 0.06f, z), V(x, -0.16f, z + 0.03f), 0.055f);
            Spike(head, Paint(Bone, 0.6f), V(x, -0.24f, z), V(x, 0.03f, z + 0.05f), 0.06f);
        }
        foreach (var side in Sides)
        {
            Ball(head, Glow(new Color(1f, 0.85f, 0.2f), 0.7f), V(0.42f * side, 0.36f, 0.3f), V(0.2f, 0.3f, 0.3f));
            Ball(head, Paint(Black, 0.9f), V(0.5f * side, 0.36f, 0.34f), V(0.09f, 0.18f, 0.16f));
        }
        var tail = Joint("Tail", 0f, 1f, -1.05f);
        Tube(tail, back, P(0f, 0f, 0.15f, 0.34f), P(0f, 0f, -0.4f, 0.16f));
        Sheet(tail, fin, V(0f, 0f, -0.3f), V(0f, 0.75f, -1f), V(0f, 0.6f, -1.05f), V(0f, 0.05f, -0.75f), V(0f, -0.5f, -1.05f), V(0f, -0.65f, -0.95f));
    }
}

/// <summary>A drifting shroud with a hood and trailing rags: shared by the wraith, the curse and the ghost.</summary>
public abstract class PrototypeShroudModel : PrototypeCreatureModel
{
    protected override float Hover => 0.35f;

    protected abstract Material Cloth { get; }
    protected abstract Material Inside { get; }
    protected abstract Material Light { get; }
    protected abstract Material Hand { get; }
    protected int Head { get; private set; }
    protected int ArmRight { get; private set; }

    protected virtual void Dress() { }

    protected sealed override void Build()
    {
        Lathe(Root, Cloth, Vector3.zero, new Vector2(1f, 0.85f), V(0.72f, 0.55f), V(0.66f, 1f), V(0.55f, 1.7f), V(0.7f, 2.4f), V(0.62f, 2.8f), V(0.3f, 3.1f));
        Ball(Root, Inside, V(0f, 0.75f, 0f), V(1.35f, 0.7f, 1.15f));
        for (var i = 0; i < 11; i++) // torn hem
        {
            var turn = Quaternion.Euler(0f, i * 32.7f, 0f);
            var rag = Joint($"Tail_{i}", 0f, 0.95f, 0f);
            Tube(rag, Cloth, P(turn * V(0f, 0.2f, 0.56f), 0.17f), P(turn * V(0.06f, -0.4f, 0.66f), 0.15f), P(turn * V(-0.08f, -0.85f - i % 3 * 0.12f, 0.6f), 0.02f));
        }
        Head = Joint("Head", 0f, 3f, 0.08f);
        Ball(Head, Cloth, V(0f, 0.42f, -0.14f), V(1.05f, 1.15f, 0.95f));
        Tube(Head, Cloth, P(-0.38f, 0f, 0.28f, 0.1f), P(-0.46f, 0.52f, 0.3f, 0.11f), P(0f, 0.95f, 0.3f, 0.12f), P(0.46f, 0.52f, 0.3f, 0.11f), P(0.38f, 0f, 0.28f, 0.1f));
        Ball(Head, Inside, V(0f, 0.42f, 0.14f), V(0.74f, 0.82f, 0.56f));
        Spike(Head, Cloth, V(0f, 0.8f, -0.4f), V(0f, 0.6f, -1.05f), 0.3f);
        Eyes(Head, Light, V(0f, 0.46f, 0.4f), 0.17f, 0.14f);
        foreach (var side in Sides)
        {
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", 0.62f * side, 2.65f, 0f, Root, -35f);
            Tube(arm, Cloth, P(0f, 0f, 0f, 0.24f), P(0.18f * side, -0.55f, 0.08f, 0.23f), P(0.12f * side, -1f, 0.2f, 0.32f));
            for (var i = 0; i < 4; i++)
                Thin(arm, Hand, P(0.12f * side + (i - 1.5f) * 0.08f, -1f, 0.22f, 0.05f), P(0.12f * side + (i - 1.5f) * 0.13f, -1.3f, 0.3f, 0.04f), P(0.12f * side + (i - 1.5f) * 0.11f, -1.5f, 0.45f, 0.012f));
            if (side > 0f) ArmRight = arm;
        }
        Dress();
    }
}

/// <summary>Wraith: a grave's owner, pale fire in an empty hood.</summary>
public sealed class PrototypeWraithModel : PrototypeShroudModel
{
    public override string Id => "wraith";
    protected override Material Cloth => Paint(0.26f, 0.32f, 0.42f);
    protected override Material Inside => Paint(0.04f, 0.05f, 0.09f);
    protected override Material Light => Glow(new Color(0.5f, 0.9f, 1f), 2f);
    protected override Material Hand => Paint(Bone);
}

/// <summary>Curse Personification: the ghost's shape in tar, chained and crowned with thorns.</summary>
public sealed class PrototypeCurseModel : PrototypeShroudModel
{
    public override string Id => "curse";
    protected override float Size => 0.88f;
    protected override Material Cloth => Paint(0.13f, 0.08f, 0.18f, 0.5f);
    protected override Material Inside => Paint(Black);
    protected override Material Light => Glow(new Color(1f, 0.2f, 0.4f), 2.2f);
    protected override Material Hand => Paint(0.3f, 0.12f, 0.35f, 0.4f);

    protected override void Dress()
    {
        for (var i = 0; i < 7; i++) Spike(Head, Hand, V((i - 3) * 0.13f, 0.95f - Mathf.Abs(i - 3) * 0.06f, 0f), V((i - 3) * 0.24f, 1.5f - Mathf.Abs(i - 3) * 0.12f, -0.05f), 0.08f);
        for (var i = 0; i < 16; i++) // a chain around it
        {
            var angle = i * Mathf.PI * 2f / 16f;
            Ball(Root, Paint(Iron, 0.6f), V(Mathf.Cos(angle) * 0.72f, 2f + Mathf.Sin(angle) * 0.25f, Mathf.Sin(angle) * 0.62f), V(0.24f, 0.16f, 0.12f), 0f, -angle * Mathf.Rad2Deg, i % 2 * 90f);
        }
    }
}
