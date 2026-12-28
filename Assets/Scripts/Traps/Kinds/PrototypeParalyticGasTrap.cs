using UnityEngine;

/// <summary>Paralytic gas, 80 + 5 x floor (Pixel Dungeon's amount).</summary>
public sealed class PrototypeParalyticGasTrap : PrototypeBlobTrap
{
    public override string Effect => "Paralytic gas spreads out.";
    public override string Shout => "PARALYSIS!";
    public override Color ShoutColor => new(0.95f, 0.9f, 0.4f);
    public override Color RuneColor => new(1f, 0.9f, 0.05f);

    protected override void Release(PrototypeBlobs blobs, Vector3 position) =>
        blobs.Seed(PrototypeBlobs.Kind.ParalyticGas, position, 80 + 5 * CurrentFloor);

    protected override void HitDirectly(PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        statuses?.Apply(PrototypeStatusEffectType.Paralyzed, PrototypeStatusEffects.ParalysisDuration);
}
