/// <summary>Animated Statue: mere stone until someone strikes it. Gas means nothing to it.</summary>
public sealed class PrototypeStatueEnemy : PrototypeEnemy
{
    public override bool WakesByItself => false;
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? 0 : damage;
}
