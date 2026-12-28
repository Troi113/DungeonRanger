using System;
using UnityEngine;

/// <summary>A J attack that shoots one projectile straight ahead: arrow, arcane bolt or knife.</summary>
[Serializable]
public abstract class PrototypeShotAttack : PrototypeSpecialAttack
{
    [SerializeField] private float projectileSpeed = 24f;
    [SerializeField] private int baseDamage = 1;
    [Tooltip("Chance a shot misses an enemy within one block of the hero.")]
    [SerializeField, Range(0f, 1f)] private float pointBlankMissChance = 0.4f;

    /// <summary>For messages: "arrow", "knife", "arcane bolt".</summary>
    protected abstract string Noun { get; }
    protected abstract string Message { get; }
    protected abstract float Cooldown { get; }
    /// <summary>World units.</summary>
    protected abstract float Range { get; }
    protected virtual int BonusDamage(PrototypeInventory inventory) => 0;
    /// <summary>The hero's animation and the sound.</summary>
    protected abstract void PlayEffects(PrototypeCombat combat);
    /// <summary>Presentation only: the projectile's look (+Z is the flight direction).</summary>
    protected abstract void BuildLook(Transform shot);

    public sealed override void Perform(PrototypeCombat combat)
    {
        PrototypeGameLog.Add(Message);
        combat.BeginSpecial(Cooldown);
        PlayEffects(combat);
        var direction = combat.Facing;
        if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;

        var from = combat.transform.position;
        var shot = new GameObject("Arrow_Projectile");
        shot.transform.SetPositionAndRotation(from + Vector3.up * 0.15f + direction * 0.65f, Quaternion.LookRotation(direction));
        BuildLook(shot.transform);

        var projectile = shot.AddComponent<PrototypeProjectile>();
        var inventory = combat.Inventory;
        var hero = combat.Hero;
        // Levels add damage for every class. A Ring of Accuracy changes the bow's point-blank misses.
        var damage = baseDamage + BonusDamage(inventory) + (hero != null ? hero.SpecialBonus : 0);
        var missChance = hero != null && hero.NeverMissesUpClose ? 0f : pointBlankMissChance * PrototypeRings.MissChanceMultiplier(inventory);
        projectile.Initialize(direction, projectileSpeed, damage, Range, from, missChance);
        projectile.Shooter = inventory;
        projectile.Hero = hero;
        projectile.Noun = Noun;
    }
}

/// <summary>The Hunter's Spirit Bow; its own level adds damage.</summary>
[Serializable]
public sealed class PrototypeArrowAttack : PrototypeShotAttack
{
    [SerializeField] private float range = 40f;
    [SerializeField] private float cooldown = 0.44f; // 80% faster than 0.8 (0.8 / 1.8); was 0.35 originally

    protected override string Noun => "arrow";
    protected override string Message => "You shoot an arrow.";
    protected override float Cooldown => cooldown;
    protected override float Range => range;
    protected override int BonusDamage(PrototypeInventory inventory) => PrototypeSpiritBow.Level(inventory);
    protected override void BuildLook(Transform shot) => PrototypeEnergyArrow.Build(shot);

    protected override void PlayEffects(PrototypeCombat combat)
    {
        combat.GetComponent<PrototypeHeroBowAnimation>()?.Play();
        PrototypeCombatSounds.BowShot();
    }
}

/// <summary>The Mage's arcane bolt.</summary>
[Serializable]
public sealed class PrototypeArcaneBoltAttack : PrototypeShotAttack
{
    [SerializeField] private float rangeTiles = 6f;
    [SerializeField] private float cooldown = 0.55f;

    protected override string Noun => "arcane bolt";
    protected override string Message => "You cast an arcane bolt.";
    protected override float Cooldown => cooldown;
    protected override float Range => rangeTiles * PrototypeLevelGenerator.TileSize;
    protected override void BuildLook(Transform shot) => PrototypeClassMissiles.BuildArcaneBolt(shot);

    protected override void PlayEffects(PrototypeCombat combat)
    {
        combat.GetComponent<PrototypeHeroAttackAnimation>()?.PlayAttack("knife", 0.3f, 0f);
        PrototypeCombatSounds.BowShot();
    }
}

/// <summary>The Rogue's throwing knife.</summary>
[Serializable]
public sealed class PrototypeKnifeAttack : PrototypeShotAttack
{
    [SerializeField] private float rangeTiles = 4f;
    [SerializeField] private float cooldown = 0.38f;

    protected override string Noun => "knife";
    protected override string Message => "You throw a knife.";
    protected override float Cooldown => cooldown;
    protected override float Range => rangeTiles * PrototypeLevelGenerator.TileSize;
    protected override void BuildLook(Transform shot) => PrototypeClassMissiles.BuildKnife(shot);

    protected override void PlayEffects(PrototypeCombat combat)
    {
        combat.GetComponent<PrototypeHeroAttackAnimation>()?.PlayAttack("knife", 0.3f, 0f);
        PrototypeCombatSounds.Swing();
    }
}
