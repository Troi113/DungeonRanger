/// <summary>Fire Elemental: made of flame, so fire feeds it.</summary>
public sealed class PrototypeElementalEnemy : PrototypeEnemy
{
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind switch
    {
        PrototypeBlobs.Kind.Fire => -damage,
        PrototypeBlobs.Kind.ToxicGas => 0,
        _ => damage
    };
}
