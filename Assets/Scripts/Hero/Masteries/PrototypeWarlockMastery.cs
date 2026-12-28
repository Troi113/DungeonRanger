using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeWarlockMastery : PrototypeMastery
{
    [SerializeField, Range(0f, 1f)] private float killHeal = 0.06f;
    [SerializeField] private float killMeal = 15f;

    public override PrototypeSubclass Kind => PrototypeSubclass.Warlock;
    public override string Description => "Every kill heals you and eases your hunger.";

    public override void OnKill(PrototypeHero hero)
    {
        hero.Stats.Heal(Mathf.Max(1, Mathf.RoundToInt(hero.Stats.MaxHealth * killHeal)));
        hero.GetComponent<PrototypeHunger>()?.Eat(killMeal);
    }
}
