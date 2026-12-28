using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeAssassinMastery : PrototypeMastery
{
    [SerializeField] private int sneakMultiplier = 3;

    public override PrototypeSubclass Kind => PrototypeSubclass.Assassin;
    public override string Description => "Attacks on unaware enemies deal triple damage.";

    public override int SneakMultiplier(int fromClass) => sneakMultiplier;
}
