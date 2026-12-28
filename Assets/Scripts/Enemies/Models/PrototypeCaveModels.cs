using UnityEngine;

// The caves' creatures. All face +Z. Original work (generated in code).

public sealed class PrototypeCaveBatModel : PrototypeCreatureModel
{
    public override string Id => "cave_bat";

    protected override void Build(Transform rig)
    {
        var fur = Paint(new Color(0.34f, 0.24f, 0.33f));
        var wing = Paint(new Color(0.52f, 0.28f, 0.35f));
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.7f, 0f), new Vector3(1.25f, 1.15f, 1.5f), fur);
        Head(rig, 3.1f, 0.85f, fur, Glow(new Color(1f, 0.25f, 0.2f)), 0.2f, 0.7f);
        foreach (var side in Sides)
        {
            Box(rig, new Vector3(0.32f * side, 3.75f, 0.65f), new Vector3(0.28f, 0.6f, 0.12f), wing, 0f, 0f, -14f * side);
            Box(rig, new Vector3(1.25f * side, 3f, -0.1f), new Vector3(1.6f, 0.07f, 1.35f), wing, 0f, 0f, 22f * side);
            Box(rig, new Vector3(2.45f * side, 3.05f, -0.2f), new Vector3(1.2f, 0.07f, 0.95f), wing, 0f, 0f, -20f * side);
            Box(rig, new Vector3(0.14f * side, 2.72f, 1.12f), new Vector3(0.09f, 0.26f, 0.07f), Paint(Bone));
        }
    }
}

public class PrototypeStoneBruteModel : PrototypeCreatureModel
{
    public override string Id => "stone_brute";
    protected virtual float Size => 1f;
    protected virtual Color GlowColor => new(1f, 0.75f, 0.3f);
    /// <summary>Anything growing from a shoulder (`side` is -1 or 1).</summary>
    protected virtual void Shoulder(Transform rig, float side, Material glow) { }

    protected override void Build(Transform rig)
    {
        rig.localScale = Vector3.one * Size;
        var stone = Paint(new Color(0.46f, 0.4f, 0.35f));
        var light = Paint(new Color(0.6f, 0.53f, 0.45f));
        var glow = Glow(GlowColor);
        foreach (var side in Sides)
        {
            Box(rig, new Vector3(0.65f * side, 0.7f, 0f), new Vector3(0.85f, 1.4f, 0.95f), stone, 0f, 8f * side);
            Box(rig, new Vector3(1.65f * side, 3f, 0.1f), new Vector3(0.95f, 1.2f, 1f), light, 0f, 12f * side, 10f * side);
            Box(rig, new Vector3(1.8f * side, 1.55f, 0.45f), new Vector3(1.05f, 1.7f, 1.1f), stone, -15f, -8f * side);
            Shoulder(rig, side, glow);
        }
        Box(rig, new Vector3(0f, 2.35f, 0f), new Vector3(2.3f, 1.9f, 1.6f), stone, 8f, 5f);
        Box(rig, new Vector3(0.2f, 3.35f, -0.25f), new Vector3(1.9f, 0.8f, 1.3f), light, 0f, -12f, 4f);
        Box(rig, new Vector3(0f, 2.3f, 0.82f), new Vector3(0.16f, 1.1f, 0.1f), glow, 0f, 0f, 24f);
        Box(rig, new Vector3(0.35f, 2.55f, 0.82f), new Vector3(0.12f, 0.7f, 0.1f), glow, 0f, 0f, -38f);
        Head(rig, 3.6f, 1f, light, glow, 0.22f, 0.75f);
        Box(rig, new Vector3(0f, 3.18f, 0.95f), new Vector3(1.05f, 0.35f, 0.85f), stone);
    }
}

public sealed class PrototypeWebSpinnerModel : PrototypeCreatureModel
{
    public override string Id => "web_spinner";

    protected override void Build(Transform rig)
    {
        var shell = Paint(new Color(0.2f, 0.16f, 0.14f), 0.35f);
        var mark = Glow(new Color(0.55f, 1f, 0.3f));
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 1.6f, -0.95f), new Vector3(1.9f, 1.6f, 2.1f), shell);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 1.35f, 0.45f), new Vector3(1.2f, 0.95f, 1.2f), shell);
        Box(rig, new Vector3(0f, 2.36f, -1f), new Vector3(0.4f, 0.12f, 0.9f), mark, 0f, 45f);
        for (var i = 0; i < 4; i++)
        {
            Part(rig, PrimitiveType.Sphere, new Vector3(-0.36f + i * 0.24f, 1.6f + (i is 1 or 2 ? 0.12f : 0f), 0.96f), Vector3.one * 0.17f, mark);
            foreach (var side in Sides)
            {
                var z = 0.75f - i * 0.45f;
                var yaw = (28f - i * 20f) * -side;
                Box(rig, new Vector3(1.05f * side, 1.75f, z), new Vector3(1.35f, 0.15f, 0.15f), shell, 0f, yaw, 32f * side);
                Box(rig, new Vector3(2f * side, 1.05f, z + (1.2f - i * 0.75f) * 0.3f), new Vector3(0.14f, 2.15f, 0.14f), shell, 0f, yaw, 14f * side);
            }
        }
        foreach (var side in Sides) Box(rig, new Vector3(0.2f * side, 0.98f, 1.05f), new Vector3(0.12f, 0.5f, 0.12f), Paint(Bone));
    }
}
