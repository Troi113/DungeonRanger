using UnityEngine;

/// <summary>
/// Prototype mob stats. Values are scaled-down, real-time adaptations of Pixel Dungeon's
/// marsupial rat, albino rat, gnoll scout, mimic and Goo, sized for the ranger's 20 health and 1-3 damage weapons.
/// </summary>
public static class PrototypeMobs
{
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

        public MobData(string id, string name, int health, int minDamage, int maxDamage, int defense, Color color, Vector3 scale,
            bool hasOnHitEffect = false, PrototypeStatusEffectType onHitEffect = default, float onHitChance = 0f, float onHitDuration = 0f,
            string modelName = null)
        {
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
        }
    }

    public static readonly MobData Rat = new("rat", "Rat", 4, 1, 2, 1,
        new Color(0.62f, 0.42f, 0.28f), new Vector3(0.9f, 1.6f, 1.4f), modelName: "Rat3");

    // Rarer, tougher rat whose bites can cause bleeding.
    public static readonly MobData AlbinoRat = new("albino_rat", "Albino Rat", 8, 1, 2, 1,
        new Color(0.95f, 0.9f, 0.9f), new Vector3(1f, 1.7f, 1.5f),
        true, PrototypeStatusEffectType.Bleeding, 0.5f, 3f, "Rat1");

    // Goo keeps its existing health, size, and charge; these add a damage range, defense, and ooze.
    public static readonly MobData Goo = new("goo", "Goo", 18, 1, 3, 1,
        new Color(0.2f, 0.75f, 0.35f), new Vector3(9f, 6f, 9f),
        true, PrototypeStatusEffectType.Oozed, 0.33f, 5f);

    // Pixel Dungeon's gnoll scout (HT 12, 2-5 damage, armor 2), scaled down like the rats.
    public static readonly MobData Gnoll = new("gnoll", "Gnoll Scout", 6, 1, 3, 2,
        new Color(0.62f, 0.5f, 0.32f), new Vector3(1.3f, 2.4f, 1.3f), modelName: "gnoll");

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
        "mimic" => Mimic(floor),
        _ => Rat
    };

    /// <summary>
    /// Pixel Dungeon's Bestiary for the sewers, limited to the mobs this game has (crabs, swarms,
    /// skeletons and thieves are not in yet): floor 1 rats only; floor 2 rats and gnolls 1:1;
    /// floors 3-4 rats and gnolls 1:2. A rat is sometimes an albino rat.
    /// </summary>
    public static MobData ForFloor(int floor, System.Random random, float albinoChance)
    {
        var gnollWeight = floor <= 1 ? 0f : floor == 2 ? 1f : 2f;
        if (random.NextDouble() * (1f + gnollWeight) >= 1f) return Gnoll;
        return random.NextDouble() < albinoChance ? AlbinoRat : Rat;
    }

    /// <summary>Bell-curved roll like Pixel Dungeon's NormalIntRange: the average of two uniform rolls.</summary>
    public static int RollDamage(int min, int max)
    {
        if (max <= min) return min;
        return (Random.Range(min, max + 1) + Random.Range(min, max + 1)) / 2;
    }
}
