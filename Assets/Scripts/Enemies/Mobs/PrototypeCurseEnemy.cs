using UnityEngine;

/// <summary>Curse Personification: slow, throws the hero back with every hit, and knits itself together again.</summary>
public sealed class PrototypeCurseEnemy : PrototypeEnemy
{
    [SerializeField] private float pushDistance = 6f;
    [SerializeField] private float pushSeconds = 0.3f;
    [SerializeField] private float healInterval = 1.5f;

    private float nextHeal;

    protected override void OnHitLanded(int dealt) =>
        Player.ApplyKnockback(Player.transform.position - transform.position, pushDistance, pushSeconds);

    protected override void Update()
    {
        base.Update();
        if (PrototypeGameUI.IsGamePaused || Time.time < nextHeal) return;
        nextHeal = Time.time + healInterval;
        Heal(1);
    }
}
