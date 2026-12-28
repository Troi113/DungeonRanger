using UnityEngine;

/// <summary>Display name and world color for any prototype item id (used for dropped, thrown, and restored items).</summary>
public static class PrototypeItemCatalog
{
    public static void Describe(string itemId, out string name, out Color color)
    {
        if (PrototypeMeleeWeapons.TryGet(itemId, out var weapon))
        {
            name = weapon.Name;
            color = weapon.Color;
            return;
        }

        if (PrototypeArmors.TryGet(itemId, out var armor))
        {
            name = armor.Name;
            color = armor.Color;
            return;
        }

        if (PrototypeScrolls.IsScroll(itemId))
        {
            name = "Scroll";
            color = new Color(0.9f, 0.82f, 0.57f);
            return;
        }

        if (PrototypePotions.IsPotion(itemId))
        {
            // Unidentified potions show only their random color for this run.
            var potions = PrototypePotions.Current;
            name = potions != null ? potions.NameOf(itemId) : "Potion";
            color = potions != null ? potions.TintOf(itemId) : new Color(0.8f, 0.8f, 0.9f);
            return;
        }

        if (PrototypeRings.IsRing(itemId))
        {
            name = PrototypeRings.KnownName(itemId);
            color = PrototypeRings.ColorOf(itemId);
            return;
        }

        if (itemId == "ranger_bow")
        {
            name = "Spirit Bow";
            color = new Color(0.55f, 0.8f, 1f);
            return;
        }

        if (PrototypeWands.IsWand(itemId))
        {
            name = PrototypeWands.NameOf(itemId);
            color = PrototypeWands.ColorOf(itemId);
            return;
        }

        if (PrototypeQuestItems.IsQuestItem(itemId))
        {
            name = PrototypeQuestItems.NameOf(itemId);
            color = PrototypeQuestItems.ColorOf(itemId);
            return;
        }

        switch (itemId)
        {
            case Berry:
                name = "Berry";
                color = new Color(0.75f, 0.15f, 0.45f);
                return;
            case "food":
                name = "Food Ration";
                color = new Color(0.72f, 0.48f, 0.2f);
                return;
            case PrototypeKeys.RegularId:
                name = "Key";
                color = KeyColor(PrototypeKeyType.Regular);
                return;
            case PrototypeKeys.SilverId:
                name = "Silver Key";
                color = KeyColor(PrototypeKeyType.Silver);
                return;
            case PrototypeKeys.GoldId:
                name = "Gold Key";
                color = KeyColor(PrototypeKeyType.Gold);
                return;
            default:
                name = string.IsNullOrEmpty(itemId) ? "Item" : itemId.Replace('_', ' ');
                color = new Color(0.8f, 0.8f, 0.8f);
                return;
        }
    }

    /// <summary>Grey iron for chest keys, bright silver for treasure room keys, gold for gold chest keys.</summary>
    public static Color KeyColor(PrototypeKeyType type) => type switch
    {
        PrototypeKeyType.Silver => new Color(0.86f, 0.89f, 0.95f),
        PrototypeKeyType.Gold => new Color(1f, 0.8f, 0.15f),
        _ => new Color(0.42f, 0.43f, 0.46f)
    };

    /// <summary>Small food from the Nature's Bounty talent: heals 2 and eases hunger.</summary>
    public const string Berry = "berry";

    /// <summary>The ranger's permanent bow cannot leave the inventory.</summary>
    public static bool CanLeaveInventory(string itemId) => itemId != "ranger_bow";
}
