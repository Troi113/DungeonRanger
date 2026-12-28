using UnityEngine;

/// <summary>Tengu: a towering masked assassin with a long red nose, black wings of cloth and two blades.</summary>
public sealed class PrototypeTenguModel : PrototypeHumanoidModel
{
    public override string Id => "tengu";
    protected override float Size => 1.45f;

    protected override Frame Shape()
    {
        var black = Paint(0.13f, 0.13f, 0.18f);
        var frame = Frame.Person(black, Paint(0.55f, 0.5f, 0.42f), black, black, Paint(0.55f, 0.5f, 0.42f));
        frame.Chest = 0.78f;
        frame.Shoulder = 0.88f;
        frame.ArmRadius = 0.22f;
        frame.Hunch = 10f;
        return frame;
    }

    protected override void Dress()
    {
        var black = Paint(0.13f, 0.13f, 0.18f);
        var plate = Paint(0.24f, 0.22f, 0.32f, 0.5f);
        var red = Paint(0.72f, 0.1f, 0.08f, 0.5f);
        var white = Paint(0.92f, 0.9f, 0.86f);
        var gold = Paint(Brass, 0.7f);
        var steel = Paint(0.72f, 0.76f, 0.84f, 0.8f);
        Belt(0.53f, 0.1f, 0.7f, red, gold);
        // Layered plates over chest and hips.
        for (var i = 0; i < 4; i++) Lathe(Torso, i % 2 == 0 ? plate : black, V(0f, 0.32f + i * 0.24f, 0f), new Vector2(1f, 0.74f), V(0.6f + i * 0.07f, -0.14f), V(0.64f + i * 0.07f, 0f), V(0.55f + i * 0.07f, 0.15f));
        for (var i = 0; i < 8; i++) Block(Torso, plate, Quaternion.Euler(0f, i * 45f + 22f, 0f) * V(0f, -0.42f, 0.56f), V(0.4f, 0.72f, 0.1f), 0.05f, -8f, i * 45f + 22f);
        // The mask.
        Ball(Head, black, V(0f, 0.42f, -0.06f), V(0.9f, 0.95f, 0.88f));
        Ball(Head, red, V(0f, 0.38f, 0.16f), V(0.76f, 0.82f, 0.62f));
        Tube(Head, red, P(0f, 0.4f, 0.4f, 0.12f), P(0f, 0.45f, 0.8f, 0.1f), P(0f, 0.52f, 1.15f, 0.07f));
        Eyes(Head, Glow(new Color(1f, 0.85f, 0.3f), 2f), V(0f, 0.5f, 0.42f), 0.2f, 0.13f);
        foreach (var side in Sides)
        {
            Ball(Head, white, V(0.2f * side, 0.66f, 0.4f), V(0.3f, 0.12f, 0.14f), 0f, 0f, 22f * side);
            Tube(Head, white, P(0.12f * side, 0.2f, 0.46f, 0.07f), P(0.32f * side, 0.08f, 0.42f, 0.06f), P(0.42f * side, -0.18f, 0.36f, 0.01f));
            Tube(Head, gold, P(0.3f * side, 0.8f, 0.1f, 0.08f), P(0.6f * side, 1.15f, 0.1f, 0.06f), P(0.55f * side, 1.55f, 0.15f, 0.01f));
        }
        for (var i = 0; i < 9; i++) Tube(Head, black, P((i - 4) * 0.09f, 0.7f, -0.35f, 0.14f), P((i - 4) * 0.17f, 0.5f, -0.85f, 0.12f), P((i - 4) * 0.2f, -0.1f - i % 2 * 0.25f, -1f, 0.02f));
        Block(Head, gold, V(0f, 0.86f, 0.2f), V(0.34f, 0.24f, 0.24f), 0.06f);
        foreach (var side in Sides)
        {
            Ball(Torso, plate, V(0.92f * side, 1.45f, 0f), V(0.7f, 0.5f, 0.75f), 0f, 0f, -15f * side);
            for (var i = 0; i < 3; i++) Ball(Torso, i % 2 == 0 ? red : plate, V((0.98f + i * 0.09f) * side, 1.3f - i * 0.17f, 0f), V(0.55f, 0.24f, 0.72f), 0f, 0f, -25f * side);
            // Wings of black feathers.
            var wing = Joint(side < 0f ? "Tail_L" : "Tail_R", 0.35f * side, 1.35f, -0.38f, Torso);
            for (var i = 0; i < 6; i++)
            {
                var angle = (35f + i * 22f) * Mathf.Deg2Rad;
                var tip = V(Mathf.Sin(angle) * 1.9f * side, Mathf.Cos(angle) * 1.7f, -0.45f);
                Tube(wing, i % 2 == 0 ? black : plate, P(0f, 0f, 0f, 0.1f), P(tip * 0.55f, 0.2f), P(tip, 0.02f));
            }
            Blade(side < 0f ? ArmLeft : ArmRight, HandAt, 1.7f, steel, red);
            Lathe(side < 0f ? ArmLeft : ArmRight, plate, V(0.07f * side, -1.05f, 0.18f), Vector2.one, V(0.18f, -0.25f), V(0.25f, 0f), V(0.28f, 0.25f));
        }
    }
}

/// <summary>DM-300: a dwarven mining machine on heavy tracks, with a drill, a claw and leaking pipes.</summary>
public sealed class PrototypeDm300Model : PrototypeCreatureModel
{
    public override string Id => "dm300";
    protected override float Size => 1.45f;

    protected override void Build()
    {
        var hull = Paint(0.62f, 0.44f, 0.18f, 0.5f);
        var iron = Paint(DarkIron, 0.5f);
        var steel = Paint(0.55f, 0.57f, 0.62f, 0.7f);
        var brass = Paint(Brass, 0.7f);
        var eye = Glow(new Color(1f, 0.25f, 0.12f), 2.4f);
        var gas = Glow(new Color(0.5f, 1f, 0.3f), 1.2f);
        foreach (var side in Sides)
        {
            // Track: a rounded belt with wheels and treads.
            Block(Root, iron, V(1.05f * side, 0.55f, 0f), V(0.7f, 1.05f, 2.9f), 0.45f);
            for (var i = 0; i < 4; i++) LatheTurned(Root, steel, V(1.4f * side, 0.52f, -0.98f + i * 0.65f), V(0f, 0f, 90f), V(0f, -0.06f), V(0.27f, -0.06f), V(0.27f, 0.05f), V(0.1f, 0.1f), V(0f, 0.1f));
            for (var i = 0; i < 9; i++) Block(Root, steel, V(1.05f * side, 1.08f, -1.1f + i * 0.275f), V(0.78f, 0.08f, 0.14f), 0.03f);
        }
        Block(Root, iron, V(0f, 0.75f, 0f), V(1.5f, 0.6f, 2.2f), 0.15f);
        var torso = Joint("Torso", 0f, 1.1f, 0f);
        Lathe(torso, hull, Vector3.zero, new Vector2(1f, 0.85f), V(0.85f, 0f), V(1.15f, 0.25f), V(1.35f, 1f), V(1.25f, 1.7f), V(0.95f, 2.1f), V(0.6f, 2.2f));
        foreach (var y in new[] { 0.35f, 1.05f, 1.65f }) Lathe(torso, brass, V(0f, y, 0f), new Vector2(1f, 0.85f), V(1.24f, -0.07f), V(1.38f, 0f), V(1.24f, 0.07f));
        for (var i = 0; i < 14; i++) Bead(torso, steel, Quaternion.Euler(0f, i * 25.7f, 0f) * V(0f, 1.35f, 1.12f) + V(Mathf.Sin(i * 25.7f * Mathf.Deg2Rad) * 0.2f, 0f, 0f), 0.13f);
        // A grated furnace in the belly.
        Block(torso, iron, V(0f, 0.72f, 1.05f), V(1.05f, 0.62f, 0.32f), 0.12f);
        Block(torso, eye, V(0f, 0.72f, 1.14f), V(0.82f, 0.4f, 0.24f), 0.05f);
        for (var i = 0; i < 5; i++) Block(torso, iron, V(-0.36f + i * 0.18f, 0.72f, 1.25f), V(0.06f, 0.5f, 0.1f), 0.02f);
        var head = Joint("Head", 0f, 2.15f, 0.2f, torso);
        Lathe(head, hull, Vector3.zero, Vector2.one, V(0.7f, 0f), V(0.74f, 0.35f), V(0.55f, 0.7f), V(0f, 0.86f));
        Block(head, iron, V(0f, 0.36f, 0.5f), V(1.05f, 0.34f, 0.5f), 0.12f);
        Eyes(head, eye, V(0f, 0.37f, 0.74f), 0.26f, 0.24f);
        Block(head, steel, V(0f, 0.04f, 0.5f), V(0.8f, 0.24f, 0.55f), 0.08f);
        Thin(head, brass, P(0.4f, 0.6f, -0.1f, 0.05f), P(0.55f, 1.2f, -0.2f, 0.03f));
        Bead(head, eye, V(0.55f, 1.26f, -0.2f), 0.18f);
        foreach (var side in Sides)
        {
            Ball(torso, iron, V(1.35f * side, 1.55f, 0f), 0.95f);
            // Exhaust pipes on the back, leaking gas.
            Tube(torso, brass, P(0.55f * side, 0.8f, -0.95f, 0.17f), P(0.65f * side, 1.6f, -1.25f, 0.18f), P(0.6f * side, 2.5f, -1.15f, 0.17f), P(0.62f * side, 2.85f, -1.1f, 0.2f));
            Ball(torso, gas, V(0.62f * side, 3f, -1.1f), V(0.4f, 0.3f, 0.4f));
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", 1.55f * side, 1.55f, 0f, torso, -12f);
            Tube(arm, iron, P(0f, 0f, 0f, 0.28f), P(0.25f * side, -0.6f, 0.15f, 0.24f), P(0.2f * side, -0.95f, 0.6f, 0.26f));
            Ball(arm, brass, V(0.25f * side, -0.62f, 0.16f), 0.6f);
            Block(arm, hull, V(0.2f * side, -1f, 0.85f), V(0.72f, 0.72f, 0.9f), 0.2f);
            if (side > 0f) // the drill
            {
                LatheTurned(arm, steel, V(0.2f, -1f, 1.3f), V(90f, 0f, 0f), V(0f, -0.05f), V(0.42f, 0f), V(0.36f, 0.35f), V(0.2f, 0.9f), V(0f, 1.4f));
                for (var i = 0; i < 4; i++) LatheTurned(arm, brass, V(0.2f, -1f, 1.45f + i * 0.28f), V(90f + 8f, 0f, 0f), V(0.32f - i * 0.075f, -0.05f), V(0.44f - i * 0.085f, 0f), V(0.32f - i * 0.075f, 0.05f));
            }
            else // the claw
                for (var i = 0; i < 3; i++)
                {
                    var turn = Quaternion.Euler(0f, 0f, i * 120f);
                    Tube(arm, steel, P(V(-0.2f, -1f, 1.2f) + turn * V(0f, 0.25f, 0f), 0.13f), P(V(-0.2f, -1f, 1.65f) + turn * V(0f, 0.55f, 0f), 0.13f), P(V(-0.2f, -1f, 2.15f) + turn * V(0f, 0.12f, 0f), 0.02f));
                }
        }
    }
}

/// <summary>King of Dwarves: crowned, armored, and carrying the hammer he was buried with.</summary>
public sealed class PrototypeDwarfKingModel : PrototypeDwarfModel
{
    public override string Id => "dwarf_king";
    protected override float Size => 1.8f;
    protected override Color Skin => new(0.52f, 0.62f, 0.55f);

    protected override Frame Shape()
    {
        var frame = Dwarf(DarkIron, new Color(0.3f, 0.28f, 0.34f), new Color(0.3f, 0.28f, 0.34f));
        frame.Chest = 0.95f;
        frame.Shoulder = 1.05f;
        return frame;
    }

    protected override void Dress()
    {
        var gold = Paint(0.95f, 0.72f, 0.24f, 0.8f);
        var armor = Paint(0.34f, 0.33f, 0.42f, 0.6f);
        var cape = Paint(0.45f, 0.08f, 0.14f);
        var fur = Paint(0.86f, 0.82f, 0.75f);
        var soul = Glow(new Color(0.35f, 1f, 0.7f), 2.2f);
        Belt(0.74f, 0.05f, 0.8f, Paint(Leather), gold);
        Lathe(Torso, armor, Vector3.zero, new Vector2(1f, 0.82f), V(0.86f, -0.6f), V(0.78f, -0.1f), V(0.78f, 0.35f), V(1f, 0.95f), V(0.86f, 1.26f));
        Lathe(Torso, gold, V(0f, 0.95f, 0f), new Vector2(1f, 0.82f), V(0.98f, -0.06f), V(1.05f, 0f), V(0.98f, 0.06f));
        Lathe(Torso, soul, V(0f, 0.7f, 0.76f), new Vector2(1f, 0.5f), V(0f, -0.24f), V(0.2f, 0f), V(0f, 0.24f));
        Lathe(Torso, fur, V(0f, 1.3f, 0f), new Vector2(1f, 0.85f), V(0.76f, -0.16f), V(0.98f, 0f), V(0.72f, 0.2f), V(0.5f, 0.16f));
        for (var i = 0; i < 7; i++) Tube(Torso, cape, P((i - 3) * 0.24f, 1.25f, -0.62f, 0.2f), P((i - 3) * 0.3f, 0.3f, -0.95f, 0.22f), P((i - 3) * 0.36f, -0.95f, -1.15f, 0.2f));
        Face(Paint(Skin), soul);
        Beard(Paint(0.88f, 0.88f, 0.84f), 0.95f, 1.35f, V(0f, 0.12f, 0.4f));
        for (var i = 0; i < 2; i++) Lathe(Head, gold, V(-0.2f + i * 0.4f, -0.72f, 0.55f), Vector2.one, V(0.1f, -0.08f), V(0.17f, 0f), V(0.1f, 0.08f));
        Lathe(Head, gold, V(0f, 0.7f, 0f), Vector2.one, V(0.44f, 0f), V(0.52f, 0f), V(0.55f, 0.22f), V(0.47f, 0.22f), V(0.44f, 0f));
        for (var i = 0; i < 8; i++)
        {
            var turn = Quaternion.Euler(0f, i * 45f, 0f);
            Spike(Head, gold, V(0f, 0.88f, 0f) + turn * V(0f, 0f, 0.5f), V(0f, 1.32f + (i == 0 ? 0.2f : 0f), 0f) + turn * V(0f, 0f, 0.6f), 0.13f);
            Bead(Head, i % 2 == 0 ? soul : Glow(new Color(1f, 0.2f, 0.25f)), V(0f, 0.82f, 0f) + turn * V(0f, 0f, 0.55f), 0.14f);
        }
        foreach (var side in Sides)
        {
            Ball(Torso, armor, V(1.1f * side, 1.3f, 0f), V(0.95f, 0.75f, 0.95f));
            Lathe(Torso, gold, V(1.12f * side, 1.2f, 0f), Vector2.one, V(0.46f, -0.05f), V(0.52f, 0f), V(0.46f, 0.05f));
            Spike(Torso, gold, V(1.25f * side, 1.55f, 0f), V(1.5f * side, 1.98f, 0f), 0.13f);
            Lathe(side < 0f ? ArmLeft : ArmRight, gold, V(0.07f * side, -0.95f, 0.14f), Vector2.one, V(0.24f, -0.22f), V(0.3f, 0f), V(0.33f, 0.22f));
        }
        var hammer = Joint("Hammer", HandAt.x, HandAt.y, HandAt.z, ArmRight);
        Tube(hammer, Paint(Wood), P(0f, 0f, -0.6f, 0.08f), P(0f, 0f, 1.6f, 0.09f));
        Block(hammer, armor, V(0f, 0f, 1.7f), V(0.62f, 1.25f, 0.66f), 0.12f);
        foreach (var up in Sides) Block(hammer, gold, V(0f, 0.55f * up, 1.7f), V(0.72f, 0.2f, 0.76f), 0.08f);
        Ball(hammer, soul, V(0.3f, 0f, 1.7f), 0.3f);
        Ball(hammer, soul, V(-0.3f, 0f, 1.7f), 0.3f);
    }
}

/// <summary>Yog-Dzewa: a rooted mountain of flesh, eyes all over, one great eye, a mouth, and writhing tentacles.</summary>
public sealed class PrototypeYogModel : PrototypeCreatureModel
{
    public override string Id => "yog";
    protected override float Size => 1.6f;

    protected override void Build()
    {
        var flesh = Paint(0.4f, 0.1f, 0.16f, 0.5f);
        var dark = Paint(0.23f, 0.05f, 0.1f, 0.5f);
        var white = Paint(0.92f, 0.86f, 0.72f, 0.8f);
        var iris = Glow(new Color(1f, 0.3f, 0.1f), 1.8f);
        var pupil = Paint(Black, 0.9f);
        Lathe(Root, flesh, Vector3.zero, new Vector2(1f, 0.92f), V(1.95f, 0f), V(1.7f, 0.3f), V(1.45f, 0.95f), V(1.5f, 1.8f), V(1.4f, 2.7f), V(1f, 3.4f), V(0.45f, 3.8f), V(0f, 3.9f));
        for (var i = 0; i < 12; i++) // folds and roots
        {
            var turn = Quaternion.Euler(0f, 40f + i * 25.5f, 0f); // none over the mouth
            Tube(Root, i % 2 == 0 ? dark : flesh, P(turn * V(0f, 0f, 1.25f) + V(0f, 1.6f, 0f), 0.22f), P(turn * V(0.1f, 0f, 1.55f) + V(0f, 0.7f, 0f), 0.3f), P(turn * V(0f, 0f, 2.05f) + V(0f, 0.14f, 0f), 0.2f), P(turn * V(0.3f, 0f, 2.6f) + V(0f, 0.06f, 0f), 0.03f));
        }
        var eye = Joint("Head", 0f, 2.65f, 0.95f);
        Ball(eye, white, Vector3.zero, V(1.5f, 1.45f, 1.1f));
        Ball(eye, iris, V(0f, 0f, 0.42f), V(0.86f, 0.86f, 0.34f));
        Ball(eye, pupil, V(0f, 0f, 0.54f), V(0.24f, 0.7f, 0.18f));
        Tube(Root, dark, P(-0.9f, 2.6f, 1.1f, 0.14f), P(-0.5f, 3.25f, 1.28f, 0.22f), P(0f, 3.42f, 1.3f, 0.26f), P(0.5f, 3.25f, 1.28f, 0.22f), P(0.9f, 2.6f, 1.1f, 0.14f));
        Tube(Root, dark, P(-0.9f, 2.6f, 1.1f, 0.13f), P(-0.5f, 2f, 1.38f, 0.18f), P(0f, 1.85f, 1.42f, 0.2f), P(0.5f, 2f, 1.38f, 0.18f), P(0.9f, 2.6f, 1.1f, 0.13f));
        // A mouth below it.
        Ball(Root, Paint(0.12f, 0.01f, 0.03f), V(0f, 1.2f, 1.2f), V(1.5f, 0.72f, 0.5f));
        for (var i = 0; i < 9; i++)
        {
            var x = (i - 4) * 0.155f;
            var lift = 0.3f - Mathf.Abs(i - 4) * 0.05f;
            Spike(Root, Paint(Bone), V(x, 1.2f + lift, 1.4f), V(x, 1.22f, 1.55f), 0.08f);
            Spike(Root, Paint(Bone), V(x + 0.07f, 1.2f - lift, 1.4f), V(x + 0.07f, 1.18f, 1.55f), 0.08f);
        }
        for (var i = 0; i < 13; i++) // the other eyes
        {
            var turn = Quaternion.Euler(0f, 62f + i * 73f % 236f, 0f);
            var height = 0.9f + i * 0.23f % 2.5f;
            var out_ = height > 2.7f ? 1.2f : 1.42f;
            var at = turn * V(0f, 0f, out_) + V(0f, height, 0f);
            var size = 0.34f + i % 3 * 0.12f;
            Ball(Root, dark, at, size * 1.35f);
            Ball(Root, white, at + turn * V(0f, 0f, size * 0.24f), size * 1.05f);
            Ball(Root, iris, at + turn * V(0f, 0f, size * 0.66f), size * 0.5f);
        }
        for (var i = 0; i < 9; i++) // tentacles around the crown
        {
            var turn = Quaternion.Euler(0f, 32f + i * 37f, 0f);
            var at = turn * V(0f, 0f, 0.95f);
            var tentacle = Joint($"Tail_{i}", at.x, 3.1f, at.z);
            var tall = 1.3f + i % 3 * 0.35f;
            Tube(tentacle, i % 2 == 0 ? flesh : dark, P(0f, -0.2f, 0f, 0.3f), P(turn * V(0.1f, tall * 0.45f, 0.55f), 0.22f), P(turn * V(-0.15f, tall * 0.85f, 0.75f), 0.14f), P(turn * V(0.2f, tall, 1.25f), 0.03f));
            for (var j = 0; j < 3; j++) Bead(tentacle, white, turn * V(0.02f, tall * (0.3f + j * 0.2f), 0.68f + j * 0.06f), 0.14f - j * 0.025f);
        }
    }
}
