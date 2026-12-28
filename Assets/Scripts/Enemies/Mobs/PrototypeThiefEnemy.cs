using UnityEngine;

/// <summary>
/// Crazy Thief: strikes fast, and a hit takes something out of the backpack (or gold when there is
/// nothing to take). Then it runs. Whatever it took drops when it dies.
/// </summary>
public class PrototypeThiefEnemy : PrototypeEnemy
{
    [SerializeField] private float strikeCooldown = 0.9f;
    [SerializeField] private int goldStolenMin = 10;
    [SerializeField] private int goldStolenMax = 35;

    protected override bool IsFleeing => CarriedItem != null || StolenGold > 0;

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        SetAttackCooldown(strikeCooldown);
    }

    protected override void OnHitLanded(int dealt)
    {
        if (IsFleeing) return;
        if (Player.TryGetComponent<PrototypeInventory>(out var inventory) && inventory.TryStealFromBackpack(out var item))
        {
            CarriedItem = item;
            PrototypeItemCatalog.Describe(item.ItemId, out var name, out _);
            PrototypeGameUI.ShowNotice($"The {DisplayName} steals your {name.ToLowerInvariant()}!");
            return;
        }
        if (!Player.TryGetComponent<PrototypeGold>(out var purse)) return;
        var taken = purse.Take(Random.Range(goldStolenMin, goldStolenMax + 1));
        if (taken <= 0) return;
        AddStolenGold(taken);
        PrototypeGameUI.ShowNotice($"The {DisplayName} steals {taken} gold!");
    }
}
