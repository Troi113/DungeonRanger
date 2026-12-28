using System;
using UnityEngine;

/// <summary>
/// Base of the masteries (one is chosen after the prison's boss): the rules a mastery may change.
/// Each hero has their own object, so a mastery can keep state (the Gladiator's combo).
/// </summary>
[Serializable]
public abstract class PrototypeMastery
{
    public abstract PrototypeSubclass Kind { get; }
    public abstract string Description { get; }

    public virtual bool IgnoresArmor => false;
    public virtual bool NeverMissesUpClose => false;
    public virtual float SpeedMultiplier => 1f;
    public virtual bool RollDodge() => false;
    /// <summary>Extra Barkskin armor.</summary>
    public virtual int BarkskinBonus(int level) => 0;
    /// <summary>Changes the class's own sneak attack multiplier.</summary>
    public virtual int SneakMultiplier(int fromClass) => fromClass;
    /// <summary>May add to a melee hit's damage; returns what it is multiplied by.</summary>
    public virtual float ModifyMelee(PrototypeHero hero, ref int damage) => 1f;
    public virtual void OnKill(PrototypeHero hero) { }
}

/// <summary>Before the choice: changes nothing.</summary>
[Serializable]
public sealed class PrototypeNoMastery : PrototypeMastery
{
    public override PrototypeSubclass Kind => PrototypeSubclass.None;
    public override string Description => "";
}
