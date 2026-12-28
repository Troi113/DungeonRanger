using UnityEngine;

/// <summary>Wakes every monster on the floor and sends it to the trap; they hunt the hero only once they see them.</summary>
public sealed class PrototypeAlarmTrap : PrototypeTrapKind
{
    public override string Effect => "A loud alarm wakes the whole floor and draws the monsters toward it.";
    public override string Shout => "ALARM!";
    public override Color ShoutColor => new(1f, 0.3f, 0.25f);
    public override Color RuneColor => new(0.9f, 0.05f, 0.05f);

    public override void Spring(PrototypeTrap trap, PrototypePlayerStats hero, PrototypeStatusEffects statuses) => SpringByItem(trap);

    public override void SpringByItem(PrototypeTrap trap)
    {
        var alerted = 0;
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive) continue;
            enemy.InvestigateNoise(trap.transform.position);
            alerted++;
        }
        if (alerted > 0) PrototypeGameLog.Add("Monsters all over the floor stir and come to look.");
    }

    public override void Animate(Vector3 position) => PrototypeAlarmWaves.Play(position);
}
