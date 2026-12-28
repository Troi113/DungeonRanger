using System;
using System.Collections.Generic;
using UnityEngine;
using Region = PrototypeRegionMobs;

/// <summary>Picks the PrototypeEnemy subclass for a creature. A new one with its own behaviour only needs a line here.</summary>
public static class PrototypeEnemyFactory
{
    private static readonly Dictionary<string, Type> Special = new()
    {
        [PrototypeMobs.Goo.Id] = typeof(PrototypeGooBoss),
        [Region.Tengu.Id] = typeof(PrototypeTenguBoss),
        [Region.Dm300.Id] = typeof(PrototypeDm300Boss),
        [Region.DwarfKing.Id] = typeof(PrototypeDwarfKingBoss),
        [Region.Yog.Id] = typeof(PrototypeYogBoss),
        [Region.RottingFist.Id] = typeof(PrototypeRottingFistEnemy),
        [Region.BurningFist.Id] = typeof(PrototypeBurningFistEnemy),
        [PrototypeMobs.Swarm.Id] = typeof(PrototypeSwarmEnemy),
        [PrototypeMobs.SwarmHalf.Id] = typeof(PrototypeSwarmEnemy),
        [Region.Skeleton.Id] = typeof(PrototypeSkeletonEnemy),
        [Region.Thief.Id] = typeof(PrototypeThiefEnemy),
        [Region.Bandit.Id] = typeof(PrototypeThiefEnemy),
        [Region.Shaman.Id] = typeof(PrototypeShamanEnemy),
        [Region.Bat.Id] = typeof(PrototypeBatEnemy),
        [Region.Brute.Id] = typeof(PrototypeBruteEnemy),
        [Region.ShieldedBrute.Id] = typeof(PrototypeBruteEnemy),
        [Region.Spinner.Id] = typeof(PrototypeSpinnerEnemy),
        [Region.Elemental.Id] = typeof(PrototypeElementalEnemy),
        [Region.Monk.Id] = typeof(PrototypeMonkEnemy),
        [Region.SeniorMonk.Id] = typeof(PrototypeMonkEnemy),
        [Region.Golem.Id] = typeof(PrototypeGolemEnemy),
        [Region.Succubus.Id] = typeof(PrototypeSuccubusEnemy),
        [Region.Eye.Id] = typeof(PrototypeEyeEnemy),
        [Region.Scorpio.Id] = typeof(PrototypeScorpioEnemy),
        [Region.AcidicScorpio.Id] = typeof(PrototypeAcidicScorpioEnemy),
        ["statue"] = typeof(PrototypeStatueEnemy),
        ["piranha"] = typeof(PrototypePiranhaEnemy),
        ["fetid_rat"] = typeof(PrototypeFetidRatEnemy),
        ["curse"] = typeof(PrototypeCurseEnemy)
    };

    public static PrototypeEnemy AddTo(GameObject body, PrototypeMobs.MobData data) =>
        (PrototypeEnemy)body.AddComponent(TypeOf(data));

    /// <summary>The creature's own class, or a plain shooter, hunter or brawler by its numbers.</summary>
    private static Type TypeOf(PrototypeMobs.MobData data)
    {
        if (Special.TryGetValue(data.Id, out var type)) return type;
        if (data.RangedCells > 0f) return typeof(PrototypeRangedEnemy);
        return data.Aggressive ? typeof(PrototypeAggressiveEnemy) : typeof(PrototypeEnemy);
    }
}
