using UnityEngine;

/// <summary>
/// Poison on an enemy (Wand of Poison): 1 damage every second until it wears off, with a few
/// green bubbles rising from the enemy. A new dose keeps the longer of the two durations.
/// </summary>
public sealed class PrototypeEnemyPoison : MonoBehaviour
{
    [SerializeField] private float tickSeconds = 1f;
    private static readonly Color Bubble = new(0.45f, 0.9f, 0.25f);

    private PrototypeEnemy enemy;
    private float remaining;
    private float nextTick;

    public static void Apply(PrototypeEnemy target, float seconds)
    {
        if (target == null || !target.IsAlive) return;
        var poison = target.GetComponent<PrototypeEnemyPoison>() ?? target.gameObject.AddComponent<PrototypeEnemyPoison>();
        poison.enemy = target;
        if (poison.remaining <= 0f) poison.nextTick = Time.time + poison.tickSeconds;
        poison.remaining = Mathf.Max(poison.remaining, seconds);
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused || remaining <= 0f) return;
        if (enemy == null || !enemy.IsAlive) { remaining = 0f; return; }
        remaining -= Time.deltaTime;
        if (Time.time < nextTick) return;
        nextTick = Time.time + tickSeconds;
        PrototypeGameFeel.Sparks(enemy.transform.position + Vector3.up * 0.8f, Bubble, 4);
        enemy.TakeDamage(1);
    }
}
