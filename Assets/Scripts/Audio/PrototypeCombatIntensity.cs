using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How heated the fight is, 0 (exploring) to 1 (battle), for the music. It rises while more than
/// a few enemies fight the hero at once, and stays up a moment after so it does not flicker.
/// </summary>
[Serializable]
public sealed class PrototypeCombatIntensity
{
    [Tooltip("The battle layer comes in once MORE than this many enemies are fighting the hero.")]
    [SerializeField] private int calmUpToEnemies = 3;
    [SerializeField] private float riseSeconds = 1.5f;
    [Tooltip("How long the battle layer stays up after the fight has thinned out.")]
    [SerializeField] private float holdSeconds = 4f;
    [SerializeField] private float fallSeconds = 6f;

    private float holdUntil = float.NegativeInfinity;

    public float Value { get; private set; }

    /// <summary>Looks at who is fighting right now. Call a few times a second.</summary>
    public void Observe(IReadOnlyList<PrototypeEnemy> enemies)
    {
        if (CountFighting(enemies) > calmUpToEnemies) holdUntil = Time.unscaledTime + holdSeconds;
    }

    /// <summary>Drops straight back to calm (another scene).</summary>
    public void Reset()
    {
        holdUntil = float.NegativeInfinity;
        Value = 0f;
    }

    public void Tick(float deltaTime)
    {
        var battle = Time.unscaledTime < holdUntil;
        Value = Mathf.MoveTowards(Value, battle ? 1f : 0f, deltaTime / Mathf.Max(0.01f, battle ? riseSeconds : fallSeconds));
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
