using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The ranger's wands: L zaps the readied wand straight ahead (the way the ranger faces), at
/// most once per second. The readied wand is the one chosen with "Ready for L" in the
/// inventory, or else the first wand carried. Every carried wand regains a charge each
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
    private PrototypeInventoryItem readied;
    private float nextZapTime;

    /// <summary>The wand L zaps (null when no wand is carried).</summary>
    public PrototypeInventoryItem Readied => IsCarried(readied) ? readied : FirstWand();

    public void Ready(PrototypeInventoryItem wand)
    {
        if (wand == null || !PrototypeWands.IsWand(wand.ItemId)) return;
        readied = wand;
        PrototypeGameLog.Add($"{PrototypeWands.NameOf(wand.ItemId)} is ready (L).");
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
        var wand = Readied;
        if (wand == null)
        {
            PrototypeGameUI.ShowNotice("You have no wand.");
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

    private bool IsCarried(PrototypeInventoryItem item)
    {
        if (item == null) return false;
        for (var i = 0; i < inventory.Capacity; i++) if (inventory.GetSlot(i) == item) return true;
        return false;
    }

    private PrototypeInventoryItem FirstWand()
    {
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var item = inventory.GetSlot(i);
            if (item != null && PrototypeWands.IsWand(item.ItemId)) return item;
        }
        return null;
    }
}
