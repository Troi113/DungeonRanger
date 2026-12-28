using UnityEngine;

/// <summary>Succubus: a demon that steps through the air to a hero who keeps away; its touch can charm.</summary>
public sealed class PrototypeSuccubusEnemy : PrototypeEnemy
{
    [SerializeField] private float blinkInterval = 5f;
    [SerializeField] private float keepsAwayCells = 2f;

    private float nextBlink;

    protected override bool TryStartSpecial()
    {
        if (Time.time < nextBlink || HeroIsWithin(keepsAwayCells)) return false;
        nextBlink = Time.time + blinkInterval;
        if (!PrototypeBlink.TryFindCell(Player.transform.position, WalkableCells, 1f, 1.5f, out var cell)) return false;
        PrototypeBlink.Move(this, cell, new Color(1f, 0.3f, 0.45f));
        return true;
    }
}
