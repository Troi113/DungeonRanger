/// <summary>Swarm of Flies: every hit it survives splits it, sharing the health that is left.</summary>
public sealed class PrototypeSwarmEnemy : PrototypeEnemy
{
    private const int SmallestToSplit = 4;

    protected override void OnDamageTaken(int damage)
    {
        if (!IsAlive || CurrentHealth < SmallestToSplit) return;
        var share = CurrentHealth / 2;
        foreach (var half in Summon(PrototypeMobs.SwarmHalf.Id, transform.position, 1))
        {
            half.RestoreState(share, half.transform.position, true);
            half.AlertTo(Player);
            GiveHealth(half.CurrentHealth);
        }
    }
}
