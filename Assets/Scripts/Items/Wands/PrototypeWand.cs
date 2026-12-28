using System.Collections.Generic;
using UnityEngine;

/// <summary>A kind of wand: its texts, colour, model and what zapping it does. Subclasses: one per wand.</summary>
public abstract class PrototypeWand : PrototypeMagicItem
{
    private static readonly List<PrototypeEnemy> CellBuffer = new();

    /// <summary>The wand's main colour (its tip and its bolt).</summary>
    public abstract Color Color { get; }
    /// <summary>Fires straight ahead from the wand's tip.</summary>
    public abstract void Zap(int level, Vector3 origin, Vector3 direction);
    public abstract void BuildModel(Transform parent);

    // ---------------- Shared by the wands ----------------

    /// <summary>Every living enemy standing in `cell` (the one hit first, so it is always included).</summary>
    protected static List<PrototypeEnemy> EnemiesInCell(Vector2Int cell, PrototypeEnemy first)
    {
        CellBuffer.Clear();
        if (first != null && first.IsAlive) CellBuffer.Add(first);
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
            if (enemy != first && enemy.IsAlive && PrototypeLevelGenerator.WorldToGrid(enemy.transform.position) == cell)
                CellBuffer.Add(enemy);
        return CellBuffer;
    }

    /// <summary>Sparks spread over the whole cell, so the area the wand hit is visible.</summary>
    protected static void CellBurst(Vector2Int cell, Color color)
    {
        var center = PrototypeLevelGenerator.GridToWorld(cell, 0.6f);
        var quarter = PrototypeLevelGenerator.TileSize * 0.3f;
        PrototypeGameFeel.Sparks(center, color, 14);
        foreach (var corner in new[] { new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, -1f) })
            PrototypeGameFeel.Sparks(center + corner * quarter, color, 8);
    }
}

/// <summary>A wand that shoots a flying bolt (PrototypeWandBolt) and does its work where the bolt lands.</summary>
public abstract class PrototypeBoltWand : PrototypeWand
{
    public sealed override void Zap(int level, Vector3 origin, Vector3 direction) => PrototypeWandBolt.Fire(this, level, origin, direction);

    /// <summary>The bolt landed: on `enemy` (or null) at `point`; `lastFree` is the last open spot before it.</summary>
    public abstract void Impact(int level, PrototypeEnemy enemy, Vector3 point, Vector3 lastFree);
    public abstract void BuildBolt(PrototypeWandBolt bolt);
}
