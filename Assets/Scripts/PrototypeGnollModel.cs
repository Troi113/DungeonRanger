using UnityEngine;

/// <summary>
/// Presentation only: a gnoll scout built from primitives. A hunched, hyena-headed humanoid with
/// tan, dark-spotted fur, a bristling dark mane, round ears, glinting amber eyes, a leather belt
/// and a crude spear. A bit over half the ranger's height. Faces +Z. Original work (generated in code).
/// </summary>
public static class PrototypeGnollModel
{
    // The model is built about as tall as the ranger, then shrunk 40%.
    private const float ModelScale = 0.6f;

    private static readonly Color Fur = new(0.6f, 0.47f, 0.3f);
    private static readonly Color FurLight = new(0.76f, 0.65f, 0.46f);
    private static readonly Color Mane = new(0.2f, 0.14f, 0.09f);
    private static readonly Color Spots = new(0.32f, 0.23f, 0.13f);
    private static readonly Color Leather = new(0.3f, 0.19f, 0.11f);
    private static readonly Color Nose = new(0.07f, 0.05f, 0.05f);
    private static readonly Color Wood = new(0.4f, 0.28f, 0.15f);
    private static readonly Color Iron = new(0.42f, 0.42f, 0.45f);

    public static GameObject Create(Transform parent, float floorY)
    {
        var holder = new GameObject("Model_Gnoll");
        holder.transform.SetParent(parent, false);
        var rig = new GameObject("Rig").transform;
        rig.SetParent(holder.transform, false);
        rig.localPosition = new Vector3(0f, floorY, 0f);
        rig.localScale = Vector3.one * ModelScale;

        var fur = PrototypeModelPaint.Get(Fur, 0.05f);
        var furLight = PrototypeModelPaint.Get(FurLight, 0.05f);
        var mane = PrototypeModelPaint.Get(Mane, 0.05f);
        var spots = PrototypeModelPaint.Get(Spots, 0.05f);
        var leather = PrototypeModelPaint.Get(Leather, 0.25f);
        var nose = PrototypeModelPaint.Get(Nose, 0.5f);
        var eyes = PrototypeModelPaint.Get(new Color(1f, 0.72f, 0.2f), new Color(1f, 0.55f, 0.08f) * 1.6f, 0.6f);
        var wood = PrototypeModelPaint.Get(Wood, 0.1f);
        var iron = PrototypeModelPaint.Get(Iron, 0.5f);

        var hips = Pivot("Hips", rig, new Vector3(0f, 2.1f, 0f));
        var legs = new Transform[2];
        var arms = new Transform[2];
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            // Digitigrade legs: thigh forward, shin back, long foot.
            var leg = legs[i] = Pivot(i == 0 ? "Leg_L" : "Leg_R", hips, new Vector3(0.42f * side, 0f, 0f));
            Box(leg, new Vector3(0f, -0.5f, 0.12f), new Vector3(0.52f, 1.1f, 0.62f), fur, -15f);
            Box(leg, new Vector3(0f, -1.35f, -0.05f), new Vector3(0.36f, 1f, 0.38f), fur, 20f);
            Box(leg, new Vector3(0f, -1.97f, 0.2f), new Vector3(0.46f, 0.24f, 0.85f), mane, 0f);
        }

        var torso = Pivot("Torso", hips, new Vector3(0f, 0.05f, 0f));
        torso.localRotation = Quaternion.Euler(18f, 0f, 0f); // hunched forward
        Box(torso, new Vector3(0f, 0.95f, 0f), new Vector3(1.55f, 1.6f, 1.05f), fur, 0f);
        Box(torso, new Vector3(0f, 0.75f, 0.45f), new Vector3(1.1f, 1f, 0.3f), furLight, 0f);
        Box(torso, new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.32f, 1.15f), leather, 0f);
        Box(torso, new Vector3(0f, -0.3f, 0.52f), new Vector3(0.75f, 0.75f, 0.1f), leather, 0f);
        Box(torso, new Vector3(0.62f, 0.35f, -0.2f), new Vector3(0.35f, 0.45f, 0.5f), leather, 0f); // pouch
        // Bristling mane down the back and spots on the shoulders.
        for (var k = 0; k < 5; k++)
            Box(torso, new Vector3(0f, 0.9f + k * 0.28f, -0.55f + k * 0.04f), new Vector3(0.28f, 0.42f, 0.35f), mane, -25f);
        foreach (var spot in new[] { new Vector3(0.55f, 1.4f, -0.4f), new Vector3(-0.5f, 1.1f, -0.45f), new Vector3(0.3f, 0.7f, -0.5f),
                     new Vector3(-0.68f, 1.5f, 0.1f), new Vector3(0.7f, 1.2f, 0.2f) })
            Box(torso, spot, new Vector3(0.24f, 0.2f, 0.12f), spots, 0f);

        var head = Pivot("Head", torso, new Vector3(0f, 1.85f, 0.45f));
        head.localRotation = Quaternion.Euler(-14f, 0f, 0f); // looks up and ahead despite the hunch
        Box(head, new Vector3(0f, 0.35f, 0.15f), new Vector3(0.95f, 0.85f, 0.95f), fur, 0f);
        Box(head, new Vector3(0f, 0.18f, 0.85f), new Vector3(0.55f, 0.45f, 0.8f), furLight, 0f);
        Box(head, new Vector3(0f, 0.33f, 1.25f), new Vector3(0.3f, 0.22f, 0.16f), nose, 0f);
        Box(head, new Vector3(0f, -0.08f, 0.72f), new Vector3(0.48f, 0.14f, 0.7f), mane, 0f); // jaw
        Box(head, new Vector3(0f, 0.85f, -0.1f), new Vector3(0.22f, 0.38f, 0.95f), mane, 0f);
        foreach (var side in new[] { -1f, 1f })
        {
            PrototypeModelPaint.Part(head, PrimitiveType.Sphere, new Vector3(0.38f * side, 0.9f, 0.02f), new Vector3(0.42f, 0.5f, 0.14f), mane,
                Quaternion.Euler(0f, 0f, -18f * side));
            PrototypeModelPaint.Part(head, PrimitiveType.Sphere, new Vector3(0.26f * side, 0.5f, 0.62f), new Vector3(0.16f, 0.13f, 0.08f), eyes);
            // Fangs.
            PrototypeModelPaint.Part(head, PrimitiveType.Cube, new Vector3(0.16f * side, 0.0f, 1.1f), new Vector3(0.08f, 0.08f, 0.05f),
                PrototypeModelPaint.Get(new Color(0.9f, 0.86f, 0.72f)), Quaternion.Euler(0f, 0f, 45f));
        }

        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            var arm = arms[i] = Pivot(i == 0 ? "Arm_L" : "Arm_R", torso, new Vector3(0.95f * side, 1.55f, 0.1f));
            Box(arm, new Vector3(0f, -0.42f, 0f), new Vector3(0.38f, 0.9f, 0.38f), fur, 0f);
            Box(arm, new Vector3(0f, -1.15f, 0.15f), new Vector3(0.32f, 0.85f, 0.32f), fur, -20f);
            Box(arm, new Vector3(0f, -1.6f, 0.3f), new Vector3(0.36f, 0.3f, 0.36f), mane, 0f);
        }
        // A crude spear in the right hand, pointing ahead.
        var spear = Pivot("Spear", arms[1], new Vector3(0f, -1.6f, 0.3f));
        spear.localRotation = Quaternion.Euler(75f, 0f, 0f);
        PrototypeModelPaint.Part(spear, PrimitiveType.Cylinder, new Vector3(0f, 0.4f, 0f), new Vector3(0.1f, 1.6f, 0.1f), wood);
        PrototypeModelPaint.Part(spear, PrimitiveType.Cube, new Vector3(0f, 2.1f, 0f), new Vector3(0.2f, 0.45f, 0.06f), iron,
            Quaternion.Euler(0f, 0f, 0f));
        PrototypeModelPaint.Part(spear, PrimitiveType.Cube, new Vector3(0f, 1.85f, 0f), new Vector3(0.16f, 0.16f, 0.16f), leather);

        holder.AddComponent<PrototypeGnollMotion>().Setup(hips, torso, head, legs[0], legs[1], arms[0], arms[1]);
        return holder;
    }

    private static Transform Pivot(string name, Transform parent, Vector3 position)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = position;
        return pivot;
    }

    private static void Box(Transform parent, Vector3 position, Vector3 scale, Material material, float pitch) =>
        PrototypeModelPaint.Part(parent, PrimitiveType.Cube, position, scale, material, Quaternion.Euler(pitch, 0f, 0f));
}
