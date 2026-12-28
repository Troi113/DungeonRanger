using UnityEngine;

// The prison's creatures. All face +Z. Original work (generated in code).

public sealed class PrototypeBoneGuardModel : PrototypeCreatureModel
{
    public override string Id => "bone_guard";

    protected override void Build(Transform rig)
    {
        var bone = Paint(Bone);
        var dark = Paint(Black);
        var iron = Paint(Iron, 0.45f);
        Limbs(rig, bone, bone, 0.24f, 1.9f, 0.4f, 0.85f, 3.45f, 1.6f);
        Box(rig, new Vector3(0f, 2f, 0f), new Vector3(0.95f, 0.35f, 0.5f), bone);
        Box(rig, new Vector3(0f, 2.75f, -0.05f), new Vector3(0.22f, 1.5f, 0.22f), bone);
        for (var i = 0; i < 4; i++) Box(rig, new Vector3(0f, 2.6f + i * 0.3f, 0.08f), new Vector3(1.25f - i * 0.06f, 0.14f, 0.62f), bone);
        Head(rig, 4.25f, 0.95f, bone, Glow(new Color(0.45f, 0.8f, 1f)), 0.24f);
        Box(rig, new Vector3(0f, 3.86f, 0.32f), new Vector3(0.6f, 0.16f, 0.35f), dark);
        // A dented guard's helmet, a round shield and a short blade.
        Box(rig, new Vector3(0f, 4.75f, -0.02f), new Vector3(1.12f, 0.35f, 1.12f), iron);
        Part(rig, PrimitiveType.Cylinder, new Vector3(-1.1f, 2.6f, 0.55f), new Vector3(1.3f, 0.08f, 1.3f), iron, 90f);
        Box(rig, new Vector3(1.05f, 2.45f, 1.2f), new Vector3(0.12f, 0.24f, 1.7f), iron);
    }
}

public sealed class PrototypeCutpurseModel : PrototypeCreatureModel
{
    public override string Id => "cutpurse";

    protected override void Build(Transform rig)
    {
        var cloth = Paint(new Color(0.2f, 0.22f, 0.32f));
        var hood = Paint(new Color(0.13f, 0.14f, 0.21f));
        var skin = Paint(new Color(0.66f, 0.5f, 0.4f));
        Limbs(rig, hood, cloth, 0.36f, 1.8f, 0.34f, 0.75f, 3.3f, 1.5f);
        Box(rig, new Vector3(0f, 2.6f, 0f), new Vector3(1.2f, 1.6f, 0.75f), cloth, 10f);
        Box(rig, new Vector3(0f, 2.05f, 0f), new Vector3(1.28f, 0.24f, 0.85f), Paint(new Color(0.42f, 0.27f, 0.14f)));
        Head(rig, 3.95f, 0.85f, skin, Glow(new Color(1f, 0.85f, 0.35f)), 0.22f);
        Box(rig, new Vector3(0f, 4.15f, -0.14f), new Vector3(1.08f, 1.05f, 0.95f), hood);
        Box(rig, new Vector3(0f, 3.7f, 0.42f), new Vector3(0.8f, 0.4f, 0.14f), hood);
        // A swag bag on the back with coins showing.
        Part(rig, PrimitiveType.Sphere, new Vector3(0.1f, 2.9f, -0.75f), new Vector3(1.25f, 1.35f, 1f), Paint(new Color(0.5f, 0.38f, 0.22f)));
        Part(rig, PrimitiveType.Sphere, new Vector3(0.1f, 3.55f, -0.75f), new Vector3(0.5f, 0.3f, 0.5f), Paint(new Color(1f, 0.78f, 0.2f), 0.6f));
        Box(rig, new Vector3(0.9f, 1.95f, 0.75f), new Vector3(0.1f, 0.18f, 0.9f), Paint(Iron, 0.5f));
    }
}

public class PrototypeCellKeeperModel : PrototypeCreatureModel
{
    public override string Id => "cell_keeper";
    protected virtual float Size => 1f;

    protected override void Build(Transform rig)
    {
        rig.localScale = Vector3.one * Size;
        var coat = Paint(new Color(0.24f, 0.28f, 0.38f));
        var skin = Paint(new Color(0.6f, 0.46f, 0.4f));
        var iron = Paint(Iron, 0.45f);
        Limbs(rig, Paint(DarkIron), coat, 0.5f, 1.7f, 0.5f, 1.2f, 3.5f, 1.6f);
        Part(rig, PrimitiveType.Sphere, new Vector3(0f, 2.6f, 0.08f), new Vector3(2.2f, 2.3f, 1.8f), coat);
        Box(rig, new Vector3(0f, 1.95f, 0.05f), new Vector3(2.1f, 0.3f, 1.75f), Paint(new Color(0.35f, 0.22f, 0.12f)));
        Head(rig, 4.15f, 1f, skin, Paint(Black), 0.18f);
        Box(rig, new Vector3(0f, 4.72f, 0.05f), new Vector3(1.15f, 0.3f, 1.2f), coat);
        Box(rig, new Vector3(0f, 3.85f, 0.5f), new Vector3(0.75f, 0.22f, 0.2f), Paint(new Color(0.25f, 0.16f, 0.1f)));
        KeyRing(rig, new Vector3(-0.85f, 1.75f, 0.75f), 0.55f);
        // Iron-shod club.
        Part(rig, PrimitiveType.Cylinder, new Vector3(1.35f, 2.3f, 1f), new Vector3(0.2f, 1f, 0.2f), Paint(new Color(0.35f, 0.24f, 0.13f)), 65f);
        Part(rig, PrimitiveType.Sphere, new Vector3(1.35f, 2.75f, 1.95f), new Vector3(0.62f, 0.62f, 0.75f), iron);
    }
}
