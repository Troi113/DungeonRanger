using UnityEngine;

/// <summary>Vampire Bat: a furry body between wide membrane wings.</summary>
public sealed class PrototypeBatModel : PrototypeCreatureModel
{
    public override string Id => "bat";
    protected override float Hover => 1.1f;
    protected override float Size => 0.85f;

    protected override void Build()
    {
        var fur = Paint(0.32f, 0.22f, 0.3f);
        var chest = Paint(0.5f, 0.36f, 0.42f);
        var skin = Paint(0.4f, 0.16f, 0.22f, 0.3f);
        var bone = Paint(0.25f, 0.13f, 0.18f);
        Tube(Root, fur, P(0f, 0.7f, -0.35f, 0.28f), P(0f, 1.1f, -0.1f, 0.52f), P(0f, 1.6f, 0.1f, 0.5f));
        Ball(Root, chest, V(0f, 1.3f, 0.3f), V(0.72f, 0.9f, 0.5f), -10f);
        for (var i = 0; i < 9; i++) Spike(Root, fur, V((i - 4) * 0.09f, 1.75f, -0.2f), V((i - 4) * 0.17f, 1.95f, -0.5f), 0.1f);
        var head = Joint("Head", 0f, 1.95f, 0.25f);
        Ball(head, fur, V(0f, 0.1f, 0.05f), V(0.84f, 0.78f, 0.78f));
        Ball(head, chest, V(0f, -0.05f, 0.4f), V(0.42f, 0.32f, 0.3f));
        Ball(head, Paint(Black, 0.5f), V(0f, 0.04f, 0.56f), V(0.16f, 0.13f, 0.08f));
        Eyes(head, Glow(new Color(1f, 0.25f, 0.15f)), V(0f, 0.2f, 0.4f), 0.21f, 0.14f);
        foreach (var side in Sides)
        {
            Lathe(head, fur, V(0.32f * side, 0.35f, 0f), new Vector2(1f, 0.5f), V(0.2f, 0f), V(0.24f, 0.25f), V(0.14f, 0.6f), V(0f, 0.86f));
            Ball(head, skin, V(0.32f * side, 0.66f, 0.1f), V(0.24f, 0.55f, 0.08f));
            Spike(head, Paint(Bone), V(0.09f * side, -0.15f, 0.5f), V(0.09f * side, -0.38f, 0.52f), 0.045f);
            Wing(Root, V(0.4f, 1.6f, 0f), side, 2.2f, 1.7f, bone, skin);
            Thin(Root, bone, P(0.16f * side, 0.7f, -0.3f, 0.08f), P(0.2f * side, 0.38f, -0.25f, 0.05f), P(0.2f * side, 0.28f, -0.1f, 0.02f));
        }
    }
}

/// <summary>Gnoll Brute: twice the shoulders of a gnoll, scarred, with a heavy axe.</summary>
public class PrototypeBruteModel : PrototypeHumanoidModel
{
    public override string Id => "brute";
    protected override float Size => 0.92f;

    protected override Frame Shape()
    {
        var fur = Paint(0.44f, 0.29f, 0.18f);
        var frame = Frame.Person(fur, Paint(0.28f, 0.19f, 0.13f), fur, fur, Paint(0.3f, 0.2f, 0.14f));
        frame.HipWidth = 0.42f;
        frame.Torso = 1.65f;
        frame.Chest = 1.05f;
        frame.Waist = 0.66f;
        frame.Shoulder = 1.1f;
        frame.Arm = 1.75f;
        frame.LegRadius = 0.36f;
        frame.ArmRadius = 0.32f;
        frame.Hunch = 14f;
        return frame;
    }

    protected override void Dress()
    {
        var fur = Paint(0.44f, 0.29f, 0.18f);
        var mane = Paint(0.24f, 0.14f, 0.1f);
        var leather = Paint(Leather);
        var iron = Paint(Iron, 0.6f);
        var bone = Paint(Bone);
        Belt(0.68f, 0.1f, 0.72f, leather, iron);
        Lathe(Torso, leather, Vector3.zero, new Vector2(1f, 0.74f), V(0.76f, -0.75f), V(0.72f, -0.4f), V(0.66f, 0f));
        Ball(Torso, Paint(0.6f, 0.44f, 0.3f), V(0f, 0.95f, 0.38f), V(1.3f, 1.1f, 0.7f));
        Thin(Torso, Paint(0.75f, 0.45f, 0.4f), P(-0.4f, 1.3f, 0.66f, 0.035f), P(0f, 1f, 0.76f, 0.04f), P(0.3f, 0.72f, 0.7f, 0.03f));
        Thin(Torso, leather, P(-0.85f, 1.45f, 0.1f, 0.09f), P(-0.1f, 0.9f, 0.76f, 0.09f), P(0.6f, 0.15f, 0.4f, 0.09f));
        for (var i = 0; i < 9; i++) Spike(Torso, mane, V((i % 3 - 1) * 0.25f, 1.75f - i / 3 * 0.35f, -0.4f), V((i % 3 - 1) * 0.42f, 1.8f - i / 3 * 0.42f, -1.05f), 0.24f);
        Tube(Head, fur, P(0f, 0.26f, 0f, 0.48f), P(0f, 0.28f, 0.4f, 0.42f), P(0f, 0.12f, 0.78f, 0.28f), P(0f, 0.08f, 1.02f, 0.2f));
        Ball(Head, Paint(Black, 0.5f), V(0f, 0.24f, 1.18f), V(0.24f, 0.17f, 0.14f));
        Ball(Head, mane, V(0f, 0.55f, 0.35f), V(0.78f, 0.22f, 0.4f), 12f);
        Eyes(Head, Glow(new Color(1f, 0.55f, 0.15f)), V(0f, 0.42f, 0.7f), 0.23f, 0.13f);
        foreach (var side in Sides)
        {
            Ball(Head, fur, V(0.48f * side, 0.64f, -0.02f), V(0.32f, 0.46f, 0.16f), 0f, 0f, -42f * side);
            Spike(Head, bone, V(0.17f * side, -0.05f, 0.98f), V(0.24f * side, 0.28f, 1.1f), 0.075f);
            Lathe(side < 0f ? ArmLeft : ArmRight, leather, V(0.09f * side, -1.25f, 0.12f), Vector2.one, V(0.27f, -0.2f), V(0.31f, 0f), V(0.33f, 0.22f));
        }
        // The axe: a long haft with a broad curved head.
        var axe = Joint("Axe", HandAt.x, HandAt.y, HandAt.z, ArmRight);
        Tube(axe, Paint(Wood), P(0f, 0f, -0.7f, 0.08f), P(0f, 0f, 1.8f, 0.09f));
        foreach (var up in Sides)
        {
            Sheet(axe, iron, V(0f, 0.08f * up, 1.35f), V(0f, 0.8f * up, 1f), V(0f, 1f * up, 1.45f), V(0f, 0.8f * up, 1.95f), V(0f, 0.08f * up, 1.68f));
            Block(axe, iron, V(0f, 0.36f * up, 1.5f), V(0.12f, 0.75f, 0.42f), 0.05f);
            Tube(axe, iron, P(0f, 0.78f * up, 1f, 0.03f), P(0f, 0.98f * up, 1.46f, 0.06f), P(0f, 0.78f * up, 1.96f, 0.03f));
        }
        Ball(axe, iron, V(0f, 0f, 1.5f), V(0.3f, 0.34f, 0.5f));
        Accessories(iron, bone);
    }

    protected virtual void Accessories(Material iron, Material bone) => Ball(Torso, bone, V(1.08f, 1.6f, 0f), V(0.6f, 0.4f, 0.6f));
}

/// <summary>Shielded Brute: the same brute behind iron plates and a round shield.</summary>
public sealed class PrototypeShieldedBruteModel : PrototypeBruteModel
{
    public override string Id => "shielded_brute";

    protected override void Accessories(Material iron, Material bone)
    {
        foreach (var side in Sides)
        {
            Ball(Torso, iron, V(1.1f * side, 1.55f, 0f), V(0.95f, 0.75f, 0.95f));
            Spike(Torso, bone, V(1.2f * side, 1.85f, 0f), V(1.5f * side, 2.35f, 0f), 0.13f);
        }
        Lathe(Head, iron, V(0f, 0.38f, -0.02f), Vector2.one, V(0.57f, 0f), V(0.54f, 0.25f), V(0.34f, 0.48f), V(0f, 0.56f));
        var shield = Joint("Shield", HandAt.x - 0.32f, HandAt.y + 0.3f, HandAt.z + 0.35f, ArmLeft, 0f, -25f);
        LatheTurned(shield, Paint(Wood), Vector3.zero, V(90f, 0f, 0f), V(0f, -0.06f), V(0.92f, -0.06f), V(0.92f, 0.04f), V(0.5f, 0.12f), V(0f, 0.14f));
        LatheTurned(shield, iron, Vector3.zero, V(90f, 0f, 0f), V(0.86f, 0.05f), V(0.96f, 0.1f), V(1.05f, 0.02f), V(0.98f, -0.09f), V(0.86f, -0.08f));
        Ball(shield, iron, V(0f, 0f, 0.14f), V(0.5f, 0.5f, 0.4f));
        for (var i = 0; i < 8; i++) Bead(shield, iron, Quaternion.Euler(0f, 0f, i * 45f) * V(0f, 0.68f, 0.11f), 0.13f);
    }
}

/// <summary>Cave Spinner: a big-bellied spider with a marked back and eight bent legs.</summary>
public sealed class PrototypeSpinnerModel : PrototypeCreatureModel
{
    public override string Id => "spinner";
    protected override float Size => 0.78f;

    protected override void Build()
    {
        var shell = Paint(0.2f, 0.17f, 0.2f, 0.35f);
        var hair = Paint(0.33f, 0.26f, 0.24f);
        var mark = Glow(new Color(0.55f, 0.9f, 0.25f), 0.9f);
        Ball(Root, shell, V(0f, 1.6f, -1.35f), V(2f, 1.75f, 2.3f), -14f);
        for (var i = 0; i < 4; i++) Ball(Root, mark, V(0f, 2.42f - i * 0.09f, -1f - i * 0.42f), V(0.62f - i * 0.1f, 0.14f, 0.26f), -14f - i * 12f);
        for (var i = 0; i < 14; i++)
        {
            var turn = Quaternion.Euler(-60f + i % 5 * 25f, i * 51f, 0f);
            Spike(Root, hair, V(0f, 1.6f, -1.35f) + turn * V(0f, 0.8f, 0f), V(0f, 1.62f, -1.4f) + turn * V(0f, 1.15f, 0f), 0.06f);
        }
        Spike(Root, hair, V(0f, 1.4f, -2.35f), V(0f, 1.2f, -2.75f), 0.2f);
        Ball(Root, hair, V(0f, 1.25f, 0.1f), V(1.25f, 0.85f, 1.3f));
        var head = Joint("Head", 0f, 1.25f, 0.65f);
        Ball(head, hair, V(0f, 0.05f, 0.15f), V(0.86f, 0.68f, 0.72f));
        Vector3[] eyes = { V(0.13f, 0.2f, 0.47f), V(0.32f, 0.22f, 0.38f), V(0.2f, 0.38f, 0.3f), V(0.38f, 0.38f, 0.16f) };
        foreach (var side in Sides)
        {
            for (var i = 0; i < 4; i++) Bead(head, mark, Vector3.Scale(eyes[i], V(side, 1f, 1f)), i == 0 ? 0.2f : 0.13f);
            Tube(head, shell, P(0.18f * side, -0.1f, 0.4f, 0.15f), P(0.22f * side, -0.3f, 0.62f, 0.13f), P(0.16f * side, -0.6f, 0.6f, 0.03f));
            for (var i = 0; i < 4; i++)
            {
                var leg = Joint($"Crawl_{(side < 0f ? "L" : "R")}", 0.5f * side, 1.2f, 0.5f - i * 0.32f, Root, 0f, (-38f + i * 26f) * side);
                Tube(leg, shell, P(0f, 0f, 0f, 0.15f), P(0.9f * side, 1f, 0f, 0.13f), P(1.1f * side, 1.02f, 0f, 0.13f), P(1.75f * side, -0.3f, 0f, 0.085f), P(2f * side, -1.18f, 0f, 0.03f));
                Ball(leg, hair, V(1f * side, 1.04f, 0f), 0.32f);
                Lathe(leg, hair, V(1.78f * side, -0.45f, 0f), Vector2.one, V(0.08f, -0.12f), V(0.13f, 0f), V(0.08f, 0.12f));
            }
        }
    }
}
