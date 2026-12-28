using UnityEngine;

/// <summary>Fetid Rat: every hit lets a puff of paralytic gas out of it. It is used to the smell.</summary>
public sealed class PrototypeFetidRatEnemy : PrototypeEnemy
{
    [SerializeField] private int gasPerHit = 20;

    public override void Paralyze(float seconds) { }
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? 0 : damage;
    protected override void OnDamageTaken(int damage) => PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.ParalyticGas, transform.position, gasPerHit);
}
