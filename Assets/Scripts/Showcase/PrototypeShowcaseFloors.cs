using UnityEngine;

/// <summary>
/// The Showcase scene's dungeon at a glance (presentation only): one room per floor, built in that
/// region's stone, holding every creature that lives there. A row is a region (Sewers farthest from
/// the camera, Ember Halls nearest), and its last room is the boss floor. One more room holds the
/// creatures that are not tied to a floor. Taken from the game's own tables, so it stays up to date.
/// </summary>
public static class PrototypeShowcaseFloors
{
    private const int PerRow = 4;
    private const int Spacing = 2;
    private const float LabelSize = 0.65f;
    private const int StrayMobFloor = 10; // strays grow with the floor; only their look matters here

    // Behind the other rooms: floors run along X, regions along Z.
    private static readonly RectInt FirstRoom = new(4, 22, PerRow * Spacing + 1, 5);
    private static readonly Vector2Int Step = new(11, 8);
    private static readonly RectInt StraysRoom = new(70, 10, 11, 3);

    public static void Build(Transform parent)
    {
        for (var floor = 1; floor < PrototypeRegions.FinalFloor; floor++)
        {
            PrototypeDungeonDressing.UseRegionOf(floor);
            var cells = RoomOf(floor);
            var room = PrototypeShowcase.Room(parent, cells, $"9 Floor {floor:00} - {PrototypeRegions.Of(floor).Name}, Floor {floor}", 900 + floor);
            if (PrototypeRegions.IsBossFloor(floor)) BuildBossFloor(room, cells, PrototypeRegions.Of(floor).Boss);
            else BuildFloor(room, cells, floor);
        }
        PrototypeDungeonDressing.UseRegionOf(1);
        BuildStrays(PrototypeShowcase.Room(parent, StraysRoom, "9 Any Floor - Strays and Quest Creatures", 999));
    }

    private static RectInt RoomOf(int floor)
    {
        var row = PrototypeRegions.RegionCount - 1 - PrototypeRegions.Index(floor);
        var column = PrototypeRegions.FloorInRegion(floor) - 1;
        return new RectInt(FirstRoom.x + column * Step.x, FirstRoom.y + row * Step.y, FirstRoom.width, FirstRoom.height);
    }

    private static void BuildFloor(Transform room, RectInt cells, int floor)
    {
        var index = 0;
        foreach (var (mob, rare) in PrototypeBestiary.LivingOn(floor))
        {
            var point = PrototypeShowcase.Cell(cells, 1 + index % PerRow * Spacing, cells.height - 2 - index / PerRow * Spacing, 0f);
            PrototypeShowcase.Mob(room, mob, point, LabelSize, rare ? $"{mob.Name}\n(rare)" : mob.Name);
            index++;
        }
    }

    /// <summary>The boss at the back, and whatever it calls up in front of it.</summary>
    private static void BuildBossFloor(Transform room, RectInt cells, PrototypeMobs.MobData boss)
    {
        var place = PrototypeShowcase.Cell(cells, cells.width / 2, cells.height / 2, 0f);
        if (boss.Id == PrototypeMobs.Goo.Id) PrototypeShowcase.Goo(room, place);
        else PrototypeShowcase.Mob(room, boss, place + Vector3.forward * PrototypeLevelGenerator.TileSize, 0.9f);

        var minions = MinionsOf(boss);
        for (var i = 0; i < minions.Length; i++)
            PrototypeShowcase.Mob(room, minions[i], PrototypeShowcase.Cell(cells, 1 + i * 3, 1, 0f), LabelSize);
    }

    private static PrototypeMobs.MobData[] MinionsOf(PrototypeMobs.MobData boss)
    {
        if (boss.Id == PrototypeRegionMobs.DwarfKing.Id) return new[] { PrototypeRegionMobs.Undead };
        if (boss.Id == PrototypeRegionMobs.Yog.Id)
            return new[] { PrototypeRegionMobs.RottingFist, PrototypeRegionMobs.Larva, PrototypeRegionMobs.BurningFist };
        return System.Array.Empty<PrototypeMobs.MobData>();
    }

    private static void BuildStrays(Transform room)
    {
        (PrototypeMobs.MobData mob, string where)[] strays =
        {
            (PrototypeRareMobs.Statue(StrayMobFloor), "any floor from 3"), (PrototypeRareMobs.Piranha(StrayMobFloor), "pools"),
            (PrototypeRareMobs.Wraith(StrayMobFloor), "tombs"), (PrototypeRareMobs.FetidRat, "ghost quest, 2-4"),
            (PrototypeRareMobs.Curse(StrayMobFloor), "ghost quest, 2-4")
        };
        for (var i = 0; i < strays.Length; i++)
            PrototypeShowcase.Mob(room, strays[i].mob, PrototypeShowcase.Cell(StraysRoom, 1 + i * Spacing, 1, 0f), 0.45f,
                $"{strays[i].mob.Name}\n({strays[i].where})");
    }
}
