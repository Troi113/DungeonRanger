using UnityEngine;

/// <summary>Burning Fist of Yog-Dzewa: throws fire from afar and sets alight the ground it passes over.</summary>
public sealed class PrototypeBurningFistEnemy : PrototypeRangedEnemy
{
    [SerializeField] private float emberInterval = 1.2f;
    [SerializeField] private int emberStrength = 3;

    private float nextEmber;

    protected override bool AlwaysHunts => true;
    protected override bool CanBeSlowed => false;
    public override void Paralyze(float seconds) { }
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) =>
        kind is PrototypeBlobs.Kind.Fire or PrototypeBlobs.Kind.ToxicGas ? 0 : damage;

    protected override void Update()
    {
        base.Update();
        if (PrototypeGameUI.IsGamePaused || !IsAwake || !IsAlive || Time.time < nextEmber) return;
        nextEmber = Time.time + emberInterval;
        if (!PrototypeSewerWater.IsWater(transform.position)) PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.Fire, transform.position, emberStrength);
    }
}
