using System;

/// <summary>A class's J attack. Shots inherit from PrototypeShotAttack; the Warrior's slam stands alone.</summary>
[Serializable]
public abstract class PrototypeSpecialAttack
{
    /// <summary>Attacks now; the caller has checked the cooldown.</summary>
    public abstract void Perform(PrototypeCombat combat);
}
