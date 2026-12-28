/// <summary>Lifts the curse of everything carried and worn.</summary>
public sealed class PrototypeRemoveCurseScroll : PrototypeInstantScroll
{
    public override string Id => "scroll_remove_curse";
    public override string Name => "Scroll of Remove Curse";
    public override string Description => "Removes curses from carried and equipped items.";

    public override bool Read(PrototypeScrolls reader, out string message)
    {
        for (var i = 0; i < reader.Inventory.Capacity; i++)
        {
            var item = reader.Inventory.GetSlot(i);
            if (item != null) item.IsCursed = false;
        }
        message = "Your equipment and backpack are cleansed.";
        return true;
    }
}
