using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wand of Flock: level + 2 magic sheep around the landing spot (in front of a creature hit) for
/// level + 3 (+0..2) seconds (adapted from Pixel Dungeon; original code).
/// </summary>
public sealed class PrototypeFlockWand : PrototypeBoltWand
{
    public override string Id => PrototypeWands.Flock;
    public override string Name => "Wand of Flock";
    public override string Description => "Summons a flock of magical sheep where the bolt lands. They block the way until they fade.";
    public override Color Color => new(0.95f, 0.93f, 0.88f);
    public override void BuildModel(Transform parent) => PrototypeWandModel.Flock(parent);

    public override void Impact(int level, PrototypeEnemy enemy, Vector3 point, Vector3 lastFree)
    {
        Summon(level, enemy != null ? lastFree : point);
    }

    public override void BuildBolt(PrototypeWandBolt bolt)
    {
        foreach (var puff in new[] { Vector3.zero, new Vector3(0.18f, 0.1f, 0f), new Vector3(-0.15f, 0.05f, 0.12f), new Vector3(0f, -0.12f, -0.1f) })
            bolt.AddBall("Wool", puff, 0.38f, PrototypeWandBolt.Additive("wool", new Color(1f, 1f, 0.95f, 0.85f)));
        bolt.AddTrail(new Color(1f, 1f, 1f, 0.5f), 0.4f, 0.2f);
    }

    /// <summary>Level + 2 sheep on the free walkable cells nearest the landing spot.</summary>
    private static void Summon(int level, Vector3 at)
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
