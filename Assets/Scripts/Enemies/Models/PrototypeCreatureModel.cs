using UnityEngine;

/// <summary>
/// Presentation only: base of the creatures and bosses below the sewers, built from primitives in
/// the same chunky style as the gnoll. Subclasses add their parts to the rig in Build, out of the
/// shared pieces here (limbs, head, boxes, glowing paint). All face +Z.
/// </summary>
public abstract class PrototypeCreatureModel
{
    protected static readonly Color Iron = new(0.36f, 0.38f, 0.43f);
    protected static readonly Color DarkIron = new(0.17f, 0.18f, 0.22f);
    protected static readonly Color Brass = new(0.82f, 0.6f, 0.22f);
    protected static readonly Color Bone = new(0.86f, 0.83f, 0.72f);
    protected static readonly Color Black = new(0.06f, 0.05f, 0.07f);

    /// <summary>The model name in the creature's data.</summary>
    public abstract string Id { get; }
    protected abstract void Build(Transform rig);

    public GameObject Create(Transform parent, float floorY)
    {
        var holder = new GameObject($"Model_{Id}");
        holder.transform.SetParent(parent, false);
        var rig = new GameObject("Rig").transform;
        rig.SetParent(holder.transform, false);
        rig.localPosition = new Vector3(0f, floorY, 0f);
        Build(rig);
        // The shared code-driven gait and lunge (it follows the enemy and turns smoothly).
        holder.AddComponent<PrototypeMobWalkMotion>();
        return holder;
    }

    // ---------------- Shared parts ----------------

    protected static readonly float[] Sides = { -1f, 1f };

    /// <summary>Two legs (skipped when `leg` is null) and two forward-hanging arms.</summary>
    protected static void Limbs(Transform rig, Material leg, Material arm, float legWidth, float legHeight, float armWidth, float shoulder,
        float shoulderHeight, float armLength)
    {
        foreach (var side in Sides)
        {
            if (leg != null)
            {
                var x = Mathf.Max(0.32f, legWidth * 0.72f) * side;
                Box(rig, new Vector3(x, legHeight * 0.5f, 0f), new Vector3(legWidth, legHeight, legWidth), leg);
                Box(rig, new Vector3(x, 0.14f, 0.16f), new Vector3(legWidth * 1.15f, 0.28f, legWidth + 0.4f), leg);
            }
            Box(rig, new Vector3(shoulder * side, shoulderHeight - armLength * 0.25f, 0.05f), new Vector3(armWidth, armLength * 0.55f, armWidth), arm, -8f);
            Box(rig, new Vector3(shoulder * side, shoulderHeight - armLength * 0.72f, 0.35f), new Vector3(armWidth * 0.9f, armLength * 0.6f, armWidth * 0.9f), arm, -38f);
        }
    }

    protected static void Head(Transform rig, float height, float size, Material skin, Material eyes, float eyeSize, float forward = 0.05f)
    {
        Box(rig, new Vector3(0f, height, forward), new Vector3(size, size * 0.92f, size), skin);
        foreach (var side in Sides)
            Part(rig, PrimitiveType.Sphere, new Vector3(size * 0.24f * side, height + size * 0.08f, forward + size * 0.5f), new Vector3(eyeSize, eyeSize, 0.1f), eyes);
    }

    protected static void KeyRing(Transform rig, Vector3 at, float size)
    {
        var brass = Paint(Brass, 0.6f);
        Part(rig, PrimitiveType.Cylinder, at, new Vector3(size, 0.05f, size), brass, 90f);
        for (var i = -1; i <= 1; i++)
        {
            Box(rig, at + new Vector3(i * size * 0.4f, -size * 0.8f, 0.05f), new Vector3(size * 0.14f, size, 0.07f), brass, 0f, 0f, i * 14f);
            Box(rig, at + new Vector3(i * size * 0.5f + 0.06f, -size * 1.2f, 0.05f), new Vector3(size * 0.3f, size * 0.16f, 0.07f), brass);
        }
    }

    protected static Material Paint(Color color, float smoothness = 0.1f) => PrototypeModelPaint.Get(color, smoothness);
    protected static Material Glow(Color color, float strength = 1.6f) => PrototypeModelPaint.Get(color, color * strength, 0.5f);

    protected static void Box(Transform parent, Vector3 position, Vector3 scale, Material material, float pitch = 0f, float yaw = 0f, float roll = 0f) =>
        PrototypeModelPaint.Part(parent, PrimitiveType.Cube, position, scale, material, Quaternion.Euler(pitch, yaw, roll));

    protected static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, float pitch = 0f) =>
        PrototypeModelPaint.Part(parent, type, position, scale, material, Quaternion.Euler(pitch, 0f, 0f));
}
