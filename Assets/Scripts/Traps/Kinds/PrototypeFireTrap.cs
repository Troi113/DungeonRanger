using UnityEngine;

/// <summary>Fire on the trap's cell and its neighbours.</summary>
public sealed class PrototypeFireTrap : PrototypeBlobTrap
{
    public override string Effect => "Flames burst up around you.";
    public override string Shout => "FIRE!";
    public override Color ShoutColor => new(1f, 0.55f, 0.2f);
    public override Color RuneColor => new(1f, 0.45f, 0.05f);

    protected override void Release(PrototypeBlobs blobs, Vector3 position) =>
        blobs.SeedFireArea(position, 4);

    protected override void HitDirectly(PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        hero.TakeDamage(3);
}
