using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The ranger's wands: L zaps the equipped wand straight ahead (the way the ranger faces), at
/// most once per second. Wands are equipped in the ring/wand slots; with a wand in both,
/// L uses the first. Every carried wand (equipped or not) regains a charge each
/// `PrototypeWands.RechargeSeconds` (game time, so not while paused). Zapping ends invisibility.
/// </summary>
[RequireComponent(typeof(PrototypePlayerMovement), typeof(PrototypeInventory))]
public sealed class PrototypeWandUser : MonoBehaviour
{
    [SerializeField] private float muzzleHeight = 1.4f;

    private PrototypeInventory inventory;
    private PrototypePlayerMovement movement;
    private PrototypePlayerStats stats;
    private PrototypeStatusEffects statuses;
    private float nextZapTime;

    /// <summary>The wand L zaps: the one in the first ring/wand slot holding a wand (null if none).</summary>
    public PrototypeInventoryItem Equipped
    {
        get
        {
            for (var slot = 2; slot <= 3; slot++)
            {
                var item = inventory.GetSlot(slot);
                if (item != null && PrototypeWands.IsWand(item.ItemId)) return item;
            }
            return null;
        }
    }

    private void Awake()
    {
        inventory = GetComponent<PrototypeInventory>();
        movement = GetComponent<PrototypePlayerMovement>();
        stats = GetComponent<PrototypePlayerStats>();
        statuses = GetComponent<PrototypeStatusEffects>();
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused || stats == null || stats.IsDead) return;
        Recharge(Time.deltaTime);
        if (Keyboard.current == null || Time.frameCount == PrototypeGameUI.ResumedFrame) return;
        if (statuses != null && statuses.IsParalyzed) return;
        if (Keyboard.current.lKey.wasPressedThisFrame && Time.time >= nextZapTime) Zap();
    }

    private void Recharge(float seconds)
    {
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var item = inventory.GetSlot(i);
            if (item == null || !PrototypeWands.IsWand(item.ItemId)) continue;
            if (item.Charges >= PrototypeWands.MaxCharges(item)) { item.RechargeProgress = 0f; continue; }
            item.RechargeProgress += seconds;
            if (item.RechargeProgress < PrototypeWands.RechargeSeconds) continue;
            item.RechargeProgress = 0f;
            item.Charges++;
        }
    }

    private void Zap()
    {
        var wand = Equipped;
        if (wand == null)
        {
            PrototypeGameUI.ShowNotice("Equip a wand to zap it with L.");
            return;
        }
        nextZapTime = Time.time + PrototypeWands.ZapCooldown;
        if (wand.Charges <= 0)
        {
            PrototypeGameLog.Add("Your wand fizzles; it must be out of charges for now.");
            PrototypeGameUI.ShowNotice("Your wand fizzles.");
            return;
        }

        wand.Charges--;
        statuses?.Cure(PrototypeStatusEffectType.Invisible);
        var facing = movement.FacingDirection;
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.001f) facing = transform.forward;
        facing.Normalize();
        var origin = transform.position + Vector3.up * (muzzleHeight - 1f) + facing * 0.8f;
        if (wand.ItemId == PrototypeWands.Lightning) PrototypeWandEffects.Lightning(wand.UpgradeLevel, origin, facing);
        else PrototypeWandBolt.Fire(wand.ItemId, wand.UpgradeLevel, origin, facing);
        PrototypeGameFeel.Sparks(origin, PrototypeWands.ColorOf(wand.ItemId), 6);
    }

}
