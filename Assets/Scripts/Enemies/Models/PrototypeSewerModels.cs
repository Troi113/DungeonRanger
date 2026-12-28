using UnityEngine;

/// <summary>Swarm of Flies: fat flies circling each other.</summary>
public sealed class PrototypeSwarmModel : PrototypeCreatureModel
{
    public override string Id => "swarm";
    protected override float Hover => 0.9f;

    protected override void Build()
    {
        var shell = Paint(0.13f, 0.17f, 0.2f, 0.6f);
        var belly = Paint(0.24f, 0.34f, 0.24f, 0.6f);
        var eyes = Glow(new Color(0.85f, 0.18f, 0.12f), 0.6f);
        var wings = Paint(0.75f, 0.82f, 0.85f, 0.7f);
        for (var i = 0; i < 8; i++)
        {
            var turn = Quaternion.Euler(0f, i * 137f, 0f);
            var at = turn * V(0f, 0f, 0.35f + i % 3 * 0.42f) + V(0f, 0.6f + i * 0.3f, 0f);
            var size = 0.75f + i % 3 * 0.16f;
            var fly = Joint($"Orbit_{i}", at.x, at.y, at.z, Root, 0f, i * 90f);
            Ball(fly, belly, V(0f, 0f, -0.3f) * size, V(0.46f, 0.42f, 0.64f) * size, -12f);
            Ball(fly, shell, V(0f, 0.06f, 0.05f) * size, V(0.4f, 0.4f, 0.4f) * size);
            Ball(fly, shell, V(0f, 0.03f, 0.3f) * size, V(0.3f, 0.28f, 0.24f) * size);
            foreach (var side in Sides)
            {
                Ball(fly, eyes, V(0.12f * side, 0.07f, 0.36f) * size, V(0.17f, 0.2f, 0.16f) * size);
                var wing = Joint(side < 0f ? "Wing_L" : "Wing_R", 0.1f * side * size, 0.22f * size, 0f, fly);
                Sheet(wing, wings, V(0f, 0f, 0.05f) * size, V(0.3f * side, 0.12f, 0.1f) * size, V(0.55f * side, 0.18f, -0.1f) * size, V(0.52f * side, 0.16f, -0.36f) * size, V(0.2f * side, 0.04f, -0.3f) * size);
                for (var leg = 0; leg < 3; leg++)
                    Thin(fly, shell, P(V(0.1f * side, -0.12f, 0.16f - leg * 0.15f) * size, 0.025f), P(V(0.26f * side, -0.18f, 0.18f - leg * 0.18f) * size, 0.02f), P(V(0.28f * side, -0.36f, 0.14f - leg * 0.2f) * size, 0.012f));
            }
        }
    }
}

/// <summary>Fetid Rat: a bloated, mangy rat with sores and a naked tail.</summary>
public sealed class PrototypeFetidRatModel : PrototypeCreatureModel
{
    public override string Id => "fetid_rat";

    protected override void Build()
    {
        var fur = Paint(0.36f, 0.4f, 0.24f);
        var mange = Paint(0.5f, 0.44f, 0.34f);
        var skin = Paint(0.72f, 0.5f, 0.48f);
        var sores = Glow(new Color(0.6f, 0.9f, 0.2f), 0.8f);
        var teeth = Paint(Bone);
        Tube(Root, fur, P(0f, 1f, -1.5f, 0.55f), P(0f, 1.3f, -0.8f, 0.98f), P(0f, 1.25f, 0.1f, 0.85f), P(0f, 1.2f, 0.75f, 0.55f));
        Ball(Root, mange, V(0.35f, 1.75f, -0.8f), V(1f, 0.8f, 1.2f), 0f, 0f, -20f);
        for (var i = 0; i < 9; i++)
        {
            var turn = Quaternion.Euler(0f, 0f, -80f + i * 20f);
            Bead(Root, sores, V(0f, 1.3f, -1.4f + i * 0.27f % 1.7f) + turn * V(0f, 0.9f, 0f), 0.16f + i % 3 * 0.07f);
            Spike(Root, fur, V(0f, 1.3f, -1.3f + i * 0.2f) + turn * V(0f, 0.7f, 0f), V(0f, 1.3f, -1.7f + i * 0.2f) + turn * V(0f, 1.25f, 0f), 0.12f);
        }
        var head = Joint("Head", 0f, 1.35f, 0.95f);
        Tube(head, fur, P(0f, 0f, -0.2f, 0.5f), P(0f, 0f, 0.35f, 0.46f), P(0f, -0.14f, 0.85f, 0.24f), P(0f, -0.2f, 1.1f, 0.14f));
        Ball(head, skin, V(0f, -0.14f, 1.24f), V(0.2f, 0.16f, 0.16f));
        Eyes(head, sores, V(0f, 0.18f, 0.62f), 0.27f, 0.17f);
        foreach (var side in Sides)
        {
            Ball(head, fur, V(0.42f * side, 0.42f, 0.05f), V(0.5f, 0.56f, 0.14f), -10f, 25f * side, -20f * side);
            Ball(head, skin, V(0.43f * side, 0.42f, 0.11f), V(0.36f, 0.42f, 0.08f), -10f, 25f * side, -20f * side);
            Spike(head, teeth, V(0.05f * side, -0.32f, 1.08f), V(0.05f * side, -0.6f, 1.1f), 0.05f);
            for (var i = 0; i < 3; i++) Thin(head, teeth, P(0.12f * side, -0.18f, 1f, 0.012f), P(0.6f * side, -0.3f + i * 0.16f, 0.95f, 0.005f));
            foreach (var front in Sides)
            {
                var leg = Joint(front * side < 0f ? "Leg_L" : "Leg_R", 0.58f * side, 0.85f, front > 0f ? 0.4f : -0.95f);
                Tube(leg, fur, P(0f, 0.1f, 0f, front > 0f ? 0.24f : 0.38f), P(0.08f * side, -0.35f, 0.08f, 0.16f), P(0.05f * side, -0.72f, 0f, 0.1f));
                Ball(leg, skin, V(0.05f * side, -0.77f, 0.14f), V(0.26f, 0.16f, 0.42f));
            }
        }
        var tail = Joint("Tail", 0f, 0.95f, -1.85f);
        Tube(tail, skin, P(0f, 0f, 0.1f, 0.17f), P(0.2f, -0.35f, -0.7f, 0.13f), P(-0.15f, -0.55f, -1.4f, 0.09f), P(0.2f, -0.45f, -2.1f, 0.03f));
    }
}
