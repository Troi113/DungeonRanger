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

    private static readonly string[] Ids = { Firebolt, Lightning, Poison, Flock };

    public static bool IsWand(string itemId) => System.Array.IndexOf(Ids, itemId) >= 0;

    public static int Count => Ids.Length;
    public static string GetId(int index) => Ids[index];

    public static string NameOf(string itemId) => itemId switch
    {
        Firebolt => "Wand of Firebolt",
        Lightning => "Wand of Lightning",
        Poison => "Wand of Poison",
        Flock => "Wand of Flock",
        _ => "Wand"
    };

    /// <summary>The wand's main colour (its tip and its bolt).</summary>
    public static Color ColorOf(string itemId) => itemId switch
    {
        Firebolt => new Color(1f, 0.45f, 0.1f),
        Lightning => new Color(0.55f, 0.8f, 1f),
        Poison => new Color(0.45f, 0.85f, 0.2f),
        Flock => new Color(0.95f, 0.93f, 0.88f),
        _ => Color.white
    };

    public static string Description(string itemId) => itemId switch
    {
        Firebolt => "Shoots a ball of magical fire straight ahead. It burns the first creature it hits and sets the ground there alight.",
        Lightning => "Shoots a bolt of lightning straight ahead. It arcs between creatures standing close together, and hurts twice as much in water.",
        Poison => "Shoots a glob of venom straight ahead. It poisons the creature it hits and bursts into a cloud of toxic gas wherever it lands. Keep your distance.",
        Flock => "Summons a flock of magical sheep where the bolt lands. They block the way until they fade.",
        _ => ""
    };

    public static int MaxCharges(PrototypeInventoryItem item) => Mathf.Min(2 + Mathf.Max(0, item.UpgradeLevel), 9);

    /// <summary>A random wand with Pixel Dungeon's level roll, fully charged.</summary>
    public static PrototypeInventoryItem RandomWand(System.Random random)
    {
        // Wands are never cursed: identified items never roll a curse when equipped.
        var item = new PrototypeInventoryItem(Ids[random.Next(Ids.Length)], PrototypeInventory.WandSlot) { IsCursed = false, IsIdentified = true };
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
