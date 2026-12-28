using System;
using UnityEngine;

/// <summary>The Hunter: a long-range bow that grows with use, and senses enemies nearby.</summary>
[Serializable]
public sealed class PrototypeHunter : PrototypeHeroKind
{
    [SerializeField] private int senseCells = 5;

    public override PrototypeHeroClass Class => PrototypeHeroClass.Hunter;
    public override string Name => "Hunter";
    public override string Motto => "Strikes first, from far away.";
    public override string[] Perks { get; } = { "J: Spirit Bow, long range, grows with use", "Senses nearby enemies on the map", "Arrows gain damage as you level" };
    public override Color Color => new(0.45f, 0.85f, 0.45f);
    public override Texture2D MenuIcon => PrototypeUITheme.Bow;
    public override string AttackIcon => "";
    public override string AttackName => "Spirit Bow";
    public override PrototypeSubclass First => PrototypeSubclass.Sniper;
    public override PrototypeSubclass Second => PrototypeSubclass.Warden;

    public override PrototypeSpecialAttack CreateSpecialAttack() => new PrototypeArrowAttack();
    public override void GiveStartingKit(PrototypeHero hero) => hero.Inventory.TryAdd(new PrototypeInventoryItem(PrototypeSpiritBow.ItemId));

    public override int SpecialBonus(int level) => level / 3;
    public override bool NeverMissesUpClose => false;
    public override int SenseCells => senseCells;
}
