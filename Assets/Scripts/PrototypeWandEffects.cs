using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What each wand does when its bolt lands, adapted from Pixel Dungeon's wands (original code;
/// turns become seconds, cells become this game's 4-unit grid cells):
///   Firebolt: 1..(8 + level^2) damage to every creature in the grid cell it lands in, and fire on that cell.
///   Lightning (instant): (5 + level/2)..(10 + level) to the first creature in line, then arcs to a
///     random creature next to the last one hit for half to full of that damage, again and again;
///     double damage to anyone standing in water.
///   Poison: poisons every creature in the cell it lands in for 5 + level seconds (1 damage per second),
///     and bursts into a toxic gas cloud like a toxic gas trap, whether it hits a creature or a wall.
///   Flock: level + 2 magic sheep around the landing spot (in front of a creature hit) for
///     level + 3 (+0..2) seconds.
/// </summary>
public static class PrototypeWandEffects
{
    private const float LightningRange = 40f;
    // Same cloud as a toxic gas trap (PrototypeTrap.SeedBlob).
    private const int ToxicCloudBase = 300;
    private const int ToxicCloudPerFloor = 20;

    public static void Impact(string wandId, int level, PrototypeEnemy enemy, Vector3 point, Vector3 lastFree)
    {
        switch (wandId)
        {
            case PrototypeWands.Firebolt:
            {
                // The blast fills the whole grid cell (block) it lands in: every creature there is hit.
                var fireAt = enemy != null ? enemy.transform.position : lastFree;
                var cell = PrototypeLevelGenerator.WorldToGrid(fireAt);
                foreach (var target in EnemiesInCell(cell, enemy))
                {
                    var damage = Random.Range(1, 8 + level * level + 1);
                    PrototypeGameLog.Add($"The firebolt burns the {target.DisplayName} for {damage}.");
                    target.TakeDamage(damage);
                }
                PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.Fire, fireAt, 4);
                CellBurst(cell, new Color(1f, 0.55f, 0.15f));
                break;
            }
            case PrototypeWands.Poison:
            {
                var gasAt = enemy != null ? enemy.transform.position : lastFree;
                var cell = PrototypeLevelGenerator.WorldToGrid(gasAt);
                var poisoned = 0;
                foreach (var target in EnemiesInCell(cell, enemy))
                {
                    PrototypeEnemyPoison.Apply(target, 5 + level);
                    PrototypeGameLog.Add($"The {target.DisplayName} is poisoned.");
                    poisoned++;
                }
                // The glob bursts into a toxic cloud the size of a toxic gas trap's, on an enemy or a wall alike.
                var floor = Object.FindAnyObjectByType<PrototypeDungeonRun>()?.Floor ?? 1;
                PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.ToxicGas, gasAt, ToxicCloudBase + ToxicCloudPerFloor * floor);
                PrototypeGameLog.Add(poisoned > 0 ? "The venom bursts into a cloud of toxic gas!" : "The glob bursts into a cloud of toxic gas!");
                CellBurst(cell, new Color(0.45f, 0.95f, 0.2f));
                break;
            }
            case PrototypeWands.Flock:
                Flock(level, enemy != null ? lastFree : point);
                break;
        }
    }

    private static readonly List<PrototypeEnemy> CellBuffer = new();

    /// <summary>Every living enemy standing in `cell` (the one hit first, so it is always included).</summary>
    private static List<PrototypeEnemy> EnemiesInCell(Vector2Int cell, PrototypeEnemy first)
    {
        CellBuffer.Clear();
        if (first != null && first.IsAlive) CellBuffer.Add(first);
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
            if (enemy != first && enemy.IsAlive && PrototypeLevelGenerator.WorldToGrid(enemy.transform.position) == cell)
                CellBuffer.Add(enemy);
        return CellBuffer;
    }

    /// <summary>Sparks spread over the whole cell, so the area the wand hit is visible.</summary>
    private static void CellBurst(Vector2Int cell, Color color)
    {
        var center = PrototypeLevelGenerator.GridToWorld(cell, 0.6f);
        var quarter = PrototypeLevelGenerator.TileSize * 0.3f;
        PrototypeGameFeel.Sparks(center, color, 14);
        foreach (var corner in new[] { new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, -1f) })
            PrototypeGameFeel.Sparks(center + corner * quarter, color, 8);
    }

    /// <summary>Lightning is instant: find the first creature in line, hit it and arc onward, and draw the bolts.</summary>
    public static void Lightning(int level, Vector3 origin, Vector3 direction)
    {
        var points = new List<Vector3> { origin };
        PrototypeWandBolt.FindHit(origin, direction, LightningRange, out var first, out var end);
        if (first == null)
        {
            points.Add(end);
            PrototypeGameFeel.Sparks(end, PrototypeWands.ColorOf(PrototypeWands.Lightning), 8);
        }
        else
        {
            var affected = new HashSet<PrototypeEnemy>();
            var damage = Random.Range(5 + level / 2, 10 + level + 1);
            var target = first;
            while (target != null && damage >= 1)
            {
                affected.Add(target);
                var inWater = PrototypeSewerWater.IsWater(target.transform.position);
                var dealt = inWater ? damage * 2 : damage;
                target.TakeDamage(dealt);
                PrototypeGameLog.Add($"Lightning strikes the {target.DisplayName} for {dealt}.");
                points.Add(target.transform.position + Vector3.up * 0.8f);
                PrototypeGameFeel.Sparks(target.transform.position + Vector3.up, PrototypeWands.ColorOf(PrototypeWands.Lightning), 10);
                target = NextArcTarget(target, affected);
                damage = Random.Range(damage / 2, damage + 1);
            }
            PrototypeGameFeel.Shake(0.2f, 0.2f);
        }
        PrototypeLightningArc.Draw(points);
    }

    /// <summary>A random living creature in the 8 cells around this one, not hit yet.</summary>
    private static PrototypeEnemy NextArcTarget(PrototypeEnemy from, HashSet<PrototypeEnemy> affected)
    {
        var center = PrototypeLevelGenerator.WorldToGrid(from.transform.position);
        var options = new List<PrototypeEnemy>();
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive || affected.Contains(enemy)) continue;
            var cell = PrototypeLevelGenerator.WorldToGrid(enemy.transform.position);
            if (Mathf.Abs(cell.x - center.x) <= 1 && Mathf.Abs(cell.y - center.y) <= 1) options.Add(enemy);
        }
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }

    /// <summary>Level + 2 sheep on the free walkable cells nearest the landing spot.</summary>
    private static void Flock(int level, Vector3 at)
    {
        var fog = Object.FindAnyObjectByType<PrototypeFogOfWar>();
        var walkable = fog != null ? fog.WalkableCells : null;
        var parent = fog != null ? fog.transform : null;
        var start = PrototypeLevelGenerator.WorldToGrid(at);
        var count = level + 2;
        var lifespan = level + 3f;
        var taken = new HashSet<Vector2Int>();
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
            if (enemy.IsAlive) taken.Add(PrototypeLevelGenerator.WorldToGrid(enemy.transform.position));
        var player = Object.FindAnyObjectByType<PrototypePlayerMovement>();
        if (player != null) taken.Add(PrototypeLevelGenerator.WorldToGrid(player.transform.position));

        // Breadth-first from the landing cell, like PD's distance map.
        var frontier = new Queue<Vector2Int>();
        var seen = new HashSet<Vector2Int> { start };
        frontier.Enqueue(start);
        var placed = 0;
        while (frontier.Count > 0 && placed < count)
        {
            var cell = frontier.Dequeue();
            var free = walkable == null || ContainsCell(walkable, cell);
            if (!free) continue;
            if (!taken.Contains(cell) && !PrototypeSheep.IsOccupied(cell))
            {
                PrototypeSheep.Spawn(parent, cell, lifespan + Random.Range(0f, 2f));
                placed++;
            }
            foreach (var next in new[] { cell + Vector2Int.right, cell + Vector2Int.left, cell + Vector2Int.up, cell + Vector2Int.down })
                if (seen.Add(next) && (next - start).sqrMagnitude <= count * count) frontier.Enqueue(next);
        }
        if (placed > 0) PrototypeGameLog.Add(placed == 1 ? "A magic sheep appears." : $"A flock of {placed} magic sheep appears.");
    }

    private static bool ContainsCell(IReadOnlyCollection<Vector2Int> cells, Vector2Int cell) =>
        cells is HashSet<Vector2Int> set ? set.Contains(cell) : System.Linq.Enumerable.Contains(cells, cell);
}
