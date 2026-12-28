using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base of the bosses below the sewers: on top of the chase and melee it goes through a list of
/// telegraphed moves (PrototypeBossMove), faster once it is under half health, and may call for
/// help twice. Each boss is a subclass that says which moves it has and how many it calls.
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
    private Func<Vector3, int, int> summon;
    private int calls;
    private float nextMove = float.PositiveInfinity;

    /// <summary>The moves, in the order they are repeated.</summary>
    protected abstract PrototypeBossMove[] CreateMoves();
    /// <summary>Creatures that answer each call for help (0 = fights alone).</summary>
    protected virtual int SummonsPerCall => 0;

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

    public override void PrepareFight(Func<Vector3, int, int> summonAround) => summon = summonAround;
    public override void Engage() => nextMove = Time.time + firstMoveDelay;

    /// <summary>Calls for help at two thirds and one third of its health.</summary>
    protected override void OnDamageTaken()
    {
        if (SummonsPerCall <= 0 || calls >= 2 || !IsAlive) return;
        if (CurrentHealth * 3 > MaxHealth * (2 - calls)) return;
        calls++;
        if (summon != null && summon(transform.position, SummonsPerCall) > 0) PrototypeGameUI.ShowNotice($"{DisplayName} calls for help!");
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
        nextMove = Time.time + moveInterval * (IsEnraged ? enragedIntervalMultiplier : 1f);
        var move = moves[MovesMade++ % moves.Length];
        PrototypeCombatSounds.EnemyAttack(MobId);
        move.Perform(this, offset, Mathf.Max(1, Mathf.RoundToInt(RollDamage() * boltDamageShare)));
    }
}
