using UnityEngine;

/// <summary>
/// Identifies worn rings over time (Pixel Dungeon: a ring is known after being worn for a
/// while). Each whole second a ring is worn counts in its Hits; at
/// `PrototypeRings.SecondsToKnow` the ranger knows what kind of ring it is (for the rest of the
/// run) and its level and curse. Game time, so not while paused.
/// </summary>
[RequireComponent(typeof(PrototypeInventory))]
public sealed class PrototypeRingWearer : MonoBehaviour
{
    private PrototypeInventory inventory;
    private float carry;

    private void Awake() => inventory = GetComponent<PrototypeInventory>();

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        carry += Time.deltaTime;
        if (carry < 1f) return;
        carry -= 1f;
        for (var slot = 2; slot <= 3; slot++)
        {
            var ring = inventory.GetSlot(slot);
            if (ring == null || !PrototypeRings.IsRing(ring.ItemId) || (ring.IsIdentified && PrototypeRings.IsKnown(ring.ItemId))) continue;
            ring.Hits++;
            if (ring.Hits < PrototypeRings.SecondsToKnow) continue;
            var gemName = PrototypeRings.KnownName(ring.ItemId);
            PrototypeRings.SetKnown(ring.ItemId);
            ring.IsIdentified = true;
            PrototypeGameLog.Add($"You are now familiar enough with your {gemName.ToLowerInvariant()} to identify it. It is a {PrototypeRings.DisplayName(ring)}.");
            PrototypeGameUI.ShowNotice($"It is a {PrototypeRings.DisplayName(ring)}!");
        }
    }
}
