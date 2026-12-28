using UnityEngine;

/// <summary>Like an alarm trap: every monster on the floor heads for where it was read, and attacks once it sees the hero.</summary>
public sealed class PrototypeChallengeScroll : PrototypeInstantScroll
{
    public override string Id => "scroll_challenge";
    public override string Name => "Scroll of Challenge";
    public override string Description => "Alerts all enemies on this floor to your location.";

    public override bool Read(PrototypeScrolls reader, out string message)
    {
        foreach (var enemy in Object.FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
            if (enemy != null && enemy.IsAlive) enemy.InvestigateNoise(reader.transform.position);
        message = "A challenge rings out! Every monster on this floor comes for this spot.";
        return true;
    }
}
