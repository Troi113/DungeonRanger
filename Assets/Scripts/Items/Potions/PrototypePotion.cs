using UnityEngine;

/// <summary>A kind of potion. Subclasses: one per potion.</summary>
public abstract class PrototypePotion : PrototypeMagicItem
{
    /// <summary>Better thrown than drunk (asks before drinking once known).</summary>
    public virtual bool IsHarmful => false;
    /// <summary>Applies the potion to the drinker and returns a log message.</summary>
    public abstract string Drink(PrototypePotions drinker);
    /// <summary>The flask broke at a point. Returns a log message, or null when the liquid just splashes harmlessly.</summary>
    public virtual string Shatter(Vector3 position) => null;
}
