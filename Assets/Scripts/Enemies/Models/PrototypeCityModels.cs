using UnityEngine;

/// <summary>Fire Elemental: a living flame around a burning core, with embers circling it.</summary>
public sealed class PrototypeElementalModel : PrototypeCreatureModel
{
    public override string Id => "elemental";
    protected override float Hover => 0.35f;

    protected override void Build()
    {
        var outer = Glow(new Color(0.95f, 0.3f, 0.06f), 1.3f);
        var middle = Glow(new Color(1f, 0.58f, 0.12f), 1.7f);
        var core = Glow(new Color(1f, 0.9f, 0.5f), 2.2f);
        var dark = Paint(0.25f, 0.05f, 0.02f);
        Lathe(Root, outer, Vector3.zero, Vector2.one, V(0f, 0.1f), V(0.22f, 0.4f), V(0.62f, 1f), V(0.8f, 1.7f), V(0.62f, 2.2f), V(0.36f, 2.5f), V(0f, 2.6f));
        for (var i = 0; i < 9; i++)
        {
            var turn = Quaternion.Euler(0f, 60f + i * 30f, 0f); // open in front, so the face shows
            var up = 2.6f + i % 3 * 0.45f;
            Tube(Root, i % 2 == 0 ? outer : middle, P(turn * V(0f, 0f, 0.55f) + V(0f, 1.2f, 0f), 0.2f), P(turn * V(0.15f, 0f, 0.85f) + V(0f, 1.9f, 0f), 0.24f),
                P(turn * V(0f, 0f, 0.62f) + V(0f, up, 0f), 0.15f), P(turn * V(0.18f, 0f, 0.4f) + V(0f, up + 0.6f, 0f), 0.02f));
        }
        var head = Joint("Head", 0f, 2.6f, 0f);
        Ball(head, middle, V(0f, 0.3f, 0.1f), V(1f, 1f, 0.95f));
        for (var i = 0; i < 7; i++)
        {
            var angle = (i - 3) * 22f * Mathf.Deg2Rad;
            var tall = 1.25f - Mathf.Abs(i - 3) * 0.16f;
            Tube(head, i % 2 == 0 ? middle : outer, P(Mathf.Sin(angle) * 0.35f, 0.5f, -0.08f, 0.22f), P(Mathf.Sin(angle) * 0.6f, 0.5f + tall * 0.6f, -0.2f, 0.15f), P(Mathf.Sin(angle) * 0.45f, 0.5f + tall, -0.1f, 0.02f));
        }
        foreach (var side in Sides)
        {
            Ball(head, dark, V(0.22f * side, 0.36f, 0.5f), V(0.3f, 0.24f, 0.2f), 0f, 0f, 22f * side);
            Bead(head, core, V(0.21f * side, 0.35f, 0.6f), 0.12f);
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", 0.78f * side, 2.05f, 0f);
            Tube(arm, outer, P(0f, 0f, 0f, 0.26f), P(0.38f * side, -0.4f, 0.12f, 0.2f), P(0.3f * side, -0.95f, 0.45f, 0.22f));
            for (var i = 0; i < 4; i++) Spike(arm, middle, V(0.3f * side + (i - 1.5f) * 0.1f, -1f, 0.5f), V(0.3f * side + (i - 1.5f) * 0.2f, -1.25f, 0.92f), 0.1f);
        }
        Ball(head, dark, V(0f, 0.05f, 0.54f), V(0.4f, 0.16f, 0.16f));
        for (var i = 0; i < 5; i++)
        {
            var at = Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, 1.25f);
            Ball(Joint($"Orbit_{i}", at.x, 0.8f + i * 0.5f, at.z), core, Vector3.zero, V(0.16f, 0.24f, 0.16f));
        }
    }
}

/// <summary>Base of the dwarves: short, broad and bearded.</summary>
public abstract class PrototypeDwarfModel : PrototypeHumanoidModel
{
    protected override float Size => 0.88f;
    protected virtual Color Skin => new(0.72f, 0.52f, 0.4f);

    protected Frame Dwarf(Color leg, Color body, Color sleeve)
    {
        var frame = Frame.Person(Paint(leg), Paint(Leather), Paint(body), Paint(sleeve), Paint(Skin));
        frame.Hip = 1.2f;
        frame.HipWidth = 0.36f;
        frame.Torso = 1.4f;
        frame.Chest = 0.84f;
        frame.Waist = 0.68f;
        frame.Depth = 0.78f;
        frame.Shoulder = 0.92f;
        frame.Arm = 1.4f;
        frame.LegRadius = 0.31f;
        frame.ArmRadius = 0.25f;
        return frame;
    }

    protected void Face(Material skin, Material eyes)
    {
        Ball(Head, skin, V(0f, 0.38f, 0f), V(0.9f, 0.92f, 0.86f));
        Ball(Head, skin, V(0f, 0.34f, 0.47f), V(0.26f, 0.26f, 0.28f));
        foreach (var side in Sides) Ball(Head, skin, V(0.46f * side, 0.38f, 0f), V(0.18f, 0.3f, 0.2f));
        Eyes(Head, eyes, V(0f, 0.48f, 0.39f), 0.19f, 0.11f);
    }
}

/// <summary>Dwarf Warlock: a long violet robe, a deep hood with a beard spilling out, and shadow in the hands.</summary>
public sealed class PrototypeWarlockModel : PrototypeDwarfModel
{
    public override string Id => "warlock";
    protected override bool HasLegs => false;
    protected override Frame Shape() => Dwarf(Black, new Color(0.3f, 0.16f, 0.42f), new Color(0.3f, 0.16f, 0.42f));

    protected override void Dress()
    {
        var robe = Paint(0.3f, 0.16f, 0.42f);
        var trim = Paint(Brass, 0.6f);
        var magic = Glow(new Color(0.7f, 0.3f, 1f), 2f);
        Robe(robe, trim, 1.2f, 1.3f);
        Belt(0.7f, 0.05f, 0.8f, trim, magic);
        Face(Paint(Skin * 0.75f), magic);
        Hood(Paint(0.22f, 0.11f, 0.32f), 0.95f);
        Beard(Paint(0.62f, 0.6f, 0.66f), 0.8f, 1.15f, V(0f, 0.12f, 0.4f));
        Lathe(Torso, trim, V(0f, 1.2f, 0f), new Vector2(1f, 0.82f), V(0.86f, -0.08f), V(0.9f, 0f), V(0.76f, 0.1f));
        foreach (var side in Sides)
        {
            var arm = side < 0f ? ArmLeft : ArmRight;
            Lathe(arm, robe, V(0.05f * side, HandAt.y + 0.28f, HandAt.z - 0.12f), Vector2.one, V(0.42f, -0.18f), V(0.36f, 0.1f), V(0.24f, 0.5f));
            Ball(arm, magic, HandAt + V(0f, -0.1f, 0.3f), 0.36f);
            for (var i = 0; i < 4; i++) Spike(arm, magic, HandAt + V(0f, 0f, 0.3f), HandAt + V(0f, 0f, 0.3f) + Quaternion.Euler(0f, 0f, i * 90f + 45f) * V(0f, 0.38f, 0.12f), 0.07f);
        }
    }
}

/// <summary>Dwarf Monk: bare-armed in a wrapped robe, with prayer beads and bound fists.</summary>
public class PrototypeMonkModel : PrototypeDwarfModel
{
    public override string Id => "monk";
    protected virtual Color Cloth => new(0.75f, 0.45f, 0.16f);

    protected override Frame Shape()
    {
        var frame = Dwarf(new Color(0.32f, 0.24f, 0.18f), Cloth, Skin);
        frame.Hunch = 7f;
        return frame;
    }

    protected override void Dress()
    {
        var skin = Paint(Skin);
        var cloth = Paint(Cloth * 0.8f);
        var wraps = Paint(0.85f, 0.8f, 0.68f);
        var beads = Paint(0.35f, 0.14f, 0.1f, 0.6f);
        Belt(0.7f, 0.06f, 0.8f, Paint(0.25f, 0.16f, 0.14f), Paint(0.25f, 0.16f, 0.14f));
        Lathe(Torso, cloth, Vector3.zero, new Vector2(1f, 0.82f), V(0.84f, -0.72f), V(0.78f, -0.4f), V(0.7f, 0f));
        Ball(Torso, skin, V(0.24f, 1.02f, 0.3f), V(0.8f, 0.72f, 0.72f));
        Tube(Torso, cloth, P(-0.6f, 1.25f, 0.12f, 0.2f), P(-0.1f, 0.9f, 0.62f, 0.19f), P(0.52f, 0.2f, 0.46f, 0.17f));
        for (var i = 0; i < 13; i++)
        {
            var angle = Mathf.PI * i / 12f;
            Bead(Torso, beads, V(Mathf.Cos(angle) * 0.56f, 1.36f - Mathf.Sin(angle) * 0.5f, 0.22f + Mathf.Sin(angle) * 0.48f), 0.17f);
        }
        Face(skin, Paint(Black, 0.7f));
        Beard(Paint(0.4f, 0.2f, 0.1f), 0.72f, 0.8f, V(0f, 0.1f, 0.38f));
        foreach (var side in Sides)
        {
            Ball(Head, Paint(0.4f, 0.2f, 0.1f), V(0.2f * side, 0.6f, 0.42f), V(0.26f, 0.09f, 0.1f), 0f, 0f, -12f * side);
            var arm = side < 0f ? ArmLeft : ArmRight;
            for (var i = 0; i < 4; i++) Lathe(arm, wraps, Vector3.Lerp(V(0.08f * side, -0.8f, 0.06f), HandAt, i / 3f), Vector2.one, V(0.2f, -0.09f), V(0.245f, 0f), V(0.2f, 0.09f));
            Ball(arm, wraps, HandAt, V(0.48f, 0.5f, 0.5f));
        }
        Headwear();
    }

    protected virtual void Headwear() => Tube(Head, Paint(0.4f, 0.2f, 0.1f), P(0f, 0.82f, -0.14f, 0.13f), P(0f, 1.05f, -0.3f, 0.11f), P(0f, 0.75f, -0.72f, 0.03f));
}

/// <summary>Senior Monk: red robes, a wide straw hat.</summary>
public sealed class PrototypeSeniorMonkModel : PrototypeMonkModel
{
    public override string Id => "senior_monk";
    protected override Color Cloth => new(0.58f, 0.12f, 0.12f);
    protected override void Headwear() => Lathe(Head, Paint(0.78f, 0.64f, 0.36f), V(0f, 0.68f, -0.02f), Vector2.one, V(0f, 0.02f), V(1.02f, -0.12f), V(1.06f, -0.08f), V(0.6f, 0.2f), V(0.24f, 0.42f), V(0f, 0.5f));
}

/// <summary>Golem: heaps of clay and stone held together by glowing runes.</summary>
public sealed class PrototypeGolemModel : PrototypeCreatureModel
{
    public override string Id => "golem";
    protected override float Size => 0.95f;

    protected override void Build()
    {
        var clay = Paint(0.55f, 0.4f, 0.3f, 0.1f);
        var stone = Paint(0.38f, 0.33f, 0.32f, 0.1f);
        var rune = Glow(new Color(1f, 0.75f, 0.25f));
        foreach (var side in Sides)
        {
            var leg = Joint(side < 0f ? "Leg_L" : "Leg_R", 0.55f * side, 1.35f, 0f);
            Block(leg, clay, V(0f, -0.3f, 0f), V(0.72f, 0.85f, 0.75f), 0.22f, 0f, 0f, 4f * side);
            Block(leg, stone, V(0.03f * side, -0.98f, 0.1f), V(0.86f, 0.72f, 1.05f), 0.2f);
        }
        var torso = Joint("Torso", 0f, 1.4f, 0f, Root, 8f);
        Block(torso, clay, V(0f, 0.2f, 0f), V(1.5f, 0.7f, 1f), 0.25f);
        Block(torso, clay, V(0f, 1.15f, 0f), V(2.15f, 1.5f, 1.35f), 0.42f);
        Block(torso, stone, V(-0.5f, 1.3f, 0.56f), V(0.8f, 0.85f, 0.4f), 0.14f, 0f, 0f, 8f);
        Block(torso, stone, V(0.52f, 1.15f, 0.58f), V(0.78f, 0.75f, 0.38f), 0.14f, 0f, 0f, -6f);
        Block(torso, stone, V(0f, 1.6f, -0.55f), V(1.3f, 0.7f, 0.6f), 0.2f);
        // The rune in its chest.
        Lathe(torso, rune, V(0f, 1.2f, 0.72f), Vector2.one, V(0f, -0.32f), V(0.15f, 0f), V(0f, 0.32f));
        Block(torso, rune, V(0f, 0.55f, 0.55f), V(0.7f, 0.07f, 0.08f), 0.03f);
        foreach (var side in Sides)
        {
            Thin(torso, rune, P(0.25f * side, 1.5f, 0.78f, 0.03f), P(0.55f * side, 1.32f, 0.8f, 0.035f), P(0.45f * side, 0.95f, 0.8f, 0.03f));
            Ball(torso, stone, V(1.15f * side, 1.65f, 0f), V(1.05f, 0.95f, 1.1f));
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", 1.3f * side, 1.5f, 0f, torso, -8f);
            Block(arm, clay, V(0.1f * side, -0.5f, 0f), V(0.6f, 0.9f, 0.62f), 0.2f);
            Block(arm, stone, V(0.12f * side, -1.3f, 0.15f), V(0.84f, 0.95f, 0.88f), 0.24f, -12f);
            Block(arm, rune, V(0.55f * side, -1.25f, 0.15f), V(0.06f, 0.5f, 0.1f), 0.02f, -12f);
            for (var i = 0; i < 3; i++) Block(arm, clay, V(0.12f * side + (i - 1) * 0.26f, -1.84f, 0.42f), V(0.23f, 0.42f, 0.34f), 0.1f, -20f);
        }
        var head = Joint("Head", 0f, 2.05f, 0.28f, torso, -8f);
        Block(head, clay, V(0f, 0.2f, 0.05f), V(0.92f, 0.76f, 0.82f), 0.24f);
        Block(head, stone, V(0f, 0.42f, 0.32f), V(0.96f, 0.24f, 0.4f), 0.1f, 8f);
        Block(head, stone, V(0f, -0.06f, 0.3f), V(0.7f, 0.26f, 0.4f), 0.1f);
        Eyes(head, rune, V(0f, 0.22f, 0.46f), 0.21f, 0.16f);
    }
}

/// <summary>Undead Dwarf: what the King calls back; a bony dwarf in rusted mail.</summary>
public sealed class PrototypeUndeadDwarfModel : PrototypeDwarfModel
{
    public override string Id => "undead_dwarf";
    protected override float Size => 0.8f;
    protected override Color Skin => new(0.5f, 0.6f, 0.48f);
    protected override Frame Shape() => Dwarf(new Color(0.35f, 0.32f, 0.26f), new Color(0.36f, 0.3f, 0.26f), Skin);

    protected override void Dress()
    {
        var rust = Paint(0.45f, 0.3f, 0.2f, 0.4f);
        var soul = Glow(new Color(0.4f, 1f, 0.7f), 1.8f);
        Belt(0.7f, 0.05f, 0.8f, Paint(Leather), rust);
        Lathe(Torso, rust, Vector3.zero, new Vector2(1f, 0.8f), V(0.82f, -0.42f), V(0.74f, 0f), V(0.75f, 0.45f), V(0.9f, 0.95f), V(0.82f, 1.2f));
        for (var i = 0; i < 3; i++) Thin(Torso, Paint(Bone), P(0.05f, 0.5f + i * 0.2f, 0.7f, 0.05f), P(0.5f, 0.52f + i * 0.2f, 0.6f, 0.05f), P(0.76f, 0.6f + i * 0.2f, 0.2f, 0.04f));
        Face(Paint(Skin), soul);
        Beard(Paint(0.7f, 0.72f, 0.66f), 0.75f, 0.75f, V(0f, 0.1f, 0.38f));
        Lathe(Head, rust, V(0f, 0.55f, -0.02f), Vector2.one, V(0.51f, -0.05f), V(0.49f, 0.2f), V(0.3f, 0.42f), V(0f, 0.5f));
        Spike(Head, rust, V(0f, 1f, 0f), V(0f, 1.35f, -0.05f), 0.09f);
        Blade(ArmRight, HandAt, 1.2f, rust, Paint(Leather));
    }
}
