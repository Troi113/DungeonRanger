using UnityEngine;

/// <summary>
/// Yog-Dzewa (demon halls): an old god that cannot move. Its two fists fight for it, and while they
/// live they each halve what hurts it. Every wound it takes spills larvae.
/// </summary>
public sealed class PrototypeYogBoss : PrototypeRegionBoss
{
    [SerializeField] private int mostLarvae = 4;
    [SerializeField] private PrototypeFanMove gaze = new();
    [SerializeField] private PrototypeRingMove scream = new();

    protected override bool CanMove => false;
    public override void Paralyze(float seconds) { }
    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { gaze, scream };

    public override void Engage()
    {
        base.Engage();
        // Already wounded: a loaded game, where whichever fists were left have been restored with the floor.
        if (CurrentHealth < MaxHealth) return;
        CallUpTo(PrototypeRegionMobs.RottingFist.Id, 1);
        CallUpTo(PrototypeRegionMobs.BurningFist.Id, 1);
    }

    protected override int FilterDamage(int damage)
    {
        var fists = Living(PrototypeRegionMobs.RottingFist.Id).Count + Living(PrototypeRegionMobs.BurningFist.Id).Count;
        return Mathf.Max(1, damage >> Mathf.Min(fists, 4));
    }

    protected override void OnDamageTaken(int damage)
    {
        if (IsAlive)
        {
            var larvae = Living(PrototypeRegionMobs.Larva.Id).Count;
            if (larvae < mostLarvae) CallUpTo(PrototypeRegionMobs.Larva.Id, larvae + 1);
            return;
        }
        Dismiss(PrototypeRegionMobs.RottingFist.Id);
        Dismiss(PrototypeRegionMobs.BurningFist.Id);
        Dismiss(PrototypeRegionMobs.Larva.Id);
    }
}
