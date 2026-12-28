using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wand of Lightning (instant): (5 + level/2)..(10 + level) to the first creature in line, then arcs to a
/// random creature next to the last one hit for half to full of that damage, again and again;
/// double damage to anyone standing in water (adapted from Pixel Dungeon; original code).
/// </summary>
public sealed class PrototypeLightningWand : PrototypeWand
{
    public override string Id => PrototypeWands.Lightning;
    public override string Name => "Wand of Lightning";
    public override string Description => "Shoots a bolt of lightning straight ahead. It arcs between creatures standing close together, and hurts twice as much in water.";
    public override Color Color => new(0.55f, 0.8f, 1f);
    public override void BuildModel(Transform parent) => PrototypeWandModel.Lightning(parent);

    private const float Range = 40f;

    public override void Zap(int level, Vector3 origin, Vector3 direction)
    {
        var points = new List<Vector3> { origin };
        PrototypeWandBolt.FindHit(origin, direction, Range, out var first, out var end);
        if (first == null)
        {
            points.Add(end);
            PrototypeGameFeel.Sparks(end, Color, 8);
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
                PrototypeGameFeel.Sparks(target.transform.position + Vector3.up, Color, 10);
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
}
