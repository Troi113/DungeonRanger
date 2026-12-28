using UnityEngine;

/// <summary>The Unlit (ember halls): blinks around you, fans, slams and rings, and calls the halls' creatures twice.</summary>
public sealed class PrototypeUnlitBoss : PrototypeRegionBoss
{
    [SerializeField] private PrototypeBlinkMove blink = new();
    [SerializeField] private PrototypeFanMove fan = new();
    [SerializeField] private PrototypeSlamMove slam = new();
    [SerializeField] private PrototypeRingMove ring = new();

    protected override int SummonsPerCall => 2;
    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { blink, fan, slam, ring };
}
