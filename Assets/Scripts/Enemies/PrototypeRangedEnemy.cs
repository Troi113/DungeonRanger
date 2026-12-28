using UnityEngine;

/// <summary>A shooter (Ember Wisp, Hexer, Hollow Eye): stands its ground and fires bolts while it has a clear shot.</summary>
public sealed class PrototypeRangedEnemy : PrototypeEnemy
{
    [Tooltip("Shooters wait this many attack cooldowns between bolts.")]
    [SerializeField] private float rangedCooldownMultiplier = 1.5f;

    protected override bool TryRangedAttack(Vector3 planarOffset)
    {
        if (planarOffset.magnitude > Mob.RangedCells * PrototypeLevelGenerator.TileSize) return false;
        FaceAlong(planarOffset);
        if (!IsAttackReady) return true;
        BeginAttack(planarOffset, AttackCooldown * rangedCooldownMultiplier);
        PrototypeEnemyBolt.Fire(this, Player, planarOffset, RollAttackDamage(), Mob.BoltColor);
        return true;
    }
}
