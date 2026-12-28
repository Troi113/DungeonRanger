using UnityEngine;

/// <summary>
/// The run's floor plan: five regions of five floors (each ends in a boss, and every region after
/// the first opens with a shop floor), then one last floor that holds the Amulet. Everything that
/// depends on "which floor is this" asks here instead of comparing floor numbers itself.
/// </summary>
public static class PrototypeRegions
{
    public enum Decor { Sewer, Prison, Cave, City, Hall }

    public readonly struct Region
    {
        public readonly string Name;
        /// <summary>Multiplies the shared stone texture of floors, walls and stairs.</summary>
        public readonly Color Stone;
        public readonly Color Torch;
        public readonly float TorchChance;
        public readonly Decor Props;
        public readonly PrototypeMobs.MobData Boss;
        public readonly string BossSubtitle;

        public Region(string name, Color stone, Color torch, float torchChance, Decor props,
            PrototypeMobs.MobData boss, string bossSubtitle)
        {
            Name = name;
            Stone = stone;
            Torch = torch;
            TorchChance = torchChance;
            Props = props;
            Boss = boss;
            BossSubtitle = bossSubtitle;
        }
    }

    public const int FloorsPerRegion = 5;
    /// <summary>The Amulet's floor: one quiet room, no enemies, no way further down.</summary>
    public const int FinalFloor = 26;

    private static readonly Region[] Regions =
    {
        new("Sewers", new Color(0.78f, 0.86f, 0.78f), new Color(1f, 0.62f, 0.3f), 0.08f, Decor.Sewer,
            PrototypeMobs.Goo, "Adorable. Unstoppable. Mostly slime."),
        new("Prison", new Color(0.72f, 0.76f, 0.9f), new Color(1f, 0.7f, 0.35f), 0.12f, Decor.Prison,
            PrototypeRegionMobs.Turnkey, "He lost the keys. He kept the prisoners."),
        new("Caves", new Color(0.82f, 0.66f, 0.5f), new Color(1f, 0.55f, 0.22f), 0.04f, Decor.Cave,
            PrototypeRegionMobs.OldRumble, "The mountain woke up grumpy."),
        new("Sunken City", new Color(0.95f, 0.86f, 0.66f), new Color(1f, 0.85f, 0.5f), 0.14f, Decor.City,
            PrototypeRegionMobs.BrassMagistrate, "Court is in session. You are guilty."),
        new("Ember Halls", new Color(0.72f, 0.42f, 0.42f), new Color(1f, 0.32f, 0.16f), 0.16f, Decor.Hall,
            PrototypeRegionMobs.Unlit, "It has been waiting in the dark for you.")
    };

    public static int RegionCount => Regions.Length;
    public static System.Collections.Generic.IReadOnlyList<Region> All => Regions;

    /// <summary>Region number 0-4 (the Amulet's floor counts with the last region).</summary>
    public static int Index(int floor) => Mathf.Clamp((floor - 1) / FloorsPerRegion, 0, Regions.Length - 1);

    public static Region Of(int floor) => Regions[Index(floor)];

    /// <summary>1-5 inside its region (6 on the Amulet's floor).</summary>
    public static int FloorInRegion(int floor) => floor - Index(floor) * FloorsPerRegion;

    public static bool IsBossFloor(int floor) => floor < FinalFloor && floor % FloorsPerRegion == 0;

    public static bool IsShopFloor(int floor) => floor > 1 && floor < FinalFloor && floor % FloorsPerRegion == 1;

    public static bool IsFinalFloor(int floor) => floor >= FinalFloor;

    /// <summary>An ordinary floor: enemies, items, chests, traps, hidden doors.</summary>
    public static bool IsRegularFloor(int floor) => !IsBossFloor(floor) && !IsFinalFloor(floor);

    /// <summary>"Prison - Floor 7", for menus and notices.</summary>
    public static string Label(int floor) =>
        IsFinalFloor(floor) ? $"The Last Door - Floor {floor}" : $"{Of(floor).Name} - Floor {floor}";
}
