using UnityEngine;

/// <summary>
/// The ranger's Spirit Bow (item id "ranger_bow", kept for saves). It grows with use: every
/// enemy its arrows hit gives it one experience point (stored in the item's Hits), and at
/// `ExperienceToLevel` it upgrades itself: +1 (the item's UpgradeLevel, shown like any upgrade:
/// "Spirit Bow +2"). Each +1 adds 1 arrow damage.
/// </summary>
public static class PrototypeSpiritBow
{
    public const string ItemId = "ranger_bow";
    public const int MaxLevel = 10;

    /// <summary>Hits needed for the next level: 30, 45, 60, ... (3x the old 10, 15, 20).</summary>
    public static int ExperienceToLevel(int level) => 3 * (10 + 5 * level);

    public static PrototypeInventoryItem Find(PrototypeInventory inventory)
    {
        if (inventory == null) return null;
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var item = inventory.GetSlot(i);
            if (item != null && item.ItemId == ItemId) return item;
        }
        return null;
    }

    public static int Level(PrototypeInventory inventory) => Find(inventory)?.UpgradeLevel ?? 0;

    /// <summary>One arrow hit: one experience point, levelling up when it is full.</summary>
    public static void OnHit(PrototypeInventory inventory, Vector3 position)
    {
        var bow = Find(inventory);
        if (bow == null || bow.UpgradeLevel >= MaxLevel) return;
        bow.Hits++;
        if (bow.Hits < ExperienceToLevel(bow.UpgradeLevel)) return;
        bow.Hits = 0;
        bow.UpgradeLevel++;
        PrototypeGameLog.Add($"Your Spirit Bow upgrades itself to +{bow.UpgradeLevel}! Its arrows deal +{bow.UpgradeLevel} damage.");
        PrototypeGameUI.ShowNotice($"Spirit Bow upgraded to +{bow.UpgradeLevel}!");
        PrototypeGameFeel.Sparks(position + Vector3.up * 1.5f, new Color(0.55f, 0.8f, 1f), 20);
    }
}
