using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeGladiatorMastery : PrototypeMastery
{
    [SerializeField] private float comboSeconds = 4f;
    [SerializeField] private float comboStep = 0.15f;
    [SerializeField] private int comboMax = 6;

    private int combo;
    private float comboUntil;

    public override PrototypeSubclass Kind => PrototypeSubclass.Gladiator;
    public override string Description => "Melee hits in a row build a combo: each adds 15% damage, up to +90%.";

    public override float ModifyMelee(PrototypeHero hero, ref int damage)
    {
        combo = Time.time < comboUntil ? Mathf.Min(comboMax, combo + 1) : 0;
        comboUntil = Time.time + comboSeconds;
        if (combo > 1) PrototypeFloatingText.Say(hero.transform.position + Vector3.up * 3f, $"combo x{combo}", hero.Info.Color);
        return 1f + combo * comboStep;
    }
}
