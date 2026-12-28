using UnityEngine;

/// <summary>The shopkeeper: a small hooded trader with a huge pack. Space opens the sell panel.</summary>
public sealed class PrototypeMerchant : PrototypeNpc
{
    public override string DisplayName => "the merchant";
    public override string ModelName => "merchant";
    public override string InteractionPrompt => "Space: Sell to the merchant";

    public override void Interact(PrototypePlayerMovement player) => PrototypeShopPanel.Open(player.gameObject);

    public static void Create(Transform shop) => Place<PrototypeMerchant>(shop, shop.position).ShowModel();
}
