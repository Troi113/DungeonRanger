using UnityEngine;

/// <summary>
/// Presentation only: watches the ranger's or an enemy's health and pops a floating "-N" or
/// "+N" (PrototypeFloatingText) above it whenever the value changes. Enemies hidden by the
/// fog of war show nothing.
/// </summary>
public sealed class PrototypeHealthNumbers : MonoBehaviour
{
    [SerializeField] private float heroHeight = 3.6f;
    [SerializeField] private float enemyHeight = 2f;

    private PrototypePlayerStats stats;
    private PrototypeEnemy enemy;
    private int lastHealth = -1;

    private void Awake()
    {
        stats = GetComponent<PrototypePlayerStats>();
        enemy = GetComponent<PrototypeEnemy>();
    }

    private void LateUpdate()
    {
        var health = stats != null ? stats.CurrentHealth : enemy != null ? enemy.CurrentHealth : 0;
        // The first frame only records the value.
        if (lastHealth < 0) { lastHealth = health; return; }
        if (health == lastHealth) return;
        var change = health - lastHealth;
        lastHealth = health;
        if (enemy != null && !enemy.IsVisible) return;
        var position = transform.position + Vector3.up * (stats != null ? heroHeight : enemyHeight);
        if (change < 0) PrototypeFloatingText.Damage(position, -change);
        else PrototypeFloatingText.Heal(position, change);
    }

    private void OnDestroy()
    {
        // An enemy killed by the hit destroys itself before LateUpdate: show its last blow.
        // The enemy component may already count as destroyed here, so compare the reference itself.
        if (ReferenceEquals(enemy, null) || lastHealth <= 0 || enemy.CurrentHealth >= lastHealth || !enemy.IsVisible) return;
        PrototypeFloatingText.Damage(transform.position + Vector3.up * enemyHeight, lastHealth - enemy.CurrentHealth);
    }
}
