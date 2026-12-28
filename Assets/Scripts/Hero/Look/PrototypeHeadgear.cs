using UnityEngine;

/// <summary>Presentation only: something a hero class wears, built from primitives around the top of the head.</summary>
public abstract class PrototypeHeadgear
{
    public abstract void Build(Transform gear);

    protected static void Part(Transform gear, PrimitiveType type, Vector3 position, Vector3 scale, Material material, float pitch = 0f) =>
        PrototypeModelPaint.Part(gear, type, position, scale, material, Quaternion.Euler(pitch, 0f, 0f));
}

/// <summary>The Warrior's plumed steel helmet.</summary>
public sealed class PrototypeHelmet : PrototypeHeadgear
{
    public override void Build(Transform gear)
    {
        var steel = PrototypeModelPaint.Get(new Color(0.62f, 0.65f, 0.72f), 0.6f);
        var plume = PrototypeModelPaint.Get(new Color(0.8f, 0.14f, 0.12f));
        Part(gear, PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 1.2f, 1.5f), steel);
        Part(gear, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(1.62f, 0.09f, 1.62f), steel);
        for (var i = 0; i < 4; i++) Part(gear, PrimitiveType.Cube, new Vector3(0f, 0.86f - i * i * 0.06f, 0.36f - i * 0.3f), new Vector3(0.18f, 0.5f, 0.32f), plume);
    }
}

/// <summary>The Mage's pointed hat.</summary>
public sealed class PrototypeWizardHat : PrototypeHeadgear
{
    public override void Build(Transform gear)
    {
        var felt = PrototypeModelPaint.Get(new Color(0.2f, 0.24f, 0.62f));
        var band = PrototypeModelPaint.Get(new Color(1f, 0.8f, 0.3f), 0.5f);
        Part(gear, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(2.4f, 0.05f, 2.4f), felt);
        Part(gear, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(1.38f, 0.08f, 1.38f), band);
        for (var i = 0; i < 5; i++)
            Part(gear, PrimitiveType.Cylinder, new Vector3(0f, 0.38f + i * 0.28f, -0.03f * i * i), new Vector3(1.3f - i * 0.26f, 0.17f, 1.3f - i * 0.26f), felt);
    }
}

/// <summary>The Rogue's hood.</summary>
public sealed class PrototypeHood : PrototypeHeadgear
{
    public override void Build(Transform gear)
    {
        var cloth = PrototypeModelPaint.Get(new Color(0.22f, 0.13f, 0.3f));
        Part(gear, PrimitiveType.Sphere, new Vector3(0f, -0.33f, -0.34f), new Vector3(1.62f, 1.4f, 1.5f), cloth);
        Part(gear, PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.92f), new Vector3(0.5f, 0.4f, 0.6f), cloth, -35f);
    }
}
