using UnityEngine;

/// <summary>Poison for 4 + floor / 2 seconds (Pixel Dungeon's poison dart).</summary>
public sealed class PrototypePoisonDartTrap : PrototypeTrapKind
{
    public override string Effect => "A dart poisons you.";
    public override string Shout => "POISON DART!";
    public override Color ShoutColor => new(0.7f, 0.45f, 0.95f);
    public override Color RuneColor => new(0.65f, 0.1f, 0.85f);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        statuses?.Poison(4f + CurrentFloor / 2f);
}
