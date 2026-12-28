using UnityEngine;

/// <summary>
/// A shooter (Dwarf Warlock): stands its ground and fires bolts while it has a clear shot.
/// Subclasses change what a shot is (Shoot).
/// </summary>
public class PrototypeRangedEnemy : PrototypeEnemy
{
    [Tooltip("Shooters wait this many attack cooldowns between shots.")]
    [SerializeField] private float rangedCooldownMultiplier = 1.5f;

    protected float RangeWorld => Mob.RangedCells * PrototypeLevelGenerator.TileSize;

    protected sealed override bool TryRangedAttack(Vector3 planarOffset)
    {
        if (planarOffset.magnitude > RangeWorld) return false;
        FaceAlong(planarOffset);
        if (!IsAttackReady) return true;
        BeginAttack(planarOffset, AttackCooldown * rangedCooldownMultiplier);
        Shoot(planarOffset);
        return true;
    }

    protected virtual void Shoot(Vector3 planarOffset) =>
        PrototypeEnemyBolt.Fire(this, Player, planarOffset, RollAttackDamage(), Mob.BoltColor);
}
