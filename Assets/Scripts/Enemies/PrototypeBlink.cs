using System.Collections.Generic;
using UnityEngine;

/// <summary>Stepping through the air: finds a cell in clear view of the hero and moves a creature there in a burst of sparks.</summary>
public static class PrototypeBlink
{
    public static bool TryFindCell(Vector3 heroPosition, IReadOnlyList<Vector2Int> cells, float nearestCells, float farthestCells, out Vector2Int chosen)
    {
        var hero = PrototypeLevelGenerator.WorldToGrid(heroPosition);
        chosen = hero;
        var seen = 0;
        foreach (var cell in cells)
        {
            var distance = (cell - hero).magnitude;
            if (distance < nearestCells || distance > farthestCells || !IsInSight(heroPosition, cell)) continue;
            // Reservoir pick: every fitting cell is equally likely, without building a list.
            if (Random.Range(0, ++seen) == 0) chosen = cell;
        }
        return seen > 0;
    }

    public static void Move(PrototypeEnemy creature, Vector2Int cell, Color color)
    {
        PrototypeGameFeel.Sparks(creature.transform.position, color, 24);
        creature.BlinkTo(PrototypeLevelGenerator.GridToWorld(cell, 0f));
        PrototypeGameFeel.Sparks(creature.transform.position, color, 24);
    }

    private static bool IsInSight(Vector3 heroPosition, Vector2Int cell)
    {
        var from = heroPosition + Vector3.up;
        var offset = PrototypeLevelGenerator.GridToWorld(cell, from.y) - from;
        return !PrototypeSolids.Blocks(from, offset.normalized, offset.magnitude);
    }
}
