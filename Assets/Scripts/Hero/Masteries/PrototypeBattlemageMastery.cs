using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeBattlemageMastery : PrototypeMastery
{
    [SerializeField] private float rechargeSeconds = 4f;

    public override PrototypeSubclass Kind => PrototypeSubclass.Battlemage;
    public override string Description => "Melee hits add your wand's charges as damage and speed up its recharge.";

    public override float ModifyMelee(PrototypeHero hero, ref int damage)
    {
        var wand = hero.EquippedWand;
        if (wand == null) return 1f;
        damage += wand.Charges;
        if (wand.Charges < PrototypeWands.MaxCharges(wand)) wand.RechargeProgress += rechargeSeconds;
        return 1f;
    }
}
