using System;
using UnityEngine;

/// <summary>The Warrior's J: everything within reach takes the weapon's damage (never through walls).</summary>
[Serializable]
public sealed class PrototypeGroundSlamAttack : PrototypeSpecialAttack
{
    [SerializeField] private float radiusTiles = 1.5f;
    [SerializeField] private float cooldown = 3.5f;

    public override void Perform(PrototypeCombat combat)
    {
        PrototypeGameLog.Add("You slam the ground.");
        combat.BeginSpecial(cooldown);
        combat.GetComponent<PrototypeHeroAttackAnimation>()?.PlayAttack("axe", 0.4f, 0f);
        var damage = Damage(combat);
        var center = combat.transform.position;
        var radius = radiusTiles * PrototypeLevelGenerator.TileSize;
        PrototypeClassMissiles.SlamRing(center, radius);
        PrototypeCombatSounds.Land();
        PrototypeGameFeel.Shake(0.4f, 0.22f);
        var talents = combat.GetComponent<PrototypeTalents>();
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive) continue;
            var collider = enemy.GetComponent<Collider>();
            var offset = (collider != null ? collider.ClosestPoint(center) : enemy.transform.position) - center;
            offset.y = 0f;
            if (offset.magnitude > radius || !combat.HasClearPath(offset, offset.magnitude)) continue;
            enemy.TakeDamage(damage, true);
            talents?.OnBowHit(enemy);
            PrototypeGameFeel.Sparks(enemy.transform.position, new Color(1f, 0.75f, 0.4f), 12);
        }
    }

    /// <summary>The weapon in hand, or bare fists.</summary>
    private static int Damage(PrototypeCombat combat)
    {
        var weapon = combat.Inventory?.GetSlot(0);
        var damage = weapon != null && PrototypeMeleeWeapons.TryGet(weapon.ItemId, out var data)
            ? data.Damage + weapon.UpgradeLevel
            : combat.PunchDamage;
        return Mathf.Max(1, damage + (combat.Hero != null ? combat.Hero.SpecialBonus : 0));
    }
}
