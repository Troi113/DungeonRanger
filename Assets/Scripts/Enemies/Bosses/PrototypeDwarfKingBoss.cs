using UnityEngine;

/// <summary>The Brass Magistrate (sunken city): rings and fans of bolts, then a slam.</summary>
public sealed class PrototypeBrassMagistrateBoss : PrototypeRegionBoss
{
    [SerializeField] private PrototypeRingMove ring = new();
    [SerializeField] private PrototypeFanMove fan = new();
    [SerializeField] private PrototypeSlamMove slam = new();

    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { ring, fan, slam };
}
