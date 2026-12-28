using UnityEngine;

/// <summary>Golem: slow to swing, terrible when it lands. Gas means nothing to clay.</summary>
public sealed class PrototypeGolemEnemy : PrototypeEnemy
{
    [SerializeField] private float strikeCooldown = 1.8f;

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        SetAttackCooldown(strikeCooldown);
    }

    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? 0 : damage;
}
