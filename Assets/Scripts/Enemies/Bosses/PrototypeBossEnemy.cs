using System;
using UnityEngine;

/// <summary>What all bosses share: they are awake, hunt from the start, are never slowed, and never push the hero.</summary>
public abstract class PrototypeBossEnemy : PrototypeEnemy
{
    public sealed override bool IsBoss => true;
    protected sealed override bool AlwaysHunts => true;
    protected sealed override bool CanBeSlowed => false;

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        WakeUp();
        IgnoreHeroBody();
    }

    /// <summary>`summonAround` calls creatures around a point (the run's summoning rules).</summary>
    public virtual void PrepareFight(Func<Vector3, int, int> summonAround) { }

    /// <summary>The boss intro is over: the fight has started.</summary>
    public virtual void Engage() { }

    /// <summary>Bodies never push each other (that could squeeze the hero through the floor).</summary>
    protected void IgnoreHeroBody()
    {
        if (Player != null && Player.TryGetComponent<CharacterController>(out var hero) && TryGetComponent<Collider>(out var body))
            Physics.IgnoreCollision(hero, body);
    }
}
