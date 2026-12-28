using System;
using UnityEngine;

// Saved as numbers: keep the order (0 is what saves from before classes load as).
public enum PrototypeHeroClass { Hunter, Warrior, Mage, Rogue }
public enum PrototypeSubclass { None, Sniper, Warden, Gladiator, Berserker, Battlemage, Warlock, Assassin, Freerunner }

/// <summary>Turns the saved numbers into the class and mastery objects (inspired by Pixel Dungeon's classes).</summary>
public static class PrototypeHeroClasses
{
    // One of each to read names and texts from; heroes get their own through Create.
    private static readonly PrototypeHeroKind[] Kinds =
    {
        Create(PrototypeHeroClass.Hunter), Create(PrototypeHeroClass.Warrior), Create(PrototypeHeroClass.Mage), Create(PrototypeHeroClass.Rogue)
    };

    public static int Count => Kinds.Length;
    public static PrototypeHeroKind Of(PrototypeHeroClass heroClass) => Kinds[Mathf.Clamp((int)heroClass, 0, Kinds.Length - 1)];
    public static PrototypeHeroKind Of(int heroClass) => Of((PrototypeHeroClass)heroClass);
    public static string Describe(PrototypeSubclass subclass) => Create(subclass).Description;

    public static PrototypeHeroKind Create(PrototypeHeroClass heroClass) => heroClass switch
    {
        PrototypeHeroClass.Warrior => new PrototypeWarrior(),
        PrototypeHeroClass.Mage => new PrototypeMage(),
        PrototypeHeroClass.Rogue => new PrototypeRogue(),
        _ => new PrototypeHunter()
    };

    public static PrototypeMastery Create(PrototypeSubclass subclass) => subclass switch
    {
        PrototypeSubclass.None => new PrototypeNoMastery(),
        PrototypeSubclass.Sniper => new PrototypeSniperMastery(),
        PrototypeSubclass.Warden => new PrototypeWardenMastery(),
        PrototypeSubclass.Gladiator => new PrototypeGladiatorMastery(),
        PrototypeSubclass.Berserker => new PrototypeBerserkerMastery(),
        PrototypeSubclass.Battlemage => new PrototypeBattlemageMastery(),
        PrototypeSubclass.Warlock => new PrototypeWarlockMastery(),
        PrototypeSubclass.Assassin => new PrototypeAssassinMastery(),
        PrototypeSubclass.Freerunner => new PrototypeFreerunnerMastery(),
        _ => throw new ArgumentOutOfRangeException(nameof(subclass))
    };
}
