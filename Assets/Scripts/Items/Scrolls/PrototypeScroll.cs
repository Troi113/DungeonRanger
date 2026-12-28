/// <summary>A kind of scroll: read at once (PrototypeInstantScroll) or on an item (PrototypeTargetedScroll).</summary>
public abstract class PrototypeScroll : PrototypeMagicItem
{
}

/// <summary>A scroll that works as soon as it is read.</summary>
public abstract class PrototypeInstantScroll : PrototypeScroll
{
    /// <summary>Works its effect; false (with the reason) when it cannot, and the scroll is kept.</summary>
    public abstract bool Read(PrototypeScrolls reader, out string message);
}

/// <summary>A scroll read on a chosen item from the backpack.</summary>
public abstract class PrototypeTargetedScroll : PrototypeScroll
{
    public abstract string ChoosePrompt { get; }
    public abstract string NothingToChoose { get; }
    public abstract bool CanTarget(PrototypeScrolls reader, PrototypeInventoryItem item);
    /// <summary>Works its effect on the item and returns a message.</summary>
    public abstract string ReadOn(PrototypeScrolls reader, PrototypeInventoryItem item);
}
