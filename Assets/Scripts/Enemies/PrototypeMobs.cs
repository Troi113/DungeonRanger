using UnityEngine;

/// <summary>
/// Prototype mob stats. Values are scaled-down, real-time adaptations of Pixel Dungeon's
/// marsupial rat, albino rat, gnoll scout, sewer crab, mimic and Goo, sized for the ranger's 20 health and 1-3 damage weapons.
/// </summary>
public static class PrototypeMobs
{
    /// <summary>What a creature sometimes leaves behind.</summary>
    public enum MobLoot { None, HealingPotion, LiquidFlame, RandomPotion, RandomScroll, RandomWeapon, Food }

    public readonly struct MobData
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int Health;
        public readonly int MinDamage;
        public readonly int MaxDamage;
        /// <summary>Each hit on this mob is reduced by a random 0..Defense, never below 1.</summary>
        public readonly int Defense;
        public readonly Color Color;
        public readonly Vector3 Scale;
        public readonly bool HasOnHitEffect;
        public readonly PrototypeStatusEffectType OnHitEffect;
        public readonly float OnHitChance;
        public readonly float OnHitDuration;
        /// <summary>Rat Pack model name, or null to use a plain shape.</summary>
        public readonly string ModelName;
        /// <summary>Multiplies walking and chasing speed (crabs run at 2x, like PD's baseSpeed 2).</summary>
        public readonly float SpeedMultiplier;
        /// <summary>
        /// Hyper aggressive: sleeps and wakes like other mobs, but once awake sees farther, attacks
        /// faster, and keeps hunting the ranger even out of sight (unless invisible or far away).
        /// </summary>
        public readonly bool Aggressive;
        /// <summary>Chance (0..1) that an awake mob dodges a bow shot or melee strike outright.</summary>
        public readonly float Evasion;
        /// <summary>Experience for the kill, given up to hero level MaxLevel (0 = the sewer table in PrototypeDungeonRun).</summary>
        public readonly int Experience;
        public readonly int MaxLevel;
        /// <summary>Score for the kill (0 = the sewer table).</summary>
        public readonly int Points;
        /// <summary>Shoots bolts at a hero in sight within this many cells (0 = melee only).</summary>
        public readonly float RangedCells;
        public readonly Color BoltColor;
        public readonly MobLoot Loot;
        public readonly float LootChance;

        public MobData(string id, string name, int health, int minDamage, int maxDamage, int defense, Color color, Vector3 scale,
            bool hasOnHitEffect = false, PrototypeStatusEffectType onHitEffect = default, float onHitChance = 0f, float onHitDuration = 0f,
            string modelName = null, float speedMultiplier = 1f, bool aggressive = false, float evasion = 0f,
            int experience = 0, int maxLevel = 0, int points = 0, float rangedCells = 0f, Color boltColor = default, MobLoot loot = MobLoot.None, float lootChance = 0f)
        {
            Experience = experience;
            MaxLevel = maxLevel;
            Points = points;
            RangedCells = rangedCells;
            BoltColor = boltColor;
            Loot = loot;
            LootChance = lootChance;
            Id = id;
            Name = name;
            Health = health;
            MinDamage = minDamage;
            MaxDamage = maxDamage;
            Defense = defense;
            Color = color;
            Scale = scale;
            HasOnHitEffect = hasOnHitEffect;
            OnHitEffect = onHitEffect;
            OnHitChance = onHitChance;
            OnHitDuration = onHitDuration;
            ModelName = modelName;
            SpeedMultiplier = speedMultiplier <= 0f ? 1f : speedMultiplier;
            Aggressive = aggressive;
            Evasion = Mathf.Clamp01(evasion);
        }
    }

    public static readonly MobData Rat = new("rat", "Rat", 4, 1, 2, 1,
        new Color(0.62f, 0.42f, 0.28f), new Vector3(0.9f, 1.6f, 1.4f), modelName: "Rat3");

    // Rarer, tougher rat whose bites can cause bleeding.
    public static readonly MobData AlbinoRat = new("albino_rat", "Albino Rat", 8, 1, 2, 1,
        new Color(0.95f, 0.9f, 0.9f), new Vector3(1f, 1.7f, 1.5f),
        true, PrototypeStatusEffectType.Bleeding, 0.5f, 3f, "Rat1");

    // Goo: toughened to 35 health (was 18) and 2 armor (was 1); same size, charge and ooze.
    public static readonly MobData Goo = new("goo", "Goo", 35, 2, 4, 2,
        new Color(0.2f, 0.75f, 0.35f), new Vector3(9f, 6f, 9f),
        true, PrototypeStatusEffectType.Oozed, 0.33f, 5f);

    // Pixel Dungeon's swarm (HT 80): bites weakly, but every hit it survives splits it in two.
    public static readonly MobData Swarm = new("swarm", "Swarm of Flies", 18, 1, 3, 0,
        new Color(0.25f, 0.28f, 0.2f), new Vector3(1.1f, 2f, 1.1f), modelName: "swarm", speedMultiplier: 1.1f, evasion: 0.1f,
        experience: 3, maxLevel: 9, points: 30, loot: MobLoot.HealingPotion, lootChance: 0.2f);

    // The halves a swarm splits into: the same flies, but no reward for making more of them.
    public static readonly MobData SwarmHalf = new("swarm_half", "Swarm of Flies", 9, 1, 3, 0,
        Swarm.Color, Swarm.Scale, modelName: "swarm", speedMultiplier: 1.1f, evasion: 0.1f, points: 5);

    // Pixel Dungeon's gnoll scout (HT 12, 2-5 damage, armor 2), scaled down like the rats, then a bit tougher.
    public static readonly MobData Gnoll = new("gnoll", "Gnoll Scout", 8, 1, 4, 2,
        new Color(0.62f, 0.5f, 0.32f), new Vector3(1.1f, 2f, 1.1f), modelName: "gnoll");

    // Pixel Dungeon's sewer crab (HT 15, 3-6 damage, armor 4, speed 2), scaled down like the others:
    // super fast and hyper aggressive.
    public static readonly MobData Crab = new("crab", "Sewer Crab", 8, 2, 3, 3,
        new Color(0.85f, 0.35f, 0.15f), new Vector3(1.12f, 1.6f, 0.96f), modelName: "crab", speedMultiplier: 2f, aggressive: true, evasion: 0.35f);

    /// <summary>
    /// Pixel Dungeon's mimic scales with depth: HT (3 + depth) * 4, damage HT/10..HT/4. Here HT is
    /// halved like the other mobs, so it is 8 health on floor 1 and 14 on floor 4.
    /// </summary>
    public static MobData Mimic(int floor)
    {
        var health = (3 + Mathf.Max(1, floor)) * 2;
        return new MobData("mimic", "Mimic", health, Mathf.Max(1, health / 10), Mathf.Max(2, health / 4), 1,
            new Color(0.55f, 0.35f, 0.18f), new Vector3(1.8f, 1.6f, 1.4f), modelName: "mimic");
    }

    /// <summary>Looks a mob up by id (saved summoned enemies).</summary>
    public static MobData ById(string id, int floor) => id switch
    {
        "albino_rat" => AlbinoRat,
        "gnoll" => Gnoll,
        "crab" => Crab,
        "swarm" => Swarm,
        "swarm_half" => SwarmHalf,
        "mimic" => Mimic(floor),
        "statue" => PrototypeRareMobs.Statue(floor),
        "piranha" => PrototypeRareMobs.Piranha(floor),
        "wraith" => PrototypeRareMobs.Wraith(floor),
        "fetid_rat" => PrototypeRareMobs.FetidRat,
        "curse" => PrototypeRareMobs.Curse(floor),
        _ => PrototypeRegionMobs.TryGet(id, out var data) ? data : Rat
    };

    /// <summary>Bell-curved roll like Pixel Dungeon's NormalIntRange: the average of two uniform rolls.</summary>
    public static int RollDamage(int min, int max)
    {
        if (max <= min) return min;
        return (Random.Range(min, max + 1) + Random.Range(min, max + 1)) / 2;
    }
}
