using System;
using System.Collections.Generic;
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

    public PrototypeFanMove() { }
    public PrototypeFanMove(int bolts, int extraWhenEnraged, float degrees)
    {
        this.bolts = bolts;
        this.extraWhenEnraged = extraWhenEnraged;
        this.degrees = degrees;
    }

    protected override int CountFor(PrototypeRegionBoss boss) => boss.IsEnraged ? bolts + extraWhenEnraged : bolts;
    protected override float AngleOf(int index, int count) => Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, count > 1 ? index / (count - 1f) : 0.5f);
}

/// <summary>Marks the ground under the hero, which erupts a moment later; enraged, three more circles around it.</summary>
[Serializable]
public class PrototypeSlamMove : PrototypeBossMove
{
    [SerializeField] private float radius = 2.6f;
    [SerializeField] private float delay = 0.95f;

    /// <summary>Seconds a hero caught in it is stunned.</summary>
    protected virtual float StunSeconds => 0f;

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
        PrototypeBossSlam.Create(boss, boss.Hero, center, radius, delay, boss.RollDamage(), StunSeconds);
}

/// <summary>Rocks shaken loose from the ceiling: a slam that also stuns.</summary>
[Serializable]
public sealed class PrototypeRockfallMove : PrototypeSlamMove
{
    [SerializeField] private float stunSeconds = 1f;

    protected override float StunSeconds => stunSeconds;
}

/// <summary>Vanishes and steps out of the dark a few cells from the hero.</summary>
[Serializable]
public class PrototypeBlinkMove : PrototypeBossMove
{
    [SerializeField] private float nearestCells = 2f;
    [SerializeField] private float farthestCells = 4f;

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        if (PrototypeBlink.TryFindCell(boss.Hero.transform.position, boss.ArenaCells, nearestCells, farthestCells, out var cell))
            PrototypeBlink.Move(boss, cell, boss.BoltColor);
    }
}

/// <summary>Tengu's jump: also leaves poisoned darts standing around the hero.</summary>
[Serializable]
public sealed class PrototypeSnareJumpMove : PrototypeBlinkMove
{
    [SerializeField] private int snares = 4;
    [SerializeField] private float spreadCells = 3f;

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        base.Perform(boss, toHero, boltDamage);
        var used = new HashSet<Vector2Int>();
        for (var i = 0; i < snares; i++)
            if (PrototypeBlink.TryFindCell(boss.Hero.transform.position, boss.ArenaCells, 1f, spreadCells, out var cell) && used.Add(cell))
                PrototypeDartSnare.Create(boss.transform.parent, cell);
    }
}

/// <summary>Raises the dead around the boss: more of them the closer it is to defeat. With enough standing it slams instead.</summary>
[Serializable]
public sealed class PrototypeRaiseDeadMove : PrototypeBossMove
{
    [SerializeField] private int fewest = 1;
    [SerializeField] private int moreWhenDying = 4;
    [SerializeField] private PrototypeSlamMove otherwise = new();

    public override void Perform(PrototypeRegionBoss boss, Vector3 toHero, int boltDamage)
    {
        var lost = 1f - (float)boss.CurrentHealth / boss.MaxHealth;
        if (boss.CallUpTo(PrototypeRegionMobs.Undead.Id, fewest + Mathf.FloorToInt(lost * moreWhenDying)))
        {
            PrototypeGameFeel.Sparks(boss.transform.position + Vector3.up, boss.BoltColor, 30);
            PrototypeGameUI.ShowNotice($"\"Rise, my subjects!\"");
        }
        else otherwise.Perform(boss, toHero, boltDamage);
    }
}
