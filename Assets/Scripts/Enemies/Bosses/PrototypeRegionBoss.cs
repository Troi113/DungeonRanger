using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base of the bosses below the sewers: on top of the chase and melee it goes through a list of
/// telegraphed moves (PrototypeBossMove), faster once it is under half health. Each boss is a
/// subclass that says which moves it has and adds what only it can do.
/// Every slam and bolt can be avoided by moving or tumbling.
/// </summary>
public abstract class PrototypeRegionBoss : PrototypeBossEnemy
{
    [SerializeField] private float reach = 3.6f;
    [SerializeField] private float firstMoveDelay = 2f;
    [SerializeField] private float moveInterval = 3.4f;
    [SerializeField, Range(0.2f, 1f)] private float enragedIntervalMultiplier = 0.65f;
    [SerializeField] private float rangeCells = 9f;
    [SerializeField, Range(0f, 1f)] private float boltDamageShare = 0.6f;

    private PrototypeBossMove[] moves;
    private float nextMove = float.PositiveInfinity;

    /// <summary>The moves, in the order they are repeated.</summary>
    protected abstract PrototypeBossMove[] CreateMoves();
    /// <summary>Below 1 for a boss that acts more often.</summary>
    protected virtual float MovePace => 1f;

    // What a move may ask of its boss.
    public bool IsEnraged => CurrentHealth * 2 <= MaxHealth;
    public int MovesMade { get; private set; }
    public Color BoltColor => Mob.BoltColor;
    public PrototypePlayerMovement Hero => Player;
    public IReadOnlyList<Vector2Int> ArenaCells => WalkableCells;
    public int RollDamage() => RollAttackDamage();

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        SetAttackReach(reach);
        moves = CreateMoves();
    }

    /// <summary>True from the end of its intro on.</summary>
    protected bool IsFighting => !float.IsPositiveInfinity(nextMove);
    public override void Engage() => nextMove = Time.time + firstMoveDelay;

    /// <summary>Living creatures of this kind on the boss's floor (asked when it is hit or acts, not every frame).</summary>
    protected List<PrototypeEnemy> Living(string mobId)
    {
        var found = new List<PrototypeEnemy>();
        foreach (var enemy in transform.parent.GetComponentsInChildren<PrototypeEnemy>())
            if (enemy.IsAlive && enemy.MobId == mobId) found.Add(enemy);
        return found;
    }

    /// <summary>What the boss called up dies with it.</summary>
    protected void Dismiss(string mobId)
    {
        foreach (var minion in Living(mobId)) minion.TakeDamage(minion.CurrentHealth * 4, false, true);
    }

    /// <summary>Raises creatures around the boss until `limit` of them live; false when there are enough already.</summary>
    public bool CallUpTo(string mobId, int limit)
    {
        var missing = limit - Living(mobId).Count;
        return missing > 0 && Summon(mobId, transform.position, missing).Count > 0;
    }

    protected override void Update()
    {
        base.Update();
        if (PrototypeGameUI.IsGamePaused || Player == null || !IsAlive || Time.time < nextMove) return;
        var offset = Player.transform.position - transform.position;
        offset.y = 0f;
        var range = rangeCells * PrototypeLevelGenerator.TileSize;
        // Waits (without losing its turn) until the hero is close and in sight.
        if (offset.sqrMagnitude > range * range || !CanSeePlayer()) return;
        nextMove = Time.time + moveInterval * MovePace * (IsEnraged ? enragedIntervalMultiplier : 1f);
        var move = moves[MovesMade++ % moves.Length];
        PrototypeCombatSounds.EnemyAttack(MobId);
        move.Perform(this, offset, Mathf.Max(1, Mathf.RoundToInt(RollDamage() * boltDamageShare)));
    }
}
