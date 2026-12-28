using UnityEngine;

/// <summary>
/// Enemies and bosses below the sewers (original creatures for this game). Numbers grow with the
/// hero: roughly level 5 at floor 6, 10 at floor 11, 15 at floor 16 and 20 at floor 21.
/// </summary>
public static class PrototypeRegionMobs
{
    // ---------------- Prison (6-9) ----------------
    public static readonly PrototypeMobs.MobData BoneGuard = new("bone_guard", "Bone Guard", 16, 3, 6, 3,
        new Color(0.86f, 0.83f, 0.72f), new Vector3(1.1f, 2f, 1.1f), modelName: "bone_guard", experience: 4, maxLevel: 11, points: 40);

    // Quick hands: a hit also takes some of the hero's gold, dropped again when it dies.
    public static readonly PrototypeMobs.MobData Cutpurse = new("cutpurse", "Cutpurse", 13, 2, 5, 1,
        new Color(0.3f, 0.32f, 0.42f), new Vector3(1f, 2f, 1f), modelName: "cutpurse", speedMultiplier: 1.4f, evasion: 0.2f,
        experience: 4, maxLevel: 11, points: 40, trait: PrototypeMobs.MobTrait.StealsGold);

    public static readonly PrototypeMobs.MobData CellKeeper = new("cell_keeper", "Cell Keeper", 25, 4, 8, 4,
        new Color(0.45f, 0.5f, 0.62f), new Vector3(1.4f, 2f, 1.3f), true, PrototypeStatusEffectType.Crippled, 0.25f, 3f,
        "cell_keeper", 0.8f, experience: 6, maxLevel: 12, points: 60);

    // ---------------- Caves (11-14) ----------------
    // Drinks what it bites: heals by the damage it deals.
    public static readonly PrototypeMobs.MobData CaveBat = new("cave_bat", "Cave Bat", 21, 4, 8, 2,
        new Color(0.42f, 0.3f, 0.4f), new Vector3(1.2f, 2f, 1f), modelName: "cave_bat", speedMultiplier: 1.9f, evasion: 0.3f,
        experience: 7, maxLevel: 16, points: 70, trait: PrototypeMobs.MobTrait.DrainsLife);

    public static readonly PrototypeMobs.MobData StoneBrute = new("stone_brute", "Stone Brute", 42, 7, 12, 6,
        new Color(0.55f, 0.47f, 0.4f), new Vector3(1.6f, 2f, 1.5f), modelName: "stone_brute", speedMultiplier: 0.75f,
        experience: 9, maxLevel: 17, points: 90);

    public static readonly PrototypeMobs.MobData WebSpinner = new("web_spinner", "Web Spinner", 28, 5, 9, 3,
        new Color(0.3f, 0.25f, 0.2f), new Vector3(1.6f, 1.7f, 1.6f), true, PrototypeStatusEffectType.Poisoned, 0.45f, 4f,
        "web_spinner", 1.1f, experience: 8, maxLevel: 16, points: 80);

    // ---------------- Sunken City (16-19) ----------------
    public static readonly PrototypeMobs.MobData EmberWisp = new("ember_wisp", "Ember Wisp", 34, 6, 11, 3,
        new Color(1f, 0.5f, 0.15f), new Vector3(1.1f, 2f, 1.1f), true, PrototypeStatusEffectType.Burning, 0.3f, 8f,
        "ember_wisp", 1.1f, evasion: 0.15f, experience: 10, maxLevel: 21, points: 110, rangedCells: 4f, boltColor: new Color(1f, 0.5f, 0.12f));

    public static readonly PrototypeMobs.MobData ClaySentry = new("clay_sentry", "Clay Sentry", 72, 10, 16, 9,
        new Color(0.7f, 0.45f, 0.3f), new Vector3(1.6f, 2f, 1.5f), modelName: "clay_sentry", speedMultiplier: 0.8f,
        experience: 13, maxLevel: 22, points: 140);

    public static readonly PrototypeMobs.MobData Hexer = new("hexer", "Hexer", 44, 7, 12, 5,
        new Color(0.45f, 0.25f, 0.6f), new Vector3(1.1f, 2f, 1.1f), true, PrototypeStatusEffectType.Slowed, 0.3f, 3f,
        "hexer", experience: 12, maxLevel: 21, points: 120, rangedCells: 5f, boltColor: new Color(0.75f, 0.35f, 1f));

    // ---------------- Ember Halls (21-24) ----------------
    public static readonly PrototypeMobs.MobData GloomHound = new("gloom_hound", "Gloom Hound", 60, 10, 17, 6,
        new Color(0.2f, 0.12f, 0.16f), new Vector3(1.1f, 1.8f, 1.6f), true, PrototypeStatusEffectType.Bleeding, 0.25f, 4f,
        "gloom_hound", 1.7f, true, experience: 14, maxLevel: 27, points: 160);

    public static readonly PrototypeMobs.MobData HollowEye = new("hollow_eye", "Hollow Eye", 55, 11, 17, 6,
        new Color(0.85f, 0.8f, 0.75f), new Vector3(1.3f, 2f, 1.3f), modelName: "hollow_eye", speedMultiplier: 0.8f,
        experience: 15, maxLevel: 27, points: 170, rangedCells: 6f, boltColor: new Color(1f, 0.15f, 0.2f));

    public static readonly PrototypeMobs.MobData CinderFiend = new("cinder_fiend", "Cinder Fiend", 95, 13, 21, 10,
        new Color(0.55f, 0.14f, 0.1f), new Vector3(1.6f, 2f, 1.5f), true, PrototypeStatusEffectType.Burning, 0.35f, 8f,
        "cinder_fiend", 0.95f, experience: 18, maxLevel: 28, points: 200);

    // ---------------- Bosses (fight patterns in PrototypeRegionBoss) ----------------
    public static readonly PrototypeMobs.MobData Turnkey = new("turnkey", "The Turnkey", 90, 6, 11, 4,
        new Color(0.4f, 0.45f, 0.58f), new Vector3(2.4f, 3.2f, 2.4f), modelName: "turnkey", experience: 25, maxLevel: 99, points: 1000,
        boltColor: new Color(0.75f, 0.8f, 0.9f));

    public static readonly PrototypeMobs.MobData OldRumble = new("old_rumble", "Old Rumble", 170, 9, 16, 7,
        new Color(0.5f, 0.42f, 0.35f), new Vector3(2.8f, 3.2f, 2.6f), modelName: "old_rumble", speedMultiplier: 0.9f,
        experience: 40, maxLevel: 99, points: 1500, boltColor: new Color(0.9f, 0.65f, 0.35f));

    public static readonly PrototypeMobs.MobData BrassMagistrate = new("brass_magistrate", "Brass Magistrate", 250, 12, 20, 9,
        new Color(0.85f, 0.62f, 0.25f), new Vector3(2.4f, 3.4f, 2.4f), modelName: "brass_magistrate",
        experience: 60, maxLevel: 99, points: 2000, boltColor: new Color(1f, 0.85f, 0.3f));

    public static readonly PrototypeMobs.MobData Unlit = new("unlit", "The Unlit", 360, 15, 24, 10,
        new Color(0.1f, 0.07f, 0.12f), new Vector3(2.4f, 3.6f, 2.4f), modelName: "unlit", speedMultiplier: 1.1f,
        experience: 90, maxLevel: 99, points: 3000, boltColor: new Color(1f, 0.25f, 0.35f));

    // Per region after the sewers: common, second, tough. The tougher ones turn up more the deeper you are.
    private static readonly PrototypeMobs.MobData[][] ByRegion =
    {
        new[] { BoneGuard, Cutpurse, CellKeeper },
        new[] { CaveBat, WebSpinner, StoneBrute },
        new[] { EmberWisp, Hexer, ClaySentry },
        new[] { GloomHound, HollowEye, CinderFiend }
    };

    private static readonly PrototypeMobs.MobData[] Bosses = { Turnkey, OldRumble, BrassMagistrate, Unlit };

    public static bool TryGet(string id, out PrototypeMobs.MobData data)
    {
        foreach (var region in ByRegion)
            foreach (var mob in region)
                if (mob.Id == id) { data = mob; return true; }
        foreach (var boss in Bosses)
            if (boss.Id == id) { data = boss; return true; }
        data = default;
        return false;
    }

    /// <summary>A seeded pick for a floor below the sewers.</summary>
    public static PrototypeMobs.MobData ForFloor(int floor, System.Random random)
    {
        var mobs = ByRegion[Mathf.Clamp(PrototypeRegions.Index(floor) - 1, 0, ByRegion.Length - 1)];
        var depth = Mathf.Clamp(PrototypeRegions.FloorInRegion(floor), 1, 4);
        // Weights common : second : tough go from 3:1:0 to 3:3:3 across the region's four floors.
        var second = 0.5f + depth * 0.65f;
        var tough = (depth - 1) * 1f;
        var roll = random.NextDouble() * (3f + second + tough);
        return roll < 3f ? mobs[0] : roll < 3f + second ? mobs[1] : mobs[2];
    }
}
