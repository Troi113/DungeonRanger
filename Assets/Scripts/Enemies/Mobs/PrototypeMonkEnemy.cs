using UnityEngine;

/// <summary>Dwarf Monk: a flurry of quick blows, one of which may knock the weapon out of the hero's hand.</summary>
public sealed class PrototypeMonkEnemy : PrototypeEnemy
{
    [SerializeField] private float strikeCooldown = 0.65f;
    [SerializeField, Range(0f, 1f)] private float disarmChance = 1f / 6f;

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        SetAttackCooldown(strikeCooldown);
    }

    protected override void OnHitLanded(int dealt)
    {
        if (Random.value >= disarmChance || !Player.TryGetComponent<PrototypeInventory>(out var inventory)) return;
        var weapon = inventory.GetSlot(0);
        if (weapon == null || weapon.IsCursed || !PrototypeItemCatalog.CanLeaveInventory(weapon.ItemId)) return;
        inventory.RemoveAt(0);
        var hero = Player.transform.position;
        PrototypeItemPickup.CreateForItem(transform.parent, new Vector3(hero.x, 0f, hero.z), weapon);
        PrototypeItemCatalog.Describe(weapon.ItemId, out var name, out _);
        PrototypeGameUI.ShowNotice($"The {DisplayName} knocks the {name.ToLowerInvariant()} from your hand!");
    }
}
