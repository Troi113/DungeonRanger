using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The ranger's wands: L zaps the equipped wand straight ahead (the way the ranger faces), at
/// most once per second. The wand must be in the wand slot. Every carried wand (equipped or not)
/// regains a charge each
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
    private PrototypeHero hero;
    private float nextZapTime;

    /// <summary>The wand L zaps: the one in the wand slot (null if none).</summary>
    public PrototypeInventoryItem Equipped
    {
        get
        {
            var item = inventory.GetSlot((int)PrototypeInventory.WandSlot - 1);
            return item != null && PrototypeWands.IsWand(item.ItemId) ? item : null;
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
        if (hero == null) hero = GetComponent<PrototypeHero>();
        Recharge(Time.deltaTime * (hero != null ? hero.WandRechargeMultiplier : 1f));
        if (Keyboard.current == null || Time.frameCount == PrototypeGameUI.ResumedFrame) return;
        if (statuses != null && statuses.CannotAttack) return;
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

    /// <summary>How much of the zap cooldown is left (1 just zapped, 0 ready); for the HUD.</summary>
    public float CooldownFraction => Mathf.Clamp01((nextZapTime - Time.time) / PrototypeWands.ZapCooldown);

    private void Zap()
    {
        var wand = Equipped;
        if (wand == null)
        {
            PrototypeGameUI.ShowNotice("Equip a wand to zap it with L.");
            return;
        }
        if (wand.Charges <= 0)
        {
            PrototypeGameLog.Add("Your wand fizzles; it must be out of charges for now.");
            PrototypeGameUI.ShowNotice("Your wand fizzles.");
            return;
        }
        nextZapTime = Time.time + PrototypeWands.ZapCooldown;
        PrototypeCombatSounds.WandIncantation();

        wand.Charges--;
        statuses?.Cure(PrototypeStatusEffectType.Invisible);
        var facing = movement.FacingDirection;
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.001f) facing = transform.forward;
        facing.Normalize();
        var origin = transform.position + Vector3.up * (muzzleHeight - 1f) + facing * 0.8f;
        var kind = PrototypeWands.Of(wand.ItemId);
        kind.Zap(wand.UpgradeLevel, origin, facing);
        PrototypeGameFeel.Sparks(origin, kind.Color, 6);
    }

}
