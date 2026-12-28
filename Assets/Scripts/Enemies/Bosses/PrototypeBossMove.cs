using System;
using UnityEngine;

/// <summary>One telegraphed move of a region boss. Bosses combine these; each keeps its own numbers.</summary>
[Serializable]
public abstract class PrototypeBossMove
{
    /// <summary>`toHero` is flat; `boltDamage` is what one bolt of this move deals.</summary>
    public abstract void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage);
}

/// <summary>Base of the moves that shoot several bolts at once.</summary>
[Serializable]
public abstract class PrototypeVolleyMove : PrototypeBossMove
{
    protected abstract int CountFor(PrototypeRegionBoss boss);
    /// <summary>Degrees between the hero's direction and bolt `index`.</summary>
    protected abstract float AngleOf(int index, int count);

    public sealed override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        var count = CountFor(boss);
        for (var i = 0; i < count; i++)
            PrototypeEnemyBolt.Fire(boss, boss.Hero, Quaternion.Euler(0f, AngleOf(i, count), 0f) * toHero, boltDamage, boss.BoltColor);
    }
}

/// <summary>Bolts in every direction.</summary>
[Serializable]
public sealed class PrototypeRingMove : PrototypeVolleyMove
{
    [SerializeField] private int bolts = 12;

    protected override int CountFor(PrototypeRegionBoss boss) => bolts;
    protected override float AngleOf(int index, int count) => index * 360f / count;
}

/// <summary>A spread of bolts toward the hero, wider in number when enraged.</summary>
[Serializable]
public sealed class PrototypeFanMove : PrototypeVolleyMove
{
    [SerializeField] private int bolts = 5;
    [SerializeField] private int extraWhenEnraged = 2;
    [SerializeField] private float degrees = 60f;

    protected override int CountFor(PrototypeRegionBoss boss) => boss.IsEnraged ? bolts + extraWhenEnraged : bolts;
    protected override float AngleOf(int index, int count) => Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, count > 1 ? index / (count - 1f) : 0.5f);
}

/// <summary>One heavy bolt that roots the hero for a moment.</summary>
[Serializable]
public sealed class PrototypeChainMove : PrototypeBossMove
{
    [SerializeField] private float rootSeconds = 1.4f;
    [SerializeField] private float size = 0.7f;

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage) =>
        PrototypeEnemyBolt.Fire(boss, boss.Hero, toHero, boltDamage, boss.BoltColor, rootSeconds, size);
}

/// <summary>Marks the ground under the hero, which erupts a moment later; enraged, three more circles around it.</summary>
[Serializable]
public sealed class PrototypeSlamMove : PrototypeBossMove
{
    [SerializeField] private float radius = 2.6f;
    [SerializeField] private float delay = 0.95f;

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        var center = boss.Hero.transform.position;
        Mark(boss, center);
        if (!boss.IsEnraged) return;
        for (var i = 0; i < 3; i++)
        {
            var angle = (i * 120f + boss.MovesMade * 40f) * Mathf.Deg2Rad;
            Mark(boss, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * 1.9f);
        }
    }

    private void Mark(PrototypeRegionBoss boss, Vector3 center) =>
        PrototypeBossSlam.Create(boss, boss.Hero, center, radius, delay, boss.RollDamage());
}

/// <summary>Vanishes and steps out of the dark a few cells from the hero.</summary>
[Serializable]
public sealed class PrototypeBlinkMove : PrototypeBossMove
{
    [SerializeField] private float nearestCells = 2f;
    [SerializeField] private float farthestCells = 4f;

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        var hero = PrototypeLevelGenerator.WorldToGrid(boss.Hero.transform.position);
        var chosen = hero;
        var seen = 0;
        foreach (var cell in boss.ArenaCells)
        {
            var distance = (cell - hero).magnitude;
            if (distance < nearestCells || distance > farthestCells || !IsInSight(boss, cell)) continue;
            // Reservoir pick: every fitting cell is equally likely, without building a list.
            if (UnityEngine.Random.Range(0, ++seen) == 0) chosen = cell;
        }
        if (seen == 0) return;
        PrototypeGameFeel.Sparks(boss.transform.position, boss.BoltColor, 24);
        boss.BlinkTo(PrototypeLevelGenerator.GridToWorld(chosen, 0f));
        PrototypeGameFeel.Sparks(boss.transform.position, boss.BoltColor, 24);
    }

    private static bool IsInSight(PrototypeRegionBoss boss, Vector2Int cell)
    {
        var from = boss.Hero.transform.position + Vector3.up;
        var offset = PrototypeLevelGenerator.GridToWorld(cell, from.y) - from;
        return !PrototypeSolids.Blocks(from, offset.normalized, offset.magnitude);
    }
}
