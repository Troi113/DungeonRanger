/// <summary>Drinks what it bites (Cave Bat): heals by the damage it deals.</summary>
public sealed class PrototypeLifeDrinkerEnemy : PrototypeEnemy
{
    protected override void OnHitLanded(int dealt) => Heal(dealt);
}
