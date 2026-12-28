using UnityEngine;

/// <summary>
/// Wand data, adapted from Pixel Dungeon's Wand (original code): four wands (Firebolt,
/// Lightning, Poison, Flock), each zapped straight ahead with L. A wand starts with
/// 2 + level charges (at most 9) and regains one every `RechargeSeconds`; with none left it
/// fizzles. Generated like PD's Wand.random(): half the time +1, and of those 15% +2.
/// Wands only come from gold chests, are never cursed, and each has its own look, so they are
/// always identified. A wand is equipped in the wand slot to zap it with L, and takes
/// Scrolls of Upgrade (+1 level, +1 max charge, one charge restored).
/// </summary>
public static class PrototypeWands
{
    public const string Firebolt = "wand_firebolt";
    public const string Lightning = "wand_lightning";
    public const string Poison = "wand_poison";
    public const string Flock = "wand_flock";
    public const float RechargeSeconds = 30f;
    public const float ZapCooldown = 3f; // was 1

    // The order is what seeded generation picks from: add new wands at the end.
    private static readonly PrototypeWand[] Kinds =
    {
        new PrototypeFireboltWand(), new PrototypeLightningWand(), new PrototypePoisonWand(), new PrototypeFlockWand()
    };

    public static bool IsWand(string itemId) => Of(itemId) != null;
    /// <summary>The kind of wand, or null.</summary>
    public static PrototypeWand Of(string itemId) => PrototypeMagicItem.Find(Kinds, itemId);

    public static int Count => Kinds.Length;
    public static string GetId(int index) => Kinds[index].Id;

    public static string NameOf(string itemId) => Of(itemId)?.Name ?? "Wand";
    public static Color ColorOf(string itemId) => Of(itemId)?.Color ?? Color.white;
    public static string Description(string itemId) => Of(itemId)?.Description ?? "";

    public static int MaxCharges(PrototypeInventoryItem item) => Mathf.Min(2 + Mathf.Max(0, item.UpgradeLevel), 9);

    /// <summary>A random wand with Pixel Dungeon's level roll, fully charged.</summary>
    public static PrototypeInventoryItem RandomWand(System.Random random)
    {
        // Wands are never cursed: identified items never roll a curse when equipped.
        var item = new PrototypeInventoryItem(GetId(random.Next(Count)), PrototypeInventory.WandSlot) { IsCursed = false, IsIdentified = true };
        if (random.NextDouble() < 0.5)
        {
            item.UpgradeLevel++;
            if (random.NextDouble() < 0.15) item.UpgradeLevel++;
        }
        item.Charges = MaxCharges(item);
        return item;
    }

    /// <summary>"Wand of Firebolt +1 (2/3)".</summary>
    public static string DisplayName(PrototypeInventoryItem item)
    {
        var level = item.UpgradeLevel > 0 ? $" +{item.UpgradeLevel}" : "";
        return $"{NameOf(item.ItemId)}{level} ({item.Charges}/{MaxCharges(item)})";
    }
}
