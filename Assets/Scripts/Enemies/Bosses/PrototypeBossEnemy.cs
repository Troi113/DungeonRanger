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

    /// <summary>Bosses shrug off half of any gas.</summary>
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? damage / 2 : damage;

    /// <summary>The boss intro is over: the fight has started.</summary>
    public virtual void Engage() { }

    /// <summary>Bodies never push each other (that could squeeze the hero through the floor).</summary>
    protected void IgnoreHeroBody()
    {
        if (Player != null && Player.TryGetComponent<CharacterController>(out var hero) && TryGetComponent<Collider>(out var body))
            Physics.IgnoreCollision(hero, body);
    }
}
