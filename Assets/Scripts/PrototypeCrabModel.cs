using UnityEngine;

/// <summary>
/// Presentation only: the sewer crab's model. Uses the third-party animated giant crab
/// (Resources/GiantCrab, see Docs/CREDITS.md), tinted orange-red and scaled to the game, driven
/// by PrototypeCrabAnimator. If that asset is missing it falls back to a crab built from
/// primitives (spiky shell, six legs, two pincers, red eye stalks; PrototypeCrabMotion).
/// Faces +Z.
/// </summary>
public static class PrototypeCrabModel
{
    private const string ModelPath = "GiantCrab/GiantCrab";
    private const string TexturePath = "GiantCrab/GIANT_CRAB";
    // The source texture is a pale grey base; this gives the crab its colour.
    private static readonly Color Tint = new(1f, 0.5f, 0.28f);
    // Widest side (legs out) in world units; the ranger is about 6.5 tall.
    private const float ModelWidth = 3.68f; // 20% under the first 4.6
    // Turn applied to the source model so its front faces +Z (not yet checked in Unity).
    private const float ModelYaw = 0f;

    private static Bounds? measured;

    private static readonly Color Shell = new(0.78f, 0.28f, 0.1f);
    private static readonly Color ShellDark = new(0.5f, 0.15f, 0.06f);
    private static readonly Color Belly = new(0.9f, 0.72f, 0.5f);
    private static readonly Color Tip = new(0.18f, 0.08f, 0.05f);

    public static GameObject Create(Transform parent, float floorY)
    {
        var prefab = Resources.Load<GameObject>(ModelPath);
        return prefab != null ? CreateAnimated(prefab, parent, floorY) : CreatePrimitive(parent, floorY);
    }

    private static GameObject CreateAnimated(GameObject prefab, Transform parent, float floorY)
    {
        var holder = new GameObject("Model_Crab");
        holder.transform.SetParent(parent, false);
        var turn = new GameObject("Crab_Turn").transform;
        turn.SetParent(holder.transform, false);
        var instance = PrototypeKayKit.Spawn(prefab, turn, PrototypeKayKit.TextureMaterial(TexturePath, Tint));
        instance.name = "GiantCrab";
        instance.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);

        var animation = instance.GetComponent<Animation>();
        if (animation == null) animation = instance.AddComponent<Animation>();
        foreach (var clip in Resources.LoadAll<AnimationClip>(ModelPath))
            if (!clip.name.StartsWith("__preview__") && animation.GetClip(clip.name) == null)
            {
                clip.legacy = true;
                animation.AddClip(clip, clip.name);
            }
        animation.playAutomatically = false;
        // Measure once, posed in the idle clip's first frame, then fit the width and stand it on the floor.
        if (animation.GetClip("idle") is { } idle) idle.SampleAnimation(instance, 0f);
        var bounds = measured ??= Measure(instance, turn);
        var widest = Mathf.Max(bounds.size.x, bounds.size.z);
        var scale = widest > 0.001f ? ModelWidth / widest : 1f;
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.localPosition = new Vector3(-bounds.center.x * scale, floorY - bounds.min.y * scale, -bounds.center.z * scale);
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (renderer is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
        }
        holder.AddComponent<PrototypeCrabAnimator>().Setup(turn, animation);
        return holder;
    }

    /// <summary>The posed mesh's bounds in `space` (unscaled instance), from a baked copy of the skinned mesh.</summary>
    private static Bounds Measure(GameObject instance, Transform space)
    {
        var result = new Bounds();
        var any = false;
        var baked = new Mesh();
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Bounds local;
            Matrix4x4 toSpace;
            if (renderer is SkinnedMeshRenderer skinned)
            {
                skinned.BakeMesh(baked, true);
                baked.RecalculateBounds();
                local = baked.bounds;
                // Baked with scale, so only the renderer's position and rotation remain.
                toSpace = space.worldToLocalMatrix * Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
            }
            else if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
            {
                local = filter.sharedMesh.bounds;
                toSpace = space.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            }
            else continue;
            for (var i = 0; i < 8; i++)
            {
                var corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                var point = toSpace.MultiplyPoint3x4(corner);
                if (!any) { result = new Bounds(point, Vector3.zero); any = true; }
                else result.Encapsulate(point);
            }
        }
        Object.Destroy(baked);
        return any ? result : new Bounds(Vector3.zero, Vector3.one);
    }

    private static GameObject CreatePrimitive(Transform parent, float floorY)
    {
        var holder = new GameObject("Model_Crab");
        holder.transform.SetParent(parent, false);
        var rig = Pivot("Rig", holder.transform, new Vector3(0f, floorY, 0f));
        rig.localScale = Vector3.one * 0.8f; // crabs are 20% smaller
        var shell = PrototypeModelPaint.Get(Shell, 0.45f);
        var dark = PrototypeModelPaint.Get(ShellDark, 0.4f);
        var belly = PrototypeModelPaint.Get(Belly, 0.2f);
        var tip = PrototypeModelPaint.Get(Tip, 0.5f);
        var eye = PrototypeModelPaint.Get(new Color(0.9f, 0.1f, 0.05f), new Color(1f, 0.1f, 0.02f) * 1.8f, 0.8f);

        var body = Pivot("Body", rig, new Vector3(0f, 0.85f, 0f));
        Part(body, PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), new Vector3(2.7f, 0.95f, 1.9f), shell);
        Part(body, PrimitiveType.Sphere, new Vector3(0f, -0.15f, 0.05f), new Vector3(2.3f, 0.6f, 1.6f), belly);
        // Ridges and spikes along the front rim of the shell.
        for (var i = 0; i < 7; i++)
        {
            var x = Mathf.Lerp(-1.05f, 1.05f, i / 6f);
            Part(body, PrimitiveType.Cube, new Vector3(x, 0.18f, 0.85f - Mathf.Abs(x) * 0.25f), new Vector3(0.16f, 0.16f, 0.16f), dark,
                Quaternion.Euler(45f, 0f, 45f));
        }
        Part(body, PrimitiveType.Sphere, new Vector3(-0.45f, 0.5f, -0.1f), new Vector3(0.5f, 0.12f, 0.4f), dark);
        Part(body, PrimitiveType.Sphere, new Vector3(0.5f, 0.48f, 0.15f), new Vector3(0.4f, 0.1f, 0.35f), dark);

        // Eyes on stalks.
        foreach (var side in new[] { -1f, 1f })
        {
            Part(body, PrimitiveType.Cylinder, new Vector3(0.28f * side, 0.6f, 0.7f), new Vector3(0.08f, 0.2f, 0.08f), shell);
            Part(body, PrimitiveType.Sphere, new Vector3(0.28f * side, 0.82f, 0.72f), Vector3.one * 0.18f, eye);
        }

        // Three legs a side: a pivot at the shell's edge, an upper segment out and up, a lower one down to the floor.
        var legs = new Transform[6];
        for (var i = 0; i < 6; i++)
        {
            var side = i < 3 ? -1f : 1f;
            var z = 0.45f - (i % 3) * 0.5f;
            var leg = legs[i] = Pivot($"Leg_{i}", body, new Vector3(1.05f * side, -0.05f, z));
            leg.localRotation = Quaternion.Euler(0f, side * (20f - (i % 3) * 20f), 0f);
            Part(leg, PrimitiveType.Cube, new Vector3(0.5f * side, 0.22f, 0f), new Vector3(1f, 0.17f, 0.17f), shell, Quaternion.Euler(0f, 0f, side * 25f));
            Part(leg, PrimitiveType.Cube, new Vector3(1.15f * side, -0.3f, 0f), new Vector3(0.95f, 0.14f, 0.14f), shell, Quaternion.Euler(0f, 0f, side * -62f));
            Part(leg, PrimitiveType.Cube, new Vector3(1.38f * side, -0.72f, 0f), new Vector3(0.12f, 0.2f, 0.12f), tip);
        }

        // Two heavy pincers held up in front, each with a hinged finger.
        var claws = new Transform[2];
        var fingers = new Transform[2];
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            var arm = claws[i] = Pivot(i == 0 ? "Claw_L" : "Claw_R", body, new Vector3(0.75f * side, 0.05f, 0.75f));
            Part(arm, PrimitiveType.Cube, new Vector3(0.25f * side, 0.15f, 0.35f), new Vector3(0.22f, 0.22f, 0.8f), shell, Quaternion.Euler(-20f, side * 30f, 0f));
            Part(arm, PrimitiveType.Sphere, new Vector3(0.55f * side, 0.35f, 0.95f), new Vector3(0.6f, 0.5f, 0.85f), shell);
            Part(arm, PrimitiveType.Cube, new Vector3(0.55f * side, 0.3f, 1.45f), new Vector3(0.22f, 0.18f, 0.55f), shell);
            Part(arm, PrimitiveType.Cube, new Vector3(0.55f * side, 0.3f, 1.72f), new Vector3(0.12f, 0.12f, 0.12f), tip);
            var finger = fingers[i] = Pivot("Finger", arm, new Vector3(0.55f * side, 0.55f, 1.2f));
            Part(finger, PrimitiveType.Cube, new Vector3(0f, 0f, 0.3f), new Vector3(0.18f, 0.14f, 0.6f), shell);
            Part(finger, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.6f), new Vector3(0.1f, 0.1f, 0.1f), tip);
        }

        holder.AddComponent<PrototypeCrabMotion>().Setup(body, legs, claws, fingers);
        return holder;
    }

    private static Transform Pivot(string name, Transform parent, Vector3 position)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = position;
        return pivot;
    }

    private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null) =>
        PrototypeModelPaint.Part(parent, type, position, scale, material, rotation);
}
