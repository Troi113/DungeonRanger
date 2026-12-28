using UnityEngine;

/// <summary>Old Rumble (caves): marked circles of ground erupt, then a ring of bolts.</summary>
public sealed class PrototypeOldRumbleBoss : PrototypeRegionBoss
{
    [SerializeField] private PrototypeSlamMove slam = new();
    [SerializeField] private PrototypeRingMove ring = new();

    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { slam, slam, ring };
}
