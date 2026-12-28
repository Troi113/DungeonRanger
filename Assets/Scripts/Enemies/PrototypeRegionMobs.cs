using System.Collections.Generic;
using UnityEngine;
using Loot = PrototypeMobs.MobLoot;
using Mob = PrototypeMobs.MobData;
using Status = PrototypeStatusEffectType;

/// <summary>
/// The creatures and bosses below the sewers, after Pixel Dungeon's bestiary (Watabou, GPL-3.0;
/// see Docs/CREDITS.md). What each one does is its own class in Enemies/Mobs or Enemies/Bosses.
/// PD's numbers are scaled to this game's hero: roughly level 5 at floor 6, 10 at floor 11,
/// 15 at floor 16 and 20 at floor 21, hitting for a few points a blow.
/// </summary>
public static class PrototypeRegionMobs
{
    // ---------------- Prison (6-9) ----------------
    public static readonly Mob Skeleton = new("skeleton", "Skeleton", 16, 3, 6, 3,
        new Color(0.86f, 0.83f, 0.72f), new Vector3(1.1f, 2f, 1.1f), modelName: "skeleton",
        experience: 4, maxLevel: 11, points: 40, loot: Loot.RandomWeapon, lootChance: 0.1f);

    public static readonly Mob Thief = new("thief", "Crazy Thief", 13, 2, 5, 1,
        new Color(0.3f, 0.32f, 0.42f), new Vector3(1f, 2f, 1f), modelName: "thief", speedMultiplier: 1.2f, evasion: 0.15f,
        experience: 4, maxLevel: 11, points: 40);

    public static readonly Mob Bandit = new("bandit", "Crazy Bandit", 16, 2, 6, 2,
        new Color(0.45f, 0.18f, 0.18f), new Vector3(1f, 2f, 1f), true, Status.Blinded, 1f, 7f, "bandit", 1.2f, evasion: 0.2f,
        experience: 5, maxLevel: 12, points: 60);

    public static readonly Mob Shaman = new("shaman", "Gnoll Shaman", 14, 3, 7, 2,
        new Color(0.45f, 0.5f, 0.7f), new Vector3(1.1f, 2f, 1.1f), modelName: "shaman",
        experience: 6, maxLevel: 14, points: 50, rangedCells: 6f, boltColor: new Color(0.6f, 0.85f, 1f),
        loot: Loot.RandomScroll, lootChance: 0.33f);

    // ---------------- Caves (11-14) ----------------
    public static readonly Mob Bat = new("bat", "Vampire Bat", 21, 4, 8, 2,
        new Color(0.42f, 0.3f, 0.4f), new Vector3(1.2f, 2f, 1f), modelName: "bat", speedMultiplier: 1.9f, evasion: 0.3f,
        experience: 7, maxLevel: 16, points: 70, loot: Loot.HealingPotion, lootChance: 0.125f);

    public static readonly Mob Brute = new("brute", "Gnoll Brute", 38, 6, 11, 5,
        new Color(0.55f, 0.4f, 0.28f), new Vector3(1.4f, 2f, 1.3f), modelName: "brute",
        experience: 8, maxLevel: 16, points: 90);

    public static readonly Mob ShieldedBrute = new("shielded_brute", "Shielded Brute", 40, 6, 11, 8,
        new Color(0.5f, 0.42f, 0.35f), new Vector3(1.4f, 2f, 1.3f), modelName: "shielded_brute", evasion: 0.15f,
        experience: 10, maxLevel: 17, points: 120);

    public static readonly Mob Spinner = new("spinner", "Cave Spinner", 28, 5, 9, 3,
        new Color(0.3f, 0.25f, 0.2f), new Vector3(1.5f, 1.7f, 1.5f), true, Status.Poisoned, 0.5f, 5f, "spinner", 1.1f,
        experience: 9, maxLevel: 16, points: 80);

    // ---------------- Dwarven city (16-19) ----------------
    public static readonly Mob Elemental = new("elemental", "Fire Elemental", 42, 8, 12, 3,
        new Color(1f, 0.5f, 0.15f), new Vector3(1.1f, 2f, 1.1f), true, Status.Burning, 0.5f, 8f, "elemental", 1.1f, evasion: 0.15f,
        experience: 10, maxLevel: 20, points: 110, loot: Loot.LiquidFlame, lootChance: 0.1f);

    public static readonly Mob Warlock = new("warlock", "Dwarf Warlock", 44, 7, 12, 5,
        new Color(0.45f, 0.25f, 0.6f), new Vector3(1.1f, 2f, 1.1f), true, Status.Weakened, 0.5f, 10f, "warlock",
        experience: 11, maxLevel: 21, points: 120, rangedCells: 5f, boltColor: new Color(0.6f, 0.25f, 1f),
        loot: Loot.RandomPotion, lootChance: 0.25f);

    public static readonly Mob Monk = new("monk", "Dwarf Monk", 46, 4, 7, 1,
        new Color(0.75f, 0.5f, 0.25f), new Vector3(1f, 2f, 1f), modelName: "monk", speedMultiplier: 1.15f, evasion: 0.35f,
        experience: 11, maxLevel: 21, points: 120, loot: Loot.Food, lootChance: 0.08f);

    public static readonly Mob SeniorMonk = new("senior_monk", "Senior Monk", 50, 5, 9, 2,
        new Color(0.6f, 0.2f, 0.18f), new Vector3(1f, 2f, 1f), true, Status.Paralyzed, 0.1f, 1.1f, "senior_monk", 1.15f, evasion: 0.4f,
        experience: 13, maxLevel: 22, points: 160, loot: Loot.Food, lootChance: 0.08f);

    public static readonly Mob Golem = new("golem", "Golem", 72, 12, 19, 9,
        new Color(0.6f, 0.45f, 0.35f), new Vector3(1.6f, 2f, 1.5f), modelName: "golem", speedMultiplier: 0.8f,
        experience: 12, maxLevel: 22, points: 140);

    // ---------------- Demon halls (21-24) ----------------
    public static readonly Mob Succubus = new("succubus", "Succubus", 54, 10, 16, 7,
        new Color(0.55f, 0.15f, 0.25f), new Vector3(1.1f, 2f, 1.1f), true, Status.Charmed, 0.33f, 3f, "succubus", 1.1f, evasion: 0.2f,
        experience: 12, maxLevel: 25, points: 160);

    public static readonly Mob Eye = new("eye", "Evil Eye", 62, 11, 16, 7,
        new Color(0.85f, 0.8f, 0.75f), new Vector3(1.3f, 2f, 1.3f), modelName: "eye", speedMultiplier: 0.8f, evasion: 0.15f,
        experience: 13, maxLevel: 25, points: 170, rangedCells: 7f, boltColor: new Color(1f, 0.15f, 0.2f));

    public static readonly Mob Scorpio = new("scorpio", "Scorpio", 66, 13, 20, 9,
        new Color(0.5f, 0.2f, 0.12f), new Vector3(1.6f, 1.8f, 1.6f), true, Status.Crippled, 0.5f, 5f, "scorpio",
        experience: 14, maxLevel: 26, points: 190, rangedCells: 7f, boltColor: new Color(0.95f, 0.75f, 0.3f),
        loot: Loot.HealingPotion, lootChance: 0.125f);

    public static readonly Mob AcidicScorpio = new("acidic_scorpio", "Acidic Scorpio", 70, 13, 20, 9,
        new Color(0.3f, 0.5f, 0.12f), new Vector3(1.6f, 1.8f, 1.6f), true, Status.Oozed, 0.5f, 5f, "acidic_scorpio",
        experience: 16, maxLevel: 27, points: 240, rangedCells: 7f, boltColor: new Color(0.6f, 1f, 0.2f),
        loot: Loot.HealingPotion, lootChance: 0.25f);

    // ---------------- Bosses ----------------
    public static readonly Mob Tengu = new("tengu", "Tengu", 90, 6, 11, 4,
        new Color(0.25f, 0.22f, 0.32f), new Vector3(2.2f, 3.2f, 2.2f), modelName: "tengu", experience: 25, maxLevel: 99, points: 1000,
        boltColor: new Color(0.8f, 0.85f, 0.95f));

    public static readonly Mob Dm300 = new("dm300", "DM-300", 170, 9, 16, 7,
        new Color(0.6f, 0.45f, 0.25f), new Vector3(2.8f, 3.2f, 2.6f), modelName: "dm300", speedMultiplier: 0.85f,
        experience: 40, maxLevel: 99, points: 1500, boltColor: new Color(0.9f, 0.65f, 0.35f));

    public static readonly Mob DwarfKing = new("dwarf_king", "King of Dwarves", 250, 12, 20, 9,
        new Color(0.75f, 0.55f, 0.25f), new Vector3(2.4f, 3.4f, 2.4f), modelName: "dwarf_king",
        experience: 60, maxLevel: 99, points: 2000, boltColor: new Color(0.45f, 1f, 0.75f));

    public static readonly Mob Yog = new("yog", "Yog-Dzewa", 300, 15, 22, 8,
        new Color(0.45f, 0.1f, 0.15f), new Vector3(3f, 3.6f, 3f), modelName: "yog",
        experience: 90, maxLevel: 99, points: 3000, boltColor: new Color(1f, 0.25f, 0.35f));

    // ---------------- What bosses call up (little or no reward of their own) ----------------
    public static readonly Mob Undead = new("undead_dwarf", "Undead Dwarf", 24, 7, 12, 3,
        new Color(0.5f, 0.6f, 0.5f), new Vector3(1.1f, 2f, 1.1f), true, Status.Paralyzed, 0.2f, 1f, "undead_dwarf", points: 20);

    public static readonly Mob RottingFist = new("rotting_fist", "Rotting Fist", 110, 13, 19, 8,
        new Color(0.45f, 0.5f, 0.25f), new Vector3(2f, 2.4f, 2f), true, Status.Oozed, 0.33f, 5f, "rotting_fist", 0.9f, points: 300);

    public static readonly Mob BurningFist = new("burning_fist", "Burning Fist", 85, 11, 17, 8,
        new Color(1f, 0.4f, 0.12f), new Vector3(2f, 2.4f, 2f), true, Status.Burning, 0.33f, 8f, "burning_fist", 0.9f, points: 300,
        rangedCells: 7f, boltColor: new Color(1f, 0.5f, 0.12f));

    public static readonly Mob Larva = new("larva", "God's Larva", 14, 8, 12, 2,
        new Color(0.8f, 0.55f, 0.5f), new Vector3(1.1f, 1.7f, 1.2f), modelName: "larva", speedMultiplier: 1.1f, points: 10);

    private static readonly Mob[] All =
    {
        Skeleton, Thief, Bandit, Shaman, Bat, Brute, ShieldedBrute, Spinner, Elemental, Warlock, Monk, SeniorMonk, Golem,
        Succubus, Eye, Scorpio, AcidicScorpio, Tengu, Dm300, DwarfKing, Yog, Undead, RottingFist, BurningFist, Larva
    };

    // Creatures of earlier versions, so an old save still loads with something fitting.
    private static readonly Dictionary<string, Mob> Renamed = new()
    {
        ["bone_guard"] = Skeleton, ["cutpurse"] = Thief, ["cell_keeper"] = Shaman, ["cave_bat"] = Bat, ["stone_brute"] = Brute,
        ["web_spinner"] = Spinner, ["ember_wisp"] = Elemental, ["clay_sentry"] = Golem, ["hexer"] = Warlock,
        ["gloom_hound"] = Succubus, ["hollow_eye"] = Eye, ["cinder_fiend"] = Scorpio
    };

    public static IReadOnlyList<Mob> List => All;

    public static bool TryGet(string id, out Mob data)
    {
        foreach (var mob in All)
            if (mob.Id == id) { data = mob; return true; }
        return Renamed.TryGetValue(id ?? "", out data);
    }
}
