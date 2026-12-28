using UnityEngine;

/// <summary>Strikes the hero; the charge lingers on and around the trap and runs through water.</summary>
public sealed class PrototypeLightningTrap : PrototypeBlobTrap
{
    public override string Effect => "Lightning strikes you, and the ground crackles with electricity.";
    public override string Shout => "LIGHTNING!";
    public override Color ShoutColor => new(0.6f, 0.85f, 1f);
    public override Color RuneColor => new(0.1f, 0.4f, 1f);

    protected override void Release(PrototypeBlobs blobs, Vector3 position) =>
        blobs.SeedArea(PrototypeBlobs.Kind.Electricity, position, 5);

    protected override void HitDirectly(PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        hero.TakeDamage(4);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses)
    {
        HitDirectly(hero, statuses);
        TryRelease(trap);
    }
}
