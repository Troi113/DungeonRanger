using UnityEngine;

/// <summary>King of Dwarves (city): raises his dead subjects again and again, and brings his hammer down between the calls.</summary>
public sealed class PrototypeDwarfKingBoss : PrototypeRegionBoss
{
    [SerializeField] private PrototypeRaiseDeadMove raiseDead = new();
    [SerializeField] private PrototypeSlamMove slam = new();

    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { raiseDead, slam, slam };

    /// <summary>His subjects fall with him.</summary>
    protected override void OnDamageTaken(int damage)
    {
        if (!IsAlive) Dismiss(PrototypeRegionMobs.Undead.Id);
    }
}
