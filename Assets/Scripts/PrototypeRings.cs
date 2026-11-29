using UnityEngine;

/// <summary>
/// Ring data and effects, adapted from Pixel Dungeon's Ring (original code). Five rings, worn
/// in the two artifact/ring slots. Each has its own look, so its type is always known, but its
/// level (and whether it is cursed) shows only once it is identified: by wearing it for
/// `SecondsToKnow`, or a Scroll of Identify.
/// Generated like PD's Ring.random(): level 1-3, but 30% of the time the level is negative
/// and the ring is cursed (it binds to the finger and hurts instead of helps). The Ring of
/// Thorns is always +1, never cursed, and known on pickup.
/// Effects scale with the total level of that type of ring worn (L):
///   Accuracy: point-blank arrow misses x(1 - 0.25 L).
///   Evasion: L &gt; 0: dodge an enemy's hit with chance 6% x L; L &lt; 0: a hit deals +1 with chance 10% x -L.
///   Haste: move speed x(1 + 0.1 L).
///   Shadows: how close enemies must be to wake, and how far awake ones see you, x(1 - 0.15 L).
///   Thorns: an enemy that hurts you takes 0..that much damage back.
/// </summary>
public static class PrototypeRings
{
    public const string Accuracy = "ring_accuracy";
    public const string Evasion = "ring_evasion";
    public const string Haste = "ring_haste";
    public const string Shadows = "ring_shadows";
    public const string Thorns = "ring_thorns";
    public const float SecondsToKnow = 60f;

    private static readonly string[] Ids = { Accuracy, Evasion, Haste, Shadows, Thorns };

    public static bool IsRing(string itemId) => System.Array.IndexOf(Ids, itemId) >= 0;
    public static int Count => Ids.Length;
    public static string GetId(int index) => Ids[index];

    public static string NameOf(string itemId) => itemId switch
    {
        Accuracy => "Ring of Accuracy",
        Evasion => "Ring of Evasion",
        Haste => "Ring of Haste",
        Shadows => "Ring of Shadows",
        Thorns => "Ring of Thorns",
        _ => "Ring"
    };

    /// <summary>The ring's gem colour.</summary>
    public static Color ColorOf(string itemId) => itemId switch
    {
        Accuracy => new Color(0.9f, 0.12f, 0.15f),
        Evasion => new Color(0.15f, 0.8f, 0.45f),
        Haste => new Color(1f, 0.7f, 0.15f),
        Shadows => new Color(0.45f, 0.2f, 0.7f),
        Thorns => new Color(0.25f, 0.55f, 0.2f),
        _ => Color.white
    };

    public static string Description(string itemId) => itemId switch
    {
        Accuracy => "Steadies your aim: point-blank arrows miss less often.",
        Evasion => "Makes you harder to hit: you sometimes dodge enemy attacks.",
        Haste => "Quickens your step: you move faster.",
        Shadows => "Enemies are less likely to notice you: they must come closer to wake, and see you from less far.",
        Thorns => "An enemy that hurts you is itself wounded by part of the damage it deals.",
        _ => ""
    };

    /// <summary>"Ring of Haste +2", or just the name while its level is unknown.</summary>
    public static string DisplayName(PrototypeInventoryItem item)
    {
        if (!item.IsIdentified) return NameOf(item.ItemId);
        var level = item.UpgradeLevel >= 0 ? $"+{item.UpgradeLevel}" : item.UpgradeLevel.ToString();
        return $"{NameOf(item.ItemId)} {level}";
    }

    /// <summary>A random ring with Pixel Dungeon's level and curse roll.</summary>
    public static PrototypeInventoryItem RandomRing(System.Random random)
    {
        var id = Ids[random.Next(Ids.Length)];
        var item = new PrototypeInventoryItem(id, PrototypeEquipmentSlot.ArtifactOrRingA) { IsIdentified = false };
        if (id == Thorns)
        {
            item.UpgradeLevel = 1;
            item.IsIdentified = true;
            return item;
        }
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
