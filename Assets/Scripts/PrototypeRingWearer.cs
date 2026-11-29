using UnityEngine;

/// <summary>
/// Identifies worn rings over time (Pixel Dungeon: a ring is known after being worn for a
/// while). Each whole second a ring is worn counts in its Hits; at
/// `PrototypeRings.SecondsToKnow` its level (and curse) is revealed. Game time, so not while paused.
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
            if (ring == null || ring.IsIdentified || !PrototypeRings.IsRing(ring.ItemId)) continue;
            ring.Hits++;
            if (ring.Hits < PrototypeRings.SecondsToKnow) continue;
            ring.IsIdentified = true;
            PrototypeGameLog.Add($"You are now familiar enough with your ring to identify it. It is a {PrototypeRings.DisplayName(ring)}.");
        }
    }
}
