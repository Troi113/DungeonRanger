using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ring data and effects, adapted from Pixel Dungeon's Ring (original code). Six rings, worn in
/// the two artifact/ring slots, all sharing one mystical model (PrototypeRingModel) told apart
/// only by their gem colour. Like PD, each run gives every kind of ring a random gem, so a new
/// ring is just a "garnet ring" until you know what it does: wearing it for `SecondsToKnow`
/// (or a Scroll of Identify) reveals its kind for the rest of the run, and its level and curse.
/// Rings only come from gold chests (one per run). Generated like PD's Ring.random(): level
/// 1-3, but 30% of the time the level is negative and the ring is cursed (it binds to the finger
/// and hurts instead of helps). Scrolls of Upgrade raise a ring's level and lift its curse.
/// Effects scale with the total level of that kind worn (L):
///   Accuracy: point-blank arrow misses x(1 - 0.25 L).
///   Evasion: L &gt; 0: dodge an enemy's hit with chance 6% x L; L &lt; 0: a hit deals +1 with chance 10% x -L.
///   Haste: move speed x(1 + 0.1 L).
///   Shadows: how close enemies must be to wake, and how far awake ones see you, x(1 - 0.15 L).
///   Thorns: an enemy that hurts you takes 0..that much damage back.
///   Strength: +L Strength.
/// </summary>
public static class PrototypeRings
{
    public const string Accuracy = "ring_accuracy";
    public const string Evasion = "ring_evasion";
    public const string Haste = "ring_haste";
    public const string Shadows = "ring_shadows";
    public const string Thorns = "ring_thorns";
    public const string Strength = "ring_strength";
    public const float SecondsToKnow = 60f;

    private static readonly string[] Ids = { Accuracy, Evasion, Haste, Shadows, Thorns, Strength };

    private static readonly string[] GemNames = { "ruby", "emerald", "sapphire", "amethyst", "topaz", "onyx", "opal", "garnet" };
    private static readonly Color[] GemColors =
    {
        new(0.92f, 0.12f, 0.16f), new(0.12f, 0.82f, 0.42f), new(0.16f, 0.36f, 0.98f), new(0.62f, 0.25f, 0.88f),
        new(1f, 0.72f, 0.15f), new(0.2f, 0.2f, 0.26f), new(0.82f, 0.92f, 1f), new(0.58f, 0.06f, 0.24f)
    };

    // This run's gem for each kind of ring (index into GemNames), and the kinds already known.
    private static readonly Dictionary<string, int> GemOf = new();
    private static readonly HashSet<string> Known = new();

    public static bool IsRing(string itemId) => System.Array.IndexOf(Ids, itemId) >= 0;
    public static int Count => Ids.Length;
    public static string GetId(int index) => Ids[index];

    /// <summary>New run (or a restored one): shuffles which gem each kind of ring gets and forgets what is known.</summary>
    public static void Initialize(int runSeed)
    {
        var order = new List<int>();
        for (var i = 0; i < GemNames.Length; i++) order.Add(i);
        var random = new System.Random(runSeed + 5050);
        for (var i = order.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        GemOf.Clear();
        for (var i = 0; i < Ids.Length; i++) GemOf[Ids[i]] = order[i];
        Known.Clear();
    }

    public static void RestoreKnown(IEnumerable<string> ids)
    {
        if (ids == null) return;
        foreach (var id in ids) if (IsRing(id)) Known.Add(id);
    }

    public static List<string> KnownIds() => new(Known);

    public static bool IsKnown(string itemId) => Known.Contains(itemId);

    public static void SetKnown(string itemId)
    {
        if (IsRing(itemId)) Known.Add(itemId);
    }

    /// <summary>This run's gem for the kind of ring (before any run: a fixed one per kind, used by the Showcase).</summary>
    public static int GemIndex(string itemId) =>
        GemOf.TryGetValue(itemId, out var gem) ? gem : Mathf.Max(0, System.Array.IndexOf(Ids, itemId)) % GemNames.Length;

    public static Color ColorOf(string itemId) => GemColors[GemIndex(itemId)];
    public static string GemName(string itemId) => GemNames[GemIndex(itemId)];

    public static string NameOf(string itemId) => itemId switch
    {
        Accuracy => "Ring of Accuracy",
        Evasion => "Ring of Evasion",
        Haste => "Ring of Haste",
        Shadows => "Ring of Shadows",
        Thorns => "Ring of Thorns",
        Strength => "Ring of Strength",
        _ => "Ring"
    };

    /// <summary>What the ranger can call it: its kind once known, otherwise only its gem.</summary>
    public static string KnownName(string itemId) =>
        IsKnown(itemId) ? NameOf(itemId) : $"{char.ToUpperInvariant(GemName(itemId)[0])}{GemName(itemId).Substring(1)} Ring";

    public static string Description(string itemId)
    {
        if (!IsKnown(itemId))
            return $"This mystical band is set with a {GemName(itemId)} that glitters in the darkness. Who knows what it does when worn?";
        return itemId switch
        {
            Accuracy => "Steadies your aim: point-blank arrows miss less often.",
            Evasion => "Makes you harder to hit: you sometimes dodge enemy attacks.",
            Haste => "Quickens your step: you move faster.",
            Shadows => "Enemies are less likely to notice you: they must come closer to wake, and see you from less far.",
            Thorns => "An enemy that hurts you is itself wounded by part of the damage it deals.",
            Strength => "Lends its wearer strength: it adds its level to your Strength.",
            _ => ""
        };
    }

    /// <summary>"Ring of Haste +2" once known and identified; "Garnet Ring" before.</summary>
    public static string DisplayName(PrototypeInventoryItem item)
    {
        var name = KnownName(item.ItemId);
        if (!item.IsIdentified || !IsKnown(item.ItemId)) return name;
        var level = item.UpgradeLevel >= 0 ? $"+{item.UpgradeLevel}" : item.UpgradeLevel.ToString();
        return $"{name} {level}";
    }

    /// <summary>A random ring with Pixel Dungeon's level and curse roll (unknown until worn).</summary>
    public static PrototypeInventoryItem RandomRing(System.Random random)
    {
        var item = new PrototypeInventoryItem(Ids[random.Next(Ids.Length)], PrototypeEquipmentSlot.ArtifactOrRingA) { IsIdentified = false };
        var level = 1 + random.Next(3);
        if (random.NextDouble() < 0.3)
        {
            item.UpgradeLevel = -level;
            item.IsCursed = true;
        }
        else item.UpgradeLevel = level;
        return item;
    }

    /// <summary>Total level of this kind of ring worn (the two ring slots).</summary>
    public static int Level(PrototypeInventory inventory, string ringId)
    {
        if (inventory == null) return 0;
        var total = 0;
        for (var slot = 2; slot <= 3; slot++)
        {
            var item = inventory.GetSlot(slot);
            if (item != null && item.ItemId == ringId) total += item.UpgradeLevel;
        }
        return total;
    }

    public static float MissChanceMultiplier(PrototypeInventory inventory) => Mathf.Clamp(1f - 0.25f * Level(inventory, Accuracy), 0f, 2.5f);

    public static float SpeedMultiplier(PrototypeInventory inventory) => Mathf.Clamp(1f + 0.1f * Level(inventory, Haste), 0.5f, 2f);

    public static float NoticeMultiplier(PrototypeInventory inventory) => Mathf.Clamp(1f - 0.15f * Level(inventory, Shadows), 0.3f, 2f);

    public static int StrengthBonus(PrototypeInventory inventory) => Level(inventory, Strength);

    /// <summary>Evasion: true to dodge this hit; `extraDamage` is 1 when a cursed ring makes it land harder.</summary>
    public static bool RollEvasion(PrototypeInventory inventory, out int extraDamage)
    {
        extraDamage = 0;
        var level = Level(inventory, Evasion);
        if (level > 0) return Random.value < 0.06f * level;
        if (level < 0 && Random.value < 0.1f * -level) extraDamage = 1;
        return false;
    }

    /// <summary>Thorns: damage sent back to an enemy that dealt `dealt` to the ranger.</summary>
    public static int ThornsDamage(PrototypeInventory inventory, int dealt) =>
        dealt > 0 && Level(inventory, Thorns) > 0 ? Random.Range(0, dealt + 1) : 0;
}
