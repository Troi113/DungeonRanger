/// <summary>Enemies cannot see the hero for a while; attacking ends it.</summary>
public sealed class PrototypeInvisibilityPotion : PrototypePotion
{
    public override string Id => PrototypePotions.Invisibility;
    public override string Name => "Potion of Invisibility";
    public override string Description => "Makes you invisible for a while: enemies cannot see you. Attacking ends it.";

    public override string Drink(PrototypePotions drinker)
    {
        drinker.Statuses?.Apply(PrototypeStatusEffectType.Invisible, drinker.InvisibilitySeconds);
        return "You see your hands turn invisible!";
    }
}
