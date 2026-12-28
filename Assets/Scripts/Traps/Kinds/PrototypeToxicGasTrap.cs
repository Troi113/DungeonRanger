using UnityEngine;

/// <summary>Toxic gas, 300 + 20 x floor (Pixel Dungeon's amount).</summary>
public sealed class PrototypeToxicGasTrap : PrototypeBlobTrap
{
    public override string Effect => "Toxic gas spreads out.";
    public override string Shout => "TOXIC GAS!";
    public override Color ShoutColor => new(0.55f, 0.9f, 0.3f);
    public override Color RuneColor => new(0.1f, 1f, 0.1f);

    /// <summary>Also the size of a Wand of Poison's cloud.</summary>
    public static int CloudSize(int floor) => 300 + 20 * floor;

    protected override void Release(PrototypeBlobs blobs, Vector3 position) =>
        blobs.Seed(PrototypeBlobs.Kind.ToxicGas, position, CloudSize(CurrentFloor));

    protected override void HitDirectly(PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        statuses?.Apply(PrototypeStatusEffectType.Toxic, 6f);
}
