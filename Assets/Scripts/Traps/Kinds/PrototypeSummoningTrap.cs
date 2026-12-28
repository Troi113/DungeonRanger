using UnityEngine;

/// <summary>Creatures appear right around the trap, awake (after Pixel Dungeon's SummoningTrap).</summary>
public sealed class PrototypeSummoningTrap : PrototypeTrapKind
{
    public override string Effect => "Creatures appear out of nowhere around you!";
    public override string Shout => "SUMMONING!";
    public override Color ShoutColor => new(0.85f, 0.45f, 1f);
    public override Color RuneColor => new(0.35f, 0.8f, 1f);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses) => SpringByItem(trap);

    public override void SpringByItem(PrototypeTrap trap)
    {
        var run = Object.FindAnyObjectByType<PrototypeDungeonRun>();
        if (run != null) run.SummonAround(trap.transform.position, Random.value < 0.3f ? 3 : 2);
        else WakeOneEnemy(); // off the dungeon run (test scenes)
    }

    private static void WakeOneEnemy()
    {
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive || enemy.IsAwake) continue;
            enemy.WakeUp();
            return;
        }
    }
}
