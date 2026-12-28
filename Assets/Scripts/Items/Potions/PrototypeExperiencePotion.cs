/// <summary>Enough experience for the next level.</summary>
public sealed class PrototypeExperiencePotion : PrototypePotion
{
    public override string Id => PrototypePotions.Experience;
    public override string Name => "Potion of Experience";
    public override string Description => "Instantly raises your experience level.";

    public override string Drink(PrototypePotions drinker)
    {
        var stats = drinker.Stats;
        stats.EarnExperience(stats.ExperienceToLevel - stats.Experience);
        return $"You feel more experienced! (Level {stats.Level})";
    }
}
