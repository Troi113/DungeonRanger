using System;
using System.Collections.Generic;

public enum PrototypeKeyType { Regular, Silver, Gold }

/// <summary>
/// The ranger's keys, counted per floor (like Pixel Dungeon, a key only works on the floor it
/// was found on). Keys never go into the inventory: picking one up adds to this tally, which
/// the HUD shows in the bottom left. Regular (grey) keys open regular chests, silver keys open
/// locked treasure rooms, gold keys open gold chests.
/// </summary>
public static class PrototypeKeys
{
    public const string RegularId = "key";
    public const string SilverId = "key_silver";
    public const string GoldId = "key_gold";
    private const int TypeCount = 3;

    private static readonly Dictionary<int, int[]> ByFloor = new();

    /// <summary>The floor whose keys are in use (set when the ranger enters a floor).</summary>
    public static int CurrentFloor { get; set; } = 1;

    public static bool IsKey(string itemId) => itemId == RegularId || itemId == SilverId || itemId == GoldId;

    public static PrototypeKeyType TypeOf(string itemId) =>
        itemId == SilverId ? PrototypeKeyType.Silver : itemId == GoldId ? PrototypeKeyType.Gold : PrototypeKeyType.Regular;

    public static string IdOf(PrototypeKeyType type) => type switch
    {
        PrototypeKeyType.Silver => SilverId,
        PrototypeKeyType.Gold => GoldId,
        _ => RegularId
    };

    public static string NameOf(PrototypeKeyType type) => type switch
    {
        PrototypeKeyType.Silver => "silver key",
        PrototypeKeyType.Gold => "gold key",
        _ => "key"
    };

    public static int Count(PrototypeKeyType type) => Counts(CurrentFloor)[(int)type];

    public static void Add(PrototypeKeyType type) => Counts(CurrentFloor)[(int)type]++;

    /// <summary>Uses up one key of this type on the current floor, if there is one.</summary>
    public static bool TryUse(PrototypeKeyType type)
    {
        var counts = Counts(CurrentFloor);
        if (counts[(int)type] <= 0) return false;
        counts[(int)type]--;
        return true;
    }

    /// <summary>New run: no keys anywhere.</summary>
    public static void Clear() => ByFloor.Clear();

    /// <summary>For saving: the counts on a floor (regular, silver, gold).</summary>
    public static List<int> Save(int floor) => new(Counts(floor));

    public static void Restore(int floor, List<int> counts)
    {
        var target = Counts(floor);
        Array.Clear(target, 0, TypeCount);
        if (counts == null) return;
        for (var i = 0; i < TypeCount && i < counts.Count; i++) target[i] = Math.Max(0, counts[i]);
    }

    private static int[] Counts(int floor)
    {
        if (!ByFloor.TryGetValue(floor, out var counts)) ByFloor[floor] = counts = new int[TypeCount];
        return counts;
    }
}
