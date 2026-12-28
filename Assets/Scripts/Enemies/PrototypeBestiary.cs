using System;
using System.Collections.Generic;
using Mob = PrototypeMobs.MobData;
using Region = PrototypeRegionMobs;

/// <summary>
/// Who roams which floor. The weights are Pixel Dungeon's Bestiary (Watabou, GPL-3.0). Every pick
/// has a small chance to be the creature's rarer, nastier variant instead.
/// </summary>
public static class PrototypeBestiary
{
    private static readonly Mob Rat = PrototypeMobs.Rat, Gnoll = PrototypeMobs.Gnoll, Crab = PrototypeMobs.Crab, Swarm = PrototypeMobs.Swarm;

    private static readonly Dictionary<int, (Mob mob, float weight)[]> Floors = new()
    {
        [1] = new[] { (Rat, 1f) },
        [2] = new[] { (Rat, 1f), (Gnoll, 1f) },
        [3] = new[] { (Rat, 1f), (Gnoll, 2f), (Crab, 1f), (Swarm, 0.02f) },
        [4] = new[] { (Rat, 1f), (Gnoll, 2f), (Crab, 3f), (Swarm, 0.02f), (Region.Skeleton, 0.01f), (Region.Thief, 0.01f) },
        [6] = new[] { (Region.Skeleton, 4f), (Region.Thief, 2f), (Swarm, 1f), (Region.Shaman, 0.2f) },
        [7] = new[] { (Region.Skeleton, 3f), (Region.Shaman, 1f), (Region.Thief, 1f), (Swarm, 1f) },
        [8] = new[] { (Region.Skeleton, 3f), (Region.Shaman, 2f), (Gnoll, 1f), (Region.Thief, 1f), (Swarm, 1f), (Region.Bat, 0.02f) },
        [9] = new[] { (Region.Skeleton, 3f), (Region.Shaman, 3f), (Region.Thief, 1f), (Swarm, 1f), (Region.Bat, 0.02f), (Region.Brute, 0.01f) },
        [11] = new[] { (Region.Bat, 1f), (Region.Brute, 0.2f) },
        [12] = new[] { (Region.Bat, 1f), (Region.Brute, 1f), (Region.Spinner, 0.2f) },
        [13] = new[] { (Region.Bat, 1f), (Region.Brute, 3f), (Region.Shaman, 1f), (Region.Spinner, 1f), (Region.Elemental, 0.02f) },
        [14] = new[] { (Region.Bat, 1f), (Region.Brute, 3f), (Region.Shaman, 1f), (Region.Spinner, 4f), (Region.Elemental, 0.02f), (Region.Monk, 0.01f) },
        [16] = new[] { (Region.Elemental, 1f), (Region.Warlock, 1f), (Region.Monk, 0.2f) },
        [17] = new[] { (Region.Elemental, 1f), (Region.Monk, 1f), (Region.Warlock, 1f) },
        [18] = new[] { (Region.Elemental, 1f), (Region.Monk, 2f), (Region.Golem, 1f), (Region.Warlock, 1f) },
        [19] = new[] { (Region.Elemental, 1f), (Region.Monk, 2f), (Region.Golem, 3f), (Region.Warlock, 1f), (Region.Succubus, 0.02f) },
        [21] = new[] { (Region.Eye, 1f) },
        [22] = new[] { (Region.Succubus, 1f), (Region.Eye, 1f) },
        [23] = new[] { (Region.Succubus, 1f), (Region.Eye, 2f), (Region.Scorpio, 1f) },
        [24] = new[] { (Region.Succubus, 1f), (Region.Eye, 2f), (Region.Scorpio, 3f) }
    };

    private static readonly Dictionary<string, Mob> RareVariants = new()
    {
        [Rat.Id] = PrototypeMobs.AlbinoRat,
        [Region.Thief.Id] = Region.Bandit,
        [Region.Brute.Id] = Region.ShieldedBrute,
        [Region.Monk.Id] = Region.SeniorMonk,
        [Region.Scorpio.Id] = Region.AcidicScorpio
    };

    private const float RareShare = 0.05f;

    /// <summary>Every creature a regular floor can hold, each followed by its rare variant. Rare: under 1 in 20, or a variant.</summary>
    public static List<(Mob mob, bool rare)> LivingOn(int floor)
    {
        var living = new List<(Mob, bool)>();
        if (!Floors.TryGetValue(floor, out var table)) return living;
        var total = 0f;
        foreach (var entry in table) total += entry.weight;
        foreach (var (mob, weight) in table)
        {
            living.Add((mob, weight < total * RareShare));
            if (RareVariants.TryGetValue(mob.Id, out var variant)) living.Add((variant, true));
        }
        return living;
    }

    /// <summary>A seeded pick for a floor. Boss floors borrow the floor above them (summoning traps).</summary>
    public static Mob ForFloor(int floor, Random random, float rareChance)
    {
        while (floor > 1 && !Floors.ContainsKey(floor)) floor--;
        var table = Floors[Math.Max(1, floor)];
        var total = 0f;
        foreach (var entry in table) total += entry.weight;
        var roll = random.NextDouble() * total;
        var picked = table[table.Length - 1].mob;
        foreach (var entry in table)
        {
            if (roll < entry.weight) { picked = entry.mob; break; }
            roll -= entry.weight;
        }
        return RareVariants.TryGetValue(picked.Id, out var rare) && random.NextDouble() < rareChance ? rare : picked;
    }
}
