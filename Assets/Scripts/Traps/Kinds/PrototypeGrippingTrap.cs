using UnityEngine;

/// <summary>Holds the hero in place for 5 seconds.</summary>
public sealed class PrototypeGrippingTrap : PrototypeTrapKind
{
    public override string Effect => "Jaws grip your legs.";
    public override string Shout => "GRIPPED!";
    public override Color ShoutColor => new(0.8f, 0.8f, 0.85f);
    public override Color RuneColor => new(0.5f, 0.52f, 0.55f);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        statuses?.Apply(PrototypeStatusEffectType.Gripped, 5f);
}
