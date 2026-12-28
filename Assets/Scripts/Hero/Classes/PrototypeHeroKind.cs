using System;
using UnityEngine;

/// <summary>
/// Base of the four hero classes: the texts and starting numbers each must give, and the rules a
/// class may change. PrototypeHero asks its kind instead of checking which class it is.
/// (The saved number is the PrototypeHeroClass enum; this is the behaviour behind it.)
/// </summary>
[Serializable]
public abstract class PrototypeHeroKind
{
    public abstract PrototypeHeroClass Class { get; }
    public abstract string Name { get; }
    public abstract string Motto { get; }
    public abstract string[] Perks { get; }
    public abstract Color Color { get; }
    public abstract Texture2D MenuIcon { get; }
    /// <summary>Item id whose icon stands for the J attack ("" = the bow).</summary>
    public abstract string AttackIcon { get; }
    public abstract string AttackName { get; }
    /// <summary>The two masteries this class chooses from.</summary>
    public abstract PrototypeSubclass First { get; }
    public abstract PrototypeSubclass Second { get; }

    public virtual int Health => 20;
    public virtual int Strength => 10;

    public abstract PrototypeSpecialAttack CreateSpecialAttack();
    public abstract void GiveStartingKit(PrototypeHero hero);

    // ---------------- Rules a class may change ----------------

    /// <summary>Extra damage of the J attack from levels.</summary>
    public virtual int SpecialBonus(int level) => 1 + level / 2;
    public virtual int MeleeBonus(int level) => 0;
    /// <summary>Damage multiplier against enemies that have not noticed the hero.</summary>
    public virtual int SneakMultiplier => 1;
    public virtual bool NeverMissesUpClose => true;
    public virtual float WandRechargeMultiplier => 1f;
    public virtual float HungerMultiplier => 1f;
    /// <summary>Notices hidden things twice as often, one cell farther.</summary>
    public virtual bool HasKeenEyes => false;
    /// <summary>How far (cells) the hero feels enemies through walls; 0 for none.</summary>
    public virtual int SenseCells => 0;
    public virtual void OnMeal(PrototypeHero hero) { }
    /// <summary>Called once the run's item names are shuffled.</summary>
    public virtual void LearnStartingItems() { }
    /// <summary>What this class wears on its head, or null for the plain model.</summary>
    public virtual PrototypeHeadgear CreateHeadgear() => null;
}
