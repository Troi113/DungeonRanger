using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeBerserkerMastery : PrototypeMastery
{
    public override PrototypeSubclass Kind => PrototypeSubclass.Berserker;
    public override string Description => "The more health you are missing, the harder you hit: up to double damage.";

    public override float ModifyMelee(PrototypeHero hero, ref int damage) =>
        2f - (float)hero.Stats.CurrentHealth / Mathf.Max(1, hero.Stats.MaxHealth);
}
