using System.Collections.Generic;
using UnityEngine;

/// <summary>Giant Piranha: a relentless hunter that cannot leave the pool it was born in.</summary>
public sealed class PrototypePiranhaEnemy : PrototypeAggressiveEnemy
{
    public override void Initialize(PrototypePlayerMovement targetPlayer, IReadOnlyList<Vector2Int> generatedWalkableCells, int randomSeed,
        IReadOnlyCollection<long> blockedRoomEdges = null) =>
        base.Initialize(targetPlayer, Pool(generatedWalkableCells), randomSeed, blockedRoomEdges);

    /// <summary>The water cells connected to where it is.</summary>
    private List<Vector2Int> Pool(IReadOnlyList<Vector2Int> walkable)
    {
        var start = PrototypeLevelGenerator.WorldToGrid(transform.position);
        var free = new HashSet<Vector2Int>(walkable);
        var pool = new List<Vector2Int> { start };
        free.Remove(start);
        for (var i = 0; i < pool.Count; i++)
            foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var next = pool[i] + step;
                if (PrototypeSewerWater.IsWater(PrototypeLevelGenerator.GridToWorld(next, 0f)) && free.Remove(next)) pool.Add(next);
            }
        return pool;
    }
}
