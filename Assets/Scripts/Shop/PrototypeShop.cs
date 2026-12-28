using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The shop room on the first floor of each region after the sewers: a merchant in the middle and
/// seeded wares on plinths around them. Walk up and press Space to buy; talk to the merchant to
/// sell. Entering the room tells the hero what every ware is.
/// </summary>
public sealed class PrototypeShop : MonoBehaviour
{
    // Eight cells around the merchant; rooms are at least 5x5, so they always fit inside.
    private static readonly Vector2Int[] Ring =
    {
        new(-1, 1), new(0, 1), new(1, 1), new(-1, 0), new(1, 0), new(-1, -1), new(0, -1), new(1, -1)
    };

    private readonly List<PrototypeShopWare> wares = new();
    private bool greeted;

    public static PrototypeShop Create(Transform floor, RectInt room, int seed, int floorNumber)
    {
        var center = new Vector2Int(room.xMin + room.width / 2, room.yMin + room.height / 2);
        var root = new GameObject("Shop");
        root.transform.SetParent(floor, false);
        root.transform.position = PrototypeLevelGenerator.GridToWorld(center, 0f);
        var shop = root.AddComponent<PrototypeShop>();

        // The whole room is the greeting area.
        var tile = PrototypeLevelGenerator.TileSize;
        var area = root.AddComponent<BoxCollider>();
        area.isTrigger = true;
        area.center = new Vector3((room.center.x - 0.5f - center.x) * tile, 1.5f, (room.center.y - 0.5f - center.y) * tile);
        area.size = new Vector3(room.width * tile - 1f, 3f, room.height * tile - 1f);

        PrototypeMerchant.Create(root.transform);
        var stock = Stock(new System.Random(seed + 5151), floorNumber);
        for (var i = 0; i < stock.Count && i < Ring.Length; i++)
            shop.wares.Add(PrototypeShopWare.Create(root.transform, PrototypeLevelGenerator.GridToWorld(center + Ring[i], 0f), stock[i],
                PrototypeShopPrices.BuyPrice(stock[i], floorNumber)));
        return shop;
    }

    /// <summary>Always healing, strength, an upgrade and food; the rest varies.</summary>
    private static List<PrototypeInventoryItem> Stock(System.Random random, int floor) => new()
    {
        new PrototypeInventoryItem(PrototypePotions.Healing),
        new PrototypeInventoryItem("scroll_upgrade"),
        PrototypeItemGenerator.RandomPotion(random),
        Inspected(PrototypeItemGenerator.RandomWeapon(random, floor)),
        Inspected(PrototypeItemGenerator.RandomArmor(random, floor)),
        new PrototypeInventoryItem("food"),
        PrototypeItemGenerator.RandomScroll(random),
        Inspected(random.Next(2) == 0 ? PrototypeWands.RandomWand(random) : PrototypeRings.RandomRing(random))
    };

    /// <summary>The merchant sells nothing cursed or unknown.</summary>
    private static PrototypeInventoryItem Inspected(PrototypeInventoryItem item)
    {
        item.IsCursed = false;
        item.IsIdentified = true;
        item.UpgradeLevel = Mathf.Abs(item.UpgradeLevel);
        return item;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (greeted || other.GetComponentInParent<PrototypeGold>() == null) return;
        greeted = true;
        var hero = other.GetComponentInParent<PrototypePlayerMovement>().gameObject;
        foreach (var ware in wares) if (ware != null && ware.gameObject.activeSelf) Explain(hero, ware.Item.ItemId);
        PrototypeGameUI.ShowNotice("\"Welcome! Talk to me to sell.\"", 4f);
    }

    private static void Explain(GameObject hero, string id)
    {
        if (PrototypePotions.IsPotion(id)) hero.GetComponent<PrototypePotions>()?.SetKnown(id);
        else if (PrototypeScrolls.IsScroll(id)) hero.GetComponent<PrototypeScrolls>()?.SetKnown(id);
        else if (PrototypeRings.IsRing(id)) PrototypeRings.SetKnown(id);
    }

    public List<int> SoldIndexes()
    {
        var sold = new List<int>();
        for (var i = 0; i < wares.Count; i++) if (wares[i] == null || wares[i].IsSold) sold.Add(i);
        return sold;
    }

    public void RestoreSold(List<int> sold)
    {
        if (sold == null) return;
        foreach (var index in sold) if (index >= 0 && index < wares.Count) wares[index].MarkSold();
    }
}
