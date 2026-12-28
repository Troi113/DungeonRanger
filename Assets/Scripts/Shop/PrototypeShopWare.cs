using UnityEngine;

/// <summary>One item for sale on a plinth. Space buys it if the hero has the gold and the room.</summary>
public sealed class PrototypeShopWare : PrototypeInteractable
{
    private const float PlinthHeight = 0.7f;
    private const float ModelSize = 1.5f;

    private int price;
    private Transform display;
    private PrototypeScrolls names;

    public PrototypeInventoryItem Item { get; private set; }
    public bool IsSold { get; private set; }
    public override bool RequiresFacing => false;
    public override string InteractionPrompt => $"Space: Buy {Name} ({price} gold)";
    private string Name => names != null ? names.DisplayName(Item) : Item.ItemId.Replace('_', ' ');

    public static PrototypeShopWare Create(Transform shop, Vector3 position, PrototypeInventoryItem item, int price)
    {
        var stand = new GameObject($"Ware_{item.ItemId}");
        stand.transform.SetParent(shop, false);
        stand.transform.position = position;
        var ware = stand.AddComponent<PrototypeShopWare>();
        ware.Item = item;
        ware.price = price;

        var wood = PrototypeModelPaint.Get(new Color(0.34f, 0.21f, 0.12f));
        var cloth = PrototypeModelPaint.Get(new Color(0.45f, 0.1f, 0.14f));
        PrototypeModelPaint.Part(stand.transform, PrimitiveType.Cube, new Vector3(0f, PlinthHeight * 0.5f, 0f), new Vector3(1.3f, PlinthHeight, 1.3f), wood);
        PrototypeModelPaint.Part(stand.transform, PrimitiveType.Cube, new Vector3(0f, PlinthHeight, 0f), new Vector3(1.5f, 0.1f, 1.5f), cloth);

        ware.display = new GameObject("Display").transform;
        ware.display.SetParent(stand.transform, false);
        ware.display.localPosition = new Vector3(0f, PlinthHeight + 0.2f, 0f);
        if (PrototypeItemVisuals.Create(item.ItemId, ware.display, ModelSize) == null)
        {
            PrototypeItemCatalog.Describe(item.ItemId, out _, out var color);
            PrototypeModelPaint.Part(ware.display, PrimitiveType.Cube, Vector3.up * 0.5f, Vector3.one * 0.9f, PrototypeModelPaint.Get(color));
        }
        PrototypeGlowPulse.Add(stand, null, new Color(1f, 0.85f, 0.5f), 0f, 1.2f, 3.5f, new Vector3(0f, 2f, 0f));
        return ware;
    }

    private void Update()
    {
        if (display != null) display.Rotate(0f, 40f * Time.deltaTime, 0f);
    }

    public override bool CanInteract(PrototypePlayerMovement player)
    {
        if (IsSold || player == null) return false;
        if (names == null) names = player.GetComponent<PrototypeScrolls>();
        return true;
    }

    public override void Interact(PrototypePlayerMovement player)
    {
        if (!CanInteract(player)) return;
        var purse = player.GetComponent<PrototypeGold>();
        var inventory = player.GetComponent<PrototypeInventory>();
        if (purse == null || inventory == null) return;
        if (purse.Amount < price)
        {
            PrototypeGameUI.ShowNotice($"You need {price - purse.Amount} more gold.");
            return;
        }
        var bought = Name;
        if (!inventory.TryAdd(Item))
        {
            PrototypeGameUI.ShowNotice("Your inventory is full!");
            return;
        }
        purse.TrySpend(price);
        PrototypeCombatSounds.Coins();
        PrototypeGameUI.ShowNotice($"Bought {bought} for {price} gold.");
        MarkSold();
    }

    public void MarkSold()
    {
        IsSold = true;
        gameObject.SetActive(false);
    }
}
