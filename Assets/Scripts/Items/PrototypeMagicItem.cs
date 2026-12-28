/// <summary>
/// Base of the kinds of magic item the game has rules for (wands, potions, scrolls). One shared
/// object per kind; the item in the backpack only stores its Id, so saves are unaffected.
/// </summary>
public abstract class PrototypeMagicItem
{
    public abstract string Id { get; }
    public abstract string Name { get; }
    /// <summary>What it does, once known.</summary>
    public abstract string Description { get; }

    /// <summary>The entry of `kinds` with this id, or null.</summary>
    public static T Find<T>(T[] kinds, string id) where T : PrototypeMagicItem
    {
        foreach (var kind in kinds) if (kind.Id == id) return kind;
        return null;
    }
}
