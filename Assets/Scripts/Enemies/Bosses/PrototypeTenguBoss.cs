using UnityEngine;

/// <summary>Tengu (prison): throws shuriken, never stays in one place for long, and seeds the floor with poisoned darts.</summary>
public sealed class PrototypeTenguBoss : PrototypeRegionBoss
{
    [SerializeField, Range(0.2f, 1f)] private float pace = 0.55f;
    [SerializeField] private PrototypeFanMove shuriken = new(1, 2, 30f);
    [SerializeField] private PrototypeSnareJumpMove jump = new();

    protected override float MovePace => pace;
    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { shuriken, shuriken, jump, shuriken };
}
