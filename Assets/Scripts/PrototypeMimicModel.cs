using UnityEngine;

/// <summary>
/// Presentation only: a mimic. The same KayKit chest as the real ones, now with fangs along the
/// lid and the rim, a fat red tongue inside, and two glowing yellow eyes with slit pupils on the
/// lid. Faces +Z. Returns the holder; PrototypeMimicMotion makes it hop and chomp.
/// Original work (generated in code) on the CC0 KayKit chest.
/// </summary>
public static class PrototypeMimicModel
{
    private const float Width = 1.8f;

    public static GameObject Create(Transform parent, float floorY)
    {
        var holder = new GameObject("Model_Mimic");
        holder.transform.SetParent(parent, false);
        var inner = new GameObject("Mimic_Body").transform;
        inner.SetParent(holder.transform, false);
        inner.localPosition = new Vector3(0f, floorY, 0f);

        var chest = PrototypeChestModel.Build(inner, null, new Color(0.92f, 0.85f, 0.8f));
        var motion = holder.AddComponent<PrototypeMimicMotion>();
        motion.Setup(chest);
        if (chest == null || chest.Lid == null)
        {
            // No model: a plain brown box keeps the mimic visible.
            PrototypeModelPaint.Part(inner, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(Width, 1.1f, 1.3f),
                PrototypeModelPaint.Get(new Color(0.42f, 0.24f, 0.1f)));
            return holder;
        }

        var lidRenderer = chest.Lid.GetComponent<Renderer>();
        var lidBounds = lidRenderer != null ? lidRenderer.bounds : new Bounds(inner.position + Vector3.up * 1.2f, new Vector3(Width, 0.5f, 1.3f));
        // Measured in the body's space (it is unrotated and unscaled while being built).
        var lidMin = inner.InverseTransformPoint(lidBounds.min);
        var lidMax = inner.InverseTransformPoint(lidBounds.max);
        var mouthY = lidMin.y;
        var front = lidMax.z;
        var halfWidth = (lidMax.x - lidMin.x) * 0.5f;

        var tooth = PrototypeModelPaint.Get(new Color(0.92f, 0.88f, 0.74f), 0.4f);
        var tongue = PrototypeModelPaint.Get(new Color(0.55f, 0.08f, 0.12f), 0.6f);
        var throat = PrototypeModelPaint.Get(new Color(0.12f, 0.02f, 0.03f), 0.1f);
        var eye = PrototypeModelPaint.Get(new Color(1f, 0.85f, 0.15f), new Color(1f, 0.7f, 0.05f) * 2f, 0.7f);
        var pupil = PrototypeModelPaint.Get(new Color(0.05f, 0.03f, 0.02f), 0.7f);

        const int teeth = 6;
        for (var i = 0; i < teeth; i++)
        {
            var x = Mathf.Lerp(-halfWidth * 0.8f, halfWidth * 0.8f, i / (teeth - 1f));
            // Upper fangs ride on the lid; lower ones sit on the rim, staggered between them.
            var upper = PrototypeModelPaint.Part(inner, PrimitiveType.Cube, new Vector3(x, mouthY, front - 0.08f),
                new Vector3(0.2f, 0.2f, 0.08f), tooth, Quaternion.Euler(0f, 0f, 45f));
            upper.SetParent(chest.Lid, true);
            if (i < teeth - 1)
                PrototypeModelPaint.Part(inner, PrimitiveType.Cube,
                    new Vector3(x + halfWidth * 0.8f / (teeth - 1f), mouthY, front - 0.2f), new Vector3(0.16f, 0.16f, 0.08f), tooth,
                    Quaternion.Euler(0f, 0f, 45f));
        }
        // Dark throat and tongue on top of the base, hidden while the lid is shut.
        PrototypeModelPaint.Part(inner, PrimitiveType.Cube, new Vector3(0f, mouthY - 0.02f, (lidMin.z + front) * 0.5f),
            new Vector3(halfWidth * 1.8f, 0.04f, (front - lidMin.z) * 0.85f), throat);
        PrototypeModelPaint.Part(inner, PrimitiveType.Sphere, new Vector3(0f, mouthY + 0.03f, (lidMin.z + front) * 0.5f + 0.1f),
            new Vector3(0.75f, 0.14f, 0.75f), tongue);

        // Eyes on the lid's front.
        var eyeY = Mathf.Lerp(lidMin.y, lidMax.y, 0.45f);
        foreach (var side in new[] { -1f, 1f })
        {
            var e = PrototypeModelPaint.Part(inner, PrimitiveType.Sphere, new Vector3(0.38f * side, eyeY, front), new Vector3(0.3f, 0.26f, 0.12f), eye,
                Quaternion.Euler(0f, 0f, 14f * side));
            e.SetParent(chest.Lid, true);
            var p = PrototypeModelPaint.Part(inner, PrimitiveType.Sphere, new Vector3(0.38f * side, eyeY, front + 0.05f), new Vector3(0.06f, 0.22f, 0.06f), pupil);
            p.SetParent(chest.Lid, true);
        }
        return holder;
    }
}
