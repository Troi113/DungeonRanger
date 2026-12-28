using UnityEngine;

/// <summary>+1 to a melee weapon, armor, ring or wand; also lifts its curse and identifies it.</summary>
public sealed class PrototypeUpgradeScroll : PrototypeTargetedScroll
{
    public override string Id => "scroll_upgrade";
    public override string Name => "Scroll of Upgrade";
    public override string Description => "Choose a melee weapon, armor or ring to improve it and remove its curse.";

    public override string ChoosePrompt => "Select a melee weapon, armor or ring to upgrade.";
    public override string NothingToChoose => "No melee weapon, armor or ring to upgrade.";

    public override bool CanTarget(PrototypeScrolls reader, PrototypeInventoryItem item) =>
        (item.EquipmentSlot == PrototypeEquipmentSlot.Weapon && PrototypeMeleeWeapons.TryGet(item.ItemId, out _)) ||
        (item.EquipmentSlot == PrototypeEquipmentSlot.Armor && PrototypeArmors.TryGet(item.ItemId, out _)) ||
        PrototypeRings.IsRing(item.ItemId) || PrototypeWands.IsWand(item.ItemId);

    public override string ReadOn(PrototypeScrolls reader, PrototypeInventoryItem item)
    {
        item.UpgradeLevel++;
        // An upgraded wand also gains a charge (its maximum went up by one).
        if (PrototypeWands.IsWand(item.ItemId)) item.Charges = Mathf.Min(item.Charges + 1, PrototypeWands.MaxCharges(item));
        item.IsCursed = false;
        item.IsIdentified = true;
        return $"Upgraded {reader.DisplayName(item)}.";
    }
}
