using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How heated the fight is, 0 (exploring) to 1 (battle), for the music. It follows danger rather than
/// a headcount: a group brings the battle in at once, a single enemy only if the duel drags on (and
/// then not all the way), and a badly hurt hero always gets the full battle. It stays up for a while
/// after, so it does not flicker.
/// </summary>
[Serializable]
public sealed class PrototypeCombatIntensity
{
    [Tooltip("This many enemies fighting the hero bring the whole battle layer in at once.")]
    [SerializeField, Min(1)] private int fullBattleEnemies = 2;
    [Tooltip("A smaller fight brings it in only after lasting this long...")]
    [SerializeField] private float smallFightSeconds = 4f;
    [Tooltip("...and only this far.")]
    [SerializeField, Range(0f, 1f)] private float smallFightAmount = 0.6f;
    [Tooltip("At or under this share of health any fight counts as a full battle.")]
    [SerializeField, Range(0f, 1f)] private float hurtShare = 0.35f;
    [SerializeField] private float riseSeconds = 1f;
    [Tooltip("How long the battle layer stays up after the fight has thinned out.")]
    [SerializeField] private float holdSeconds = 8f;
    [SerializeField] private float fallSeconds = 6f;

    private float fightSince = float.PositiveInfinity;
    private float holdUntil = float.NegativeInfinity;
    private float target;

    public float Value { get; private set; }

    /// <summary>Looks at who is fighting right now. Call a few times a second.</summary>
    public void Observe(IReadOnlyList<PrototypeEnemy> enemies, PrototypePlayerStats hero)
    {
        var now = Time.unscaledTime;
        var wanted = Wanted(CountFighting(enemies), hero, now);
        if (wanted > 0f && wanted >= target) holdUntil = now + holdSeconds;
        else if (now < holdUntil) return;
        target = wanted;
    }

    /// <summary>Drops straight back to calm (another scene).</summary>
    public void Reset()
    {
        fightSince = float.PositiveInfinity;
        holdUntil = float.NegativeInfinity;
        target = 0f;
        Value = 0f;
    }

    public void Tick(float deltaTime) =>
        Value = Mathf.MoveTowards(Value, target, deltaTime / Mathf.Max(0.01f, target > Value ? riseSeconds : fallSeconds));

    private float Wanted(int fighting, PrototypePlayerStats hero, float now)
    {
        if (fighting == 0)
        {
            fightSince = float.PositiveInfinity;
            return 0f;
        }

        fightSince = Mathf.Min(fightSince, now);
        if (fighting >= fullBattleEnemies) return 1f;
        if (hero != null && hero.CurrentHealth <= hero.MaxHealth * hurtShare) return 1f;
        return now - fightSince >= smallFightSeconds ? smallFightAmount : 0f;
    }

    private static int CountFighting(IReadOnlyList<PrototypeEnemy> enemies)
    {
        if (enemies == null) return 0;
        var count = 0;
        for (var i = 0; i < enemies.Count; i++)
            if (enemies[i] != null && enemies[i].IsFightingHero) count++;
        return count;
    }
}
