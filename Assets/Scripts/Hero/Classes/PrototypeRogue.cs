using System;
using UnityEngine;

/// <summary>The Rogue: throwing knives, sneak attacks, keen eyes and a small appetite.</summary>
[Serializable]
public sealed class PrototypeRogue : PrototypeHeroKind
{
    [SerializeField, Range(0f, 1f)] private float hungerMultiplier = 0.8f;

    public override PrototypeHeroClass Class => PrototypeHeroClass.Rogue;
    public override string Name => "Rogue";
    public override string Motto => "You never saw them.";
    public override string[] Perks { get; } = { "J: Throwing knives, short range, fast", "Ring of Shadows; double damage to unaware enemies", "Finds secrets easily and gets hungry slowly" };
    public override Color Color => new(0.75f, 0.55f, 0.9f);
    public override Texture2D MenuIcon => PrototypeUITheme.Icon(3, 10);
    public override string AttackIcon => "knife";
    public override string AttackName => "Throwing Knife";
    public override PrototypeSubclass First => PrototypeSubclass.Assassin;
    public override PrototypeSubclass Second => PrototypeSubclass.Freerunner;

    public override PrototypeSpecialAttack CreateSpecialAttack() => new PrototypeKnifeAttack();

    public override void GiveStartingKit(PrototypeHero hero)
    {
        hero.Wear(new PrototypeInventoryItem("knife", PrototypeEquipmentSlot.Weapon));
        hero.Wear(new PrototypeInventoryItem(PrototypeRings.Shadows, PrototypeInventory.RingSlot) { UpgradeLevel = 1 });
    }

    public override void LearnStartingItems() => PrototypeRings.SetKnown(PrototypeRings.Shadows);
    public override int MeleeBonus(int level) => level / 4;
    public override int SneakMultiplier => 2;
    public override float HungerMultiplier => hungerMultiplier;
    public override bool HasKeenEyes => true;
    public override PrototypeHeadgear CreateHeadgear() => new PrototypeHood();
}
