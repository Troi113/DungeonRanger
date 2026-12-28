/// <summary>Vampire Bat: drinks what it bites, healing by the damage it deals.</summary>
public sealed class PrototypeBatEnemy : PrototypeEnemy
{
    protected override void OnHitLanded(int dealt) => Heal(dealt);
}
