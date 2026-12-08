using UnityEngine;

/// <summary>
/// A locked chest opened from the front with a key from the floor's key tally (PrototypeKeys).
/// Regular chests take a regular key; gold chests (in locked treasure rooms) take a gold key and
/// hold a wand. The reward is a full item, so a wand keeps its level and charges.
/// </summary>
public sealed class PrototypeChest : PrototypeInteractable
{
    private static readonly Color GoldTint = new(1f, 0.78f, 0.3f);

    private PrototypeInventoryItem reward;
    private string rewardName;
    private Renderer chestRenderer;
    private PrototypeChestModel model;
    private bool opened;

    public bool IsOpened => opened;
    public bool IsGold { get; private set; }
    private PrototypeKeyType KeyType => IsGold ? PrototypeKeyType.Gold : PrototypeKeyType.Regular;

    /// <summary>Restores a saved opened chest without dropping its reward again.</summary>
    public void RestoreOpened()
    {
        opened = true;
        if (model != null) model.Open(true);
        else if (chestRenderer != null) chestRenderer.material.color = new Color(0.22f, 0.5f, 0.2f);
    }

    public override string InteractionPrompt => opened
        ? "Chest is open"
        : PrototypeKeys.Count(KeyType) > 0
            ? $"Space: Open with a {PrototypeKeys.NameOf(KeyType)}"
            : $"Locked: needs a {PrototypeKeys.NameOf(KeyType)}";

    public override bool CanInteract(PrototypePlayerMovement player) => !opened && player != null;

    public void Initialize(
        Renderer renderer,
        string containedItemId,
        string containedItemName,
        PrototypeEquipmentSlot containedItemSlot,
        Color containedItemColor)
    {
        Initialize(renderer, new PrototypeInventoryItem(containedItemId, containedItemSlot), containedItemName, false);
    }

    public void Initialize(Renderer renderer, PrototypeInventoryItem containedItem, string containedItemName, bool gold)
    {
        chestRenderer = renderer;
        reward = containedItem;
        rewardName = containedItemName;
        IsGold = gold;
        model = PrototypeChestModel.Build(transform, renderer, gold ? GoldTint : Color.white);
        if (!gold) return;
        // A soft golden glow marks the treasure.
        var glow = new GameObject("Gold_Chest_Glow").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = new Vector3(0f, 1.6f, 0.8f);
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.8f, 0.35f);
        glow.range = 5f;
        glow.intensity = 1.2f;
        glow.shadows = LightShadows.None;
    }

    public override void Interact(PrototypePlayerMovement player)
    {
        if (opened || player == null) return;
        if (!PrototypeKeys.TryUse(KeyType))
        {
            PrototypeGameUI.ShowNotice($"This chest needs a {PrototypeKeys.NameOf(KeyType)}.");
            return;
        }

        opened = true;
        PrototypeCombatSounds.ChestOpen();
        PrototypeGameLog.Add($"You unlock the {(IsGold ? "gold chest" : "chest")} with a {PrototypeKeys.NameOf(KeyType)}. Inside: {rewardName}.");
        if (model != null) model.Open(false);
        else if (chestRenderer != null) chestRenderer.material.color = new Color(0.22f, 0.5f, 0.2f);
        PrototypeItemPickup.CreateForItem(transform.parent, transform.position + transform.forward * 1.5f, reward);
    }
}
