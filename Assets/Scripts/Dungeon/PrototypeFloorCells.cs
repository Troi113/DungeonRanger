using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds places on a finished floor for things that are added after generation.</summary>
public static class PrototypeFloorCells
{
    private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    /// <summary>
    /// Room cells with nothing on them, away from doorways, walls-only corners excepted. The entrance
    /// room, the shop and the locked treasure room are left out.
    /// </summary>
    public static List<Vector2Int> Free(PrototypeLevelGenerator.Layout layout, Transform floor)
    {
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        var spawn = PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn);
        var exit = PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn);
        var taken = new HashSet<Vector2Int> { spawn, exit };
        foreach (var step in Steps) { taken.Add(spawn + step); taken.Add(exit + step); } // the stairs themselves
        void Avoid<T>() where T : Component
        {
            foreach (var thing in floor.GetComponentsInChildren<T>(true)) taken.Add(PrototypeLevelGenerator.WorldToGrid(thing.transform.position));
        }
        Avoid<PrototypeInteractable>();
        Avoid<PrototypeTrap>();
        Avoid<PrototypeGoldPile>();
        Avoid<PrototypeEnemy>();
        foreach (var door in floor.GetComponentsInChildren<PrototypeDoor>(true)) { taken.Add(door.Cell); taken.Add(door.Cell + door.Direction); }

        var free = new List<Vector2Int>();
        foreach (var room in layout.RoomBounds)
        {
            if (room.Contains(spawn) || (layout.HasShop && room.Equals(layout.ShopRoom)) || (layout.HasTreasureRoom && room.Equals(layout.TreasureRoom))) continue;
            for (var x = room.xMin; x < room.xMax; x++)
            for (var y = room.yMin; y < room.yMax; y++)
            {
                var cell = new Vector2Int(x, y);
                if (walkable.Contains(cell) && taken.Add(cell)) free.Add(cell);
            }
        }
        return free;
    }

    /// <summary>Every connected stretch of water of at least `smallest` cells.</summary>
    public static List<List<Vector2Int>> Pools(PrototypeLevelGenerator.Layout layout, int smallest)
    {
        var water = new HashSet<Vector2Int>();
        foreach (var cell in layout.WalkableCells)
            if (PrototypeSewerWater.IsWater(PrototypeLevelGenerator.GridToWorld(cell, 0f))) water.Add(cell);
        var pools = new List<List<Vector2Int>>();
        foreach (var start in layout.WalkableCells)
        {
            if (!water.Remove(start)) continue;
            var pool = new List<Vector2Int> { start };
            for (var i = 0; i < pool.Count; i++)
                foreach (var step in Steps)
                    if (water.Remove(pool[i] + step)) pool.Add(pool[i] + step);
            if (pool.Count >= smallest) pools.Add(pool);
        }
        return pools;
    }
}
