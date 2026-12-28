using System;
using UnityEngine;

[Serializable]
public sealed class PrototypeWardenMastery : PrototypeMastery
{
    [SerializeField] private float barkskinSeconds = 6f;

    public override PrototypeSubclass Kind => PrototypeSubclass.Warden;
    public override string Description => "Every kill grants Barkskin for 6 seconds. It hardens as you level.";

    public override int BarkskinBonus(int level) => level / 3;
    public override void OnKill(PrototypeHero hero) =>
        hero.GetComponent<PrototypeStatusEffects>()?.Apply(PrototypeStatusEffectType.Barkskin, barkskinSeconds);
}
