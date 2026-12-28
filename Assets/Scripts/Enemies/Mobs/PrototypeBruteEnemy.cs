using UnityEngine;

/// <summary>Gnoll Brute (and its shielded cousin): goes berserk when nearly dead and hits far harder.</summary>
public sealed class PrototypeBruteEnemy : PrototypeEnemy
{
    [SerializeField, Range(0f, 1f)] private float rageBelowHealth = 0.25f;
    [SerializeField] private float rageDamage = 1.7f;

    private bool enraged;

    protected override int RollAttackDamage() => Mathf.RoundToInt(base.RollAttackDamage() * (enraged ? rageDamage : 1f));

    protected override void OnDamageTaken(int damage)
    {
        if (enraged || !IsAlive || CurrentHealth > MaxHealth * rageBelowHealth) return;
        enraged = true;
        PrototypeFloatingText.Say(transform.position + Vector3.up * 3f, "enraged!", new Color(1f, 0.35f, 0.2f));
        PrototypeGameLog.Add($"The {DisplayName} flies into a rage!");
    }
}
