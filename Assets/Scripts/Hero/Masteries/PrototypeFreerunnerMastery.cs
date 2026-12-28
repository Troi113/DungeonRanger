using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeFreerunnerMastery : PrototypeMastery
{
    [SerializeField, Range(0f, 1f)] private float dodgeChance = 0.2f;
    [SerializeField] private float speed = 1.2f;

    public override PrototypeSubclass Kind => PrototypeSubclass.Freerunner;
    public override string Description => "Move 20% faster and dodge 20% of attacks.";

    public override float SpeedMultiplier => speed;
    public override bool RollDodge() => UnityEngine.Random.value < dodgeChance;
}
