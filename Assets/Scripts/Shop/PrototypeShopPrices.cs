using UnityEngine;

/// <summary>What things are worth. Buying costs more the deeper the shop is; selling pays half the base value.</summary>
public static class PrototypeShopPrices
{
    public const int SellDivisor = 2;

    /// <summary>Base value of one item.</summary>
    public static int Value(PrototypeInventoryItem item)
    {
        if (item == null) return 0;
        var id = item.ItemId;
        if (id == PrototypePotions.Strength || id == "scroll_upgrade") return 60;
        if (PrototypePotions.IsPotion(id) || PrototypeScrolls.IsScroll(id)) return 20;
        if (id == "food") return 12;
        if (id == PrototypeItemCatalog.Berry) return 4;
        var upgrades = item.IsIdentified ? Mathf.Max(0, item.UpgradeLevel) : 0;
        var worth = 0;
        if (PrototypeWands.IsWand(id) || PrototypeRings.IsRing(id)) worth = 50 + upgrades * 15;
        else if (PrototypeMeleeWeapons.TryGet(id, out var weapon)) worth = 18 * Mathf.Max(1, weapon.Damage) + upgrades * 15;
        else if (PrototypeArmors.TryGet(id, out var armor)) worth = 18 * armor.Tier + upgrades * 15;
        return item.IsCursed && item.IsIdentified ? worth / 2 : worth;
    }

    public static int BuyPrice(PrototypeInventoryItem item, int floor) => Value(item) * (2 + PrototypeRegions.Index(floor));

    public static int SellPrice(PrototypeInventoryItem item) => Value(item) > 0 ? Mathf.Max(1, Value(item) / SellDivisor) : 0;

    public static bool CanSell(PrototypeInventoryItem item) =>
        item != null && PrototypeItemCatalog.CanLeaveInventory(item.ItemId) && SellPrice(item) > 0;
}
