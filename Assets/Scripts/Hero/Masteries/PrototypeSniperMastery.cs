using System;

[Serializable]
public sealed class PrototypeSniperMastery : PrototypeMastery
{
    public override PrototypeSubclass Kind => PrototypeSubclass.Sniper;
    public override string Description => "Arrows ignore armor and never miss at point-blank range.";

    public override bool IgnoresArmor => true;
    public override bool NeverMissesUpClose => true;
}
