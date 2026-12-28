using UnityEngine;

/// <summary>The Turnkey (prison): throws a chain that roots you, slams, and calls guards twice.</summary>
public sealed class PrototypeTurnkeyBoss : PrototypeRegionBoss
{
    [SerializeField] private PrototypeChainMove chain = new();
    [SerializeField] private PrototypeSlamMove slam = new();

    protected override int SummonsPerCall => 2;
    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { chain, chain, slam };
}
