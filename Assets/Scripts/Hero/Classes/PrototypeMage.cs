using System;
using UnityEngine;

/// <summary>The Mage: arcane bolts, a starting wand, faster recharge, and meals that refill wands.</summary>
[Serializable]
public sealed class PrototypeMage : PrototypeHeroKind
{
    [SerializeField] private float rechargeMultiplier = 1.5f;

    public override PrototypeHeroClass Class => PrototypeHeroClass.Mage;
    public override string Name => "Mage";
    public override string Motto => "Never runs out of answers.";
    public override string[] Perks { get; } = { "J: Arcane bolt, medium range", "Starts with a Wand of Firebolt (L)", "Wands recharge faster; eating refills them" };
    public override Color Color => new(0.55f, 0.6f, 1f);
    public override Texture2D MenuIcon => PrototypeUITheme.Star;
    public override string AttackIcon => PrototypeWands.Lightning;
    public override string AttackName => "Arcane Bolt";
    public override PrototypeSubclass First => PrototypeSubclass.Battlemage;
    public override PrototypeSubclass Second => PrototypeSubclass.Warlock;
    public override int Health => 18;

    public override PrototypeSpecialAttack CreateSpecialAttack() => new PrototypeArcaneBoltAttack();

    public override void GiveStartingKit(PrototypeHero hero)
    {
        hero.Wear(new PrototypeInventoryItem("knife", PrototypeEquipmentSlot.Weapon));
        var wand = new PrototypeInventoryItem(PrototypeWands.Firebolt, PrototypeInventory.WandSlot) { UpgradeLevel = 1 };
        wand.Charges = PrototypeWands.MaxCharges(wand);
        hero.Wear(wand);
    }

    public override float WandRechargeMultiplier => rechargeMultiplier;

    public override void OnMeal(PrototypeHero hero)
    {
        for (var i = 0; i < hero.Inventory.Capacity; i++)
        {
            var item = hero.Inventory.GetSlot(i);
            if (item != null && PrototypeWands.IsWand(item.ItemId)) item.Charges = PrototypeWands.MaxCharges(item);
        }
    }

    public override PrototypeHeadgear CreateHeadgear() => new PrototypeWizardHat();
}
