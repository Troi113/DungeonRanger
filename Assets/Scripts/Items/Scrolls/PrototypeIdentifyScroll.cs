/// <summary>Reveals what an unknown scroll, potion, ring or piece of equipment is.</summary>
public sealed class PrototypeIdentifyScroll : PrototypeTargetedScroll
{
    public override string Id => "scroll_identify";
    public override string Name => "Scroll of Identify";
    public override string Description => "Choose an unidentified scroll or equipment item to reveal it.";

    public override string ChoosePrompt => "Select an unidentified item.";
    public override string NothingToChoose => "No unidentified item to identify.";

    public override bool CanTarget(PrototypeScrolls reader, PrototypeInventoryItem item) =>
        PrototypeScrolls.IsScroll(item.ItemId) ? !reader.IsKnown(item.ItemId)
        : PrototypePotions.IsPotion(item.ItemId) ? PrototypePotions.Current != null && !PrototypePotions.Current.IsKnown(item.ItemId)
        : PrototypeRings.IsRing(item.ItemId) ? !item.IsIdentified || !PrototypeRings.IsKnown(item.ItemId)
        : item.EquipmentSlot != PrototypeEquipmentSlot.None && !item.IsIdentified;

    public override string ReadOn(PrototypeScrolls reader, PrototypeInventoryItem item)
    {
        if (PrototypeScrolls.IsScroll(item.ItemId)) reader.SetKnown(item.ItemId);
        else if (PrototypePotions.IsPotion(item.ItemId)) PrototypePotions.Current?.SetKnown(item.ItemId);
        else
        {
            // A ring's kind becomes known for the rest of the run, along with this ring's level.
            if (PrototypeRings.IsRing(item.ItemId)) PrototypeRings.SetKnown(item.ItemId);
            item.IsIdentified = true;
        }
        return $"Identified {reader.DisplayName(item)}.";
    }
}
