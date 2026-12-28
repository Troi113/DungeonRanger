/// <summary>+1 Strength, permanently.</summary>
public sealed class PrototypeStrengthPotion : PrototypePotion
{
    public override string Id => PrototypePotions.Strength;
    public override string Name => "Potion of Strength";
    public override string Description => "Permanently increases your Strength by 1.";

    public override string Drink(PrototypePotions drinker)
    {
        drinker.Stats.AddStrength(1);
        return $"Newfound strength surges through your body. (STR {drinker.Stats.Strength})";
    }
}
