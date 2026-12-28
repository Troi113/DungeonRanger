using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Potions, after Pixel Dungeon's Potion classes. Each run gives every potion a random color
/// ("crimson potion"); a potion is identified when drunk (Liquid Flame also when it shatters in
/// view) or with a Scroll of Identify. Drinking applies the effect to the ranger; a thrown potion
/// shatters where it lands: Liquid Flame bursts into fire, the others splash harmlessly.
///   Healing       - restores all health gradually (over `healingTurns` turns, starting once play
///                   resumes), and cures poison, toxic gas, and bleeding at once.
///   Strength      - +1 Strength, permanently.
///   Experience    - gains enough experience for the next level.
///   Invisibility  - enemies cannot see the ranger for a while; attacking ends it.
///   Liquid Flame  - fire on the spot (drinking sets fire under the ranger!).
/// </summary>
[RequireComponent(typeof(PrototypePlayerStats))]
public sealed class PrototypePotions : MonoBehaviour
{
    public const string Healing = "health_potion";
    public const string Strength = "strength_potion";
    public const string Experience = "potion_experience";
    public const string Invisibility = "potion_invisibility";
    public const string LiquidFlame = "potion_liquid_flame";

    [SerializeField] private float invisibilitySeconds = 15f;
    [SerializeField] private int healingTurns = 5;

    // The order is what a run's colors are shuffled in: add new potions at the end.
    private static readonly PrototypePotion[] Kinds =
    {
        new PrototypeHealingPotion(), new PrototypeStrengthPotion(), new PrototypeExperiencePotion(),
        new PrototypeInvisibilityPotion(), new PrototypeLiquidFlamePotion()
    };
    private static readonly string[] Colors = { "turquoise", "crimson", "azure", "jade", "golden", "magenta", "charcoal", "ivory", "amber", "bistre", "indigo", "silver" };
    private static readonly Color[] Tints =
    {
        new(0.25f, 0.85f, 0.8f), new(0.75f, 0.08f, 0.15f), new(0.2f, 0.45f, 0.95f), new(0.2f, 0.65f, 0.35f),
        new(1f, 0.8f, 0.2f), new(0.85f, 0.2f, 0.75f), new(0.18f, 0.18f, 0.2f), new(0.95f, 0.93f, 0.85f),
        new(0.95f, 0.6f, 0.15f), new(0.45f, 0.32f, 0.2f), new(0.3f, 0.2f, 0.6f), new(0.75f, 0.78f, 0.82f)
    };

    /// <summary>The ranger's potion knowledge for the current run (also used to color potion pickups).</summary>
    public static PrototypePotions Current { get; private set; }

    private readonly Dictionary<string, int> colorIndex = new();
    private readonly HashSet<string> known = new();
    private PrototypePlayerStats stats;

    public static bool IsPotion(string id) => Of(id) != null;
    public static bool IsHarmful(string id) => Of(id)?.IsHarmful ?? false;
    /// <summary>The kind of potion, or null.</summary>
    public static PrototypePotion Of(string id) => PrototypeMagicItem.Find(Kinds, id);

    // What a potion may use of its drinker.
    public PrototypePlayerStats Stats => stats;
    public PrototypeStatusEffects Statuses => GetComponent<PrototypeStatusEffects>();
    public int HealingTurns => healingTurns;
    public float InvisibilitySeconds => invisibilitySeconds;

    public IEnumerable<string> KnownPotions => known;

    private void Awake()
    {
        stats = GetComponent<PrototypePlayerStats>();
        Current = this;
        Initialize(PrototypeLevelGenerator.Seed);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    /// <summary>Assigns this run's random colors (same seed, same colors).</summary>
    public void Initialize(int runSeed)
    {
        Current = this;
        known.Clear();
        colorIndex.Clear();
        var random = new System.Random(runSeed + 7331);
        var available = new List<int>();
        for (var i = 0; i < Colors.Length; i++) available.Add(i);
        foreach (var kind in Kinds)
        {
            var pick = random.Next(available.Count);
            colorIndex[kind.Id] = available[pick];
            available.RemoveAt(pick);
        }
    }

    public void RestoreKnown(IEnumerable<string> ids)
    {
        foreach (var id in ids) if (IsPotion(id)) known.Add(id);
    }

    public bool IsKnown(string id) => known.Contains(id);
    public void SetKnown(string id) { if (IsPotion(id)) known.Add(id); }

    public Color TintOf(string id) => colorIndex.TryGetValue(id, out var i) ? Tints[i] : Color.white;

    public string NameOf(string id)
    {
        var kind = Of(id);
        if (kind == null) return id;
        return IsKnown(id) ? kind.Name : $"{Colors[colorIndex[id]]} potion";
    }

    public string Description(string id)
    {
        if (!IsKnown(id))
            return $"This flask contains a swirling {Colors[colorIndex[id]]} liquid. Who knows what it will do when drunk or thrown?";
        return Of(id).Description;
    }

    /// <summary>Applies a potion to the ranger and identifies it. Returns a log message.</summary>
    public string Drink(string id)
    {
        SetKnown(id);
        PrototypeCombatSounds.Potion();
        return Of(id)?.Drink(this) ?? "";
    }

    /// <summary>A potion breaking at a point (thrown). Returns a log message.</summary>
    public string Shatter(string id, Transform floor, Vector3 position)
    {
        // The flask is gone either way: glass smash and shards.
        PrototypeCombatSounds.PotionShatter();
        PrototypeGameFeel.Sparks(new Vector3(position.x, 0.4f, position.z), new Color(0.85f, 0.95f, 1f), 16);
        // A potion that does something when it breaks gives itself away.
        var effect = Of(id)?.Shatter(position);
        if (effect != null)
        {
            SetKnown(id);
            return effect;
        }
        PrototypeGameFeel.Sparks(new Vector3(position.x, 0.6f, position.z), TintOf(id), 12);
        return $"The flask shatters and {Colors[colorIndex[id]]} liquid splashes harmlessly.";
    }
}
