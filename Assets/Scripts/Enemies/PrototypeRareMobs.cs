using UnityEngine;
using Mob = PrototypeMobs.MobData;

/// <summary>
/// Creatures that do not roam: they are placed on their own (statues, piranhas), rise from graves
/// (wraiths) or belong to a quest. After Pixel Dungeon, most of them grow with the floor.
/// </summary>
public static class PrototypeRareMobs
{
    /// <summary>Stands still until struck; fights with the weapon it is holding and drops it.</summary>
    public static Mob Statue(int floor) => new("statue", "Animated Statue", 8 + floor * 3, 1 + floor / 2, 4 + floor * 3 / 4, 2 + floor / 4,
        new Color(0.6f, 0.62f, 0.62f), new Vector3(1.1f, 2f, 1.1f), modelName: "statue", experience: 2 + floor / 2, maxLevel: 99, points: 30 + floor * 6);

    /// <summary>Never leaves its pool, but bites hard at anyone near the edge.</summary>
    public static Mob Piranha(int floor) => new("piranha", "Giant Piranha", 5 + floor * 2, 2 + floor / 3, 4 + floor * 3 / 4, 1 + floor / 5,
        new Color(0.3f, 0.5f, 0.55f), new Vector3(1f, 1.7f, 1.4f), modelName: "piranha", speedMultiplier: 1.7f, aggressive: true, evasion: 0.15f,
        experience: 2 + floor / 2, maxLevel: 99, points: 20 + floor * 5, loot: PrototypeMobs.MobLoot.Food, lootChance: 1f);

    /// <summary>One touch ends it, if you can touch it.</summary>
    public static Mob Wraith(int floor) => new("wraith", "Wraith", 1, 1 + floor / 5, 3 + floor * 2 / 3, 0,
        new Color(0.35f, 0.4f, 0.5f), new Vector3(1.1f, 2f, 1.1f), modelName: "wraith", evasion: 0.6f, points: 15 + floor * 2);

    public static readonly Mob FetidRat = new("fetid_rat", "Fetid Rat", 14, 2, 4, 1,
        new Color(0.5f, 0.6f, 0.3f), new Vector3(1.1f, 1.8f, 1.7f), modelName: "fetid_rat", experience: 4, maxLevel: 99, points: 100);

    public static Mob Curse(int floor) => new("curse", "Curse Personification", 14 + floor * 3, 2, 4, 1,
        new Color(0.2f, 0.15f, 0.28f), new Vector3(1.2f, 2f, 1.2f), modelName: "curse", speedMultiplier: 0.6f, experience: 5, maxLevel: 99, points: 120);
}
