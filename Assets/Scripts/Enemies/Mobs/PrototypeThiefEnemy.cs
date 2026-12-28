using UnityEngine;

/// <summary>A thief (Cutpurse): its hits also take gold, which it drops again when it dies.</summary>
public sealed class PrototypeThiefEnemy : PrototypeEnemy
{
    [SerializeField] private int goldStolenMin = 10;
    [SerializeField] private int goldStolenMax = 35;

    protected override void OnHitLanded(int dealt)
    {
        if (!Player.TryGetComponent<PrototypeGold>(out var purse)) return;
        var taken = purse.Take(Random.Range(goldStolenMin, goldStolenMax + 1));
        if (taken <= 0) return;
        AddStolenGold(taken);
        PrototypeGameUI.ShowNotice($"The {DisplayName} steals {taken} gold!");
    }
}
