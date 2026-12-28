using UnityEngine;

/// <summary>Rotting Fist of Yog-Dzewa: caustic to the touch, and water closes its wounds.</summary>
public sealed class PrototypeRottingFistEnemy : PrototypeEnemy
{
    [SerializeField] private int waterHealing = 2;
    [SerializeField] private float healInterval = 1f;

    private float nextHeal;

    protected override bool AlwaysHunts => true;
    protected override bool CanBeSlowed => false;
    public override void Paralyze(float seconds) { }
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? 0 : damage;

    protected override void Update()
    {
        base.Update();
        if (PrototypeGameUI.IsGamePaused || Time.time < nextHeal) return;
        nextHeal = Time.time + healInterval;
        if (PrototypeSewerWater.IsWater(transform.position)) Heal(waterHealing);
    }
}
