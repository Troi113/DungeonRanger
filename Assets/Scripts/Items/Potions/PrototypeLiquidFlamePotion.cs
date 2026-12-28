using UnityEngine;

/// <summary>Fire on the spot: under the drinker, or where the flask breaks.</summary>
public sealed class PrototypeLiquidFlamePotion : PrototypePotion
{
    public override string Id => PrototypePotions.LiquidFlame;
    public override string Name => "Potion of Liquid Flame";
    public override string Description => "Bursts violently into flame when exposed to air. Best thrown at enemies.";

    // Lights its cell and the 8 around it; each burns this many ticks (0.5 s each).
    private const int Fire = 8;

    public override bool IsHarmful => true;

    public override string Drink(PrototypePotions drinker)
    {
        PrototypeBlobs.Active?.SeedFireArea(drinker.transform.position, Fire);
        return "The potion bursts into flame around you!";
    }

    public override string Shatter(Vector3 position)
    {
        PrototypeBlobs.Active?.SeedFireArea(position, Fire);
        PrototypeGameFeel.Shake(0.25f, 0.2f);
        return "The flask shatters and bursts into flame!";
    }
}
