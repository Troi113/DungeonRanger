using UnityEngine;

/// <summary>Skeleton: its bones burst apart when it falls, hurting a hero who stands close.</summary>
public sealed class PrototypeSkeletonEnemy : PrototypeEnemy
{
    [SerializeField] private float burstCells = 1.4f;
    [SerializeField, Range(0f, 1f)] private float burstDamageShare = 0.6f;

    protected override void OnDamageTaken(int damage)
    {
        if (IsAlive) return;
        PrototypeGameFeel.Sparks(transform.position + Vector3.up, Mob.Color, 26);
        if (HeroIsWithin(burstCells) && CanSeePlayer() && !Player.IsTumbling)
            ResolveHit(Mathf.Max(1, Mathf.RoundToInt(RollAttackDamage() * burstDamageShare)));
    }
}
