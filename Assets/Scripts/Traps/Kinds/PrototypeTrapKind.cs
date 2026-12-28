using UnityEngine;

/// <summary>
/// What one kind of trap says, looks like and does. PrototypeTrap handles hiding, revealing and
/// being stepped on; the kind handles the rest. One shared object per kind.
/// </summary>
public abstract class PrototypeTrapKind
{
    // Same order as PrototypeTrapType.
    private static readonly PrototypeTrapKind[] Kinds =
    {
        new PrototypeToxicGasTrap(), new PrototypeFireTrap(), new PrototypeParalyticGasTrap(), new PrototypePoisonDartTrap(),
        new PrototypeAlarmTrap(), new PrototypeLightningTrap(), new PrototypeGrippingTrap(), new PrototypeSummoningTrap()
    };

    public static PrototypeTrapKind Of(PrototypeTrapType type) => Kinds[(int)type];

    /// <summary>What happens to someone stepping on it, for the log.</summary>
    public abstract string Effect { get; }
    /// <summary>Big battlefield text as it goes off ("ALARM!").</summary>
    public abstract string Shout { get; }
    public abstract Color ShoutColor { get; }
    public abstract Color RuneColor { get; }

    /// <summary>The hero stepped on it.</summary>
    public abstract void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses);
    /// <summary>A thrown item set it off: only what does not need the hero standing on it.</summary>
    public virtual void SpringByItem(PrototypeTrap trap) { }
    /// <summary>Extra presentation when it goes off.</summary>
    public virtual void Animate(Vector3 position) { }

    protected static int CurrentFloor => Object.FindAnyObjectByType<PrototypeDungeonRun>()?.Floor ?? 1;
}

/// <summary>A trap that releases a spreading blob (gas, fire, electricity) on its cell.</summary>
public abstract class PrototypeBlobTrap : PrototypeTrapKind
{
    protected abstract void Release(PrototypeBlobs blobs, Vector3 position);
    /// <summary>The effect on the hero where there is no blob grid (test scenes).</summary>
    protected abstract void HitDirectly(PrototypePlayerStats hero, PrototypeStatusEffects statuses);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses)
    {
        if (!TryRelease(trap)) HitDirectly(hero, statuses);
    }

    public sealed override void SpringByItem(PrototypeTrap trap) => TryRelease(trap);

    protected bool TryRelease(PrototypeTrap trap)
    {
        if (PrototypeBlobs.Active == null) return false;
        Release(PrototypeBlobs.Active, trap.transform.position);
        return true;
    }
}
