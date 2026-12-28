/// <summary>Restores all health gradually, and cures poison, toxic gas and bleeding at once.</summary>
public sealed class PrototypeHealingPotion : PrototypePotion
{
    public override string Id => PrototypePotions.Healing;
    public override string Name => "Potion of Healing";
    public override string Description => "Gradually restores you to full health and cures poison and bleeding.";

    public override string Drink(PrototypePotions drinker)
    {
        var stats = drinker.Stats;
        var statuses = drinker.Statuses;
        if (statuses != null) statuses.Regenerate(stats.MaxHealth - stats.CurrentHealth, drinker.HealingTurns);
        else stats.HealFully();
        statuses?.Cure(PrototypeStatusEffectType.Poisoned, PrototypeStatusEffectType.Toxic, PrototypeStatusEffectType.Bleeding,
            PrototypeStatusEffectType.Weakened, PrototypeStatusEffectType.Blinded);
        return "Your wounds begin to heal.";
    }
}
