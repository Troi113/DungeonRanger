using System;
using UnityEngine;

/// <summary>The Warrior: tougher and stronger, slams the ground, and heals by eating.</summary>
[Serializable]
public sealed class PrototypeWarrior : PrototypeHeroKind
{
    [SerializeField, Range(0f, 1f)] private float mealHeal = 0.2f;

    public override PrototypeHeroClass Class => PrototypeHeroClass.Warrior;
    public override string Name => "Warrior";
    public override string Motto => "Walks in the front door.";
    public override string[] Perks { get; } = { "J: Ground slam, hits everything around you", "Starts with a sword, more health and strength", "Eating heals; melee grows as you level" };
    public override Color Color => new(0.95f, 0.45f, 0.35f);
    public override Texture2D MenuIcon => PrototypeUITheme.Sword;
    public override string AttackIcon => "sword";
    public override string AttackName => "Ground Slam";
    public override PrototypeSubclass First => PrototypeSubclass.Gladiator;
    public override PrototypeSubclass Second => PrototypeSubclass.Berserker;
    public override int Health => 25;
    public override int Strength => 12;

    public override PrototypeSpecialAttack CreateSpecialAttack() => new PrototypeGroundSlamAttack();
    public override void GiveStartingKit(PrototypeHero hero) => hero.Wear(new PrototypeInventoryItem("sword", PrototypeEquipmentSlot.Weapon));

    public override int SpecialBonus(int level) => level / 3;
    public override int MeleeBonus(int level) => level / 3;
    public override void OnMeal(PrototypeHero hero) => hero.Stats.Heal(Mathf.CeilToInt(hero.Stats.MaxHealth * mealHeal));
    public override PrototypeHeadgear CreateHeadgear() => new PrototypeHelmet();
}
