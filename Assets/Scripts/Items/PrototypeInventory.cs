using System;
using UnityEngine;

public enum PrototypeEquipmentSlot
{
    None,
    Weapon,
    Armor,
    ArtifactOrRingA,
    ArtifactOrRingB
}

[Serializable]
public sealed class PrototypeInventoryItem
{
    public string ItemId;
    public PrototypeEquipmentSlot EquipmentSlot;
    public int UpgradeLevel;
    public bool IsCursed;
    public bool IsIdentified = true;
    public int Quantity = 1;
    public int Hits;            // enemy hits landed while unidentified (identifies weapons over time)
    public int Charges;         // wands: charges left
    [NonSerialized] public float RechargeProgress; // wands: seconds toward the next charge

    public PrototypeInventoryItem(string itemId, PrototypeEquipmentSlot equipmentSlot = PrototypeEquipmentSlot.None)
    {
        ItemId = itemId;
        EquipmentSlot = equipmentSlot;
    }
}

/// <summary>
/// Twenty total slots, including the four equipment slots.
/// Slots 0-3 are weapon, armor, wand, and ring (the enum keeps its old ArtifactOrRing names for saves:
/// ArtifactOrRingA is the wand slot, ArtifactOrRingB the ring slot).
/// </summary>
public sealed class PrototypeInventory : MonoBehaviour
{
    public const int SlotCount = 20;
    private const int EquipmentSlotCount = 4;

    [SerializeField, Range(0f, 1f)] private float equipCurseChance = 0.15f;

    private PrototypeInventoryItem[] slots;

    public int Capacity => SlotCount;
    public event Action InventoryChanged;

    private void Awake()
    {
        slots = new PrototypeInventoryItem[SlotCount];
    }

    public PrototypeInventoryItem GetSlot(int index)
    {
        return IsValidIndex(index) ? slots[index] : null;
    }

    public bool TryAdd(PrototypeInventoryItem item)
    {
        if (item == null)
        {
            return false;
        }

        // Keys go to the per-floor key tally (HUD), never into a slot.
        if (PrototypeKeys.IsKey(item.ItemId))
        {
            for (var i = 0; i < Mathf.Max(1, item.Quantity); i++) PrototypeKeys.Add(PrototypeKeys.TypeOf(item.ItemId));
            return true;
        }

        if (PrototypeScrolls.IsScroll(item.ItemId) || PrototypePotions.IsPotion(item.ItemId) || PrototypeQuestItems.IsQuestItem(item.ItemId))
        {
            for (var index = EquipmentSlotCount; index < SlotCount; index++)
            {
                if (slots[index] == null || slots[index].ItemId != item.ItemId) continue;
                slots[index].Quantity += item.Quantity;
                InventoryChanged?.Invoke();
                return true;
            }
        }

        for (var index = EquipmentSlotCount; index < SlotCount; index++)
        {
            if (slots[index] == null)
            {
                slots[index] = item;
                InventoryChanged?.Invoke();
                return true;
            }
        }

        return false;
    }

    public bool TryEquip(int inventoryIndex, PrototypeEquipmentSlot equipmentSlot)
    {
        if (!IsValidIndex(inventoryIndex) || inventoryIndex < EquipmentSlotCount ||
            equipmentSlot == PrototypeEquipmentSlot.None ||
            (int)equipmentSlot > EquipmentSlotCount)
        {
            return false;
        }

        var item = slots[inventoryIndex];
        if (item == null || !CanEquip(item, equipmentSlot))
        {
            return false;
        }

        var targetIndex = (int)equipmentSlot - 1;
        if (slots[targetIndex] != null && slots[targetIndex].IsCursed) return false;
        // Swapping keeps the replaced equipment in the original backpack slot.
        slots[inventoryIndex] = slots[targetIndex];
        slots[targetIndex] = item;
        // Unidentified equipment may turn out cursed when worn; identifying it first makes it safe.
        // (Rings roll their curse when generated, Pixel Dungeon style.)
        if (!PrototypeRings.IsRing(item.ItemId) && !item.IsIdentified && !item.IsCursed && UnityEngine.Random.value < equipCurseChance) item.IsCursed = true;
        if (item.IsCursed && PrototypeRings.IsRing(item.ItemId) && !item.IsIdentified)
            PrototypeGameLog.Add($"The {PrototypeRings.KnownName(item.ItemId).ToLowerInvariant()} tightens around your finger painfully!");
        if (item.IsCursed) item.IsIdentified = true;
        InventoryChanged?.Invoke();
        return true;
    }

    public bool TryUnequip(int equipmentIndex)
    {
        if (equipmentIndex < 0 || equipmentIndex >= EquipmentSlotCount || slots[equipmentIndex] == null || slots[equipmentIndex].IsCursed) return false;
        for (var index = EquipmentSlotCount; index < SlotCount; index++)
        {
            if (slots[index] != null) continue;
            slots[index] = slots[equipmentIndex];
            slots[equipmentIndex] = null;
            InventoryChanged?.Invoke();
            return true;
        }
        return false;
    }

    private static bool CanEquip(PrototypeInventoryItem item, PrototypeEquipmentSlot target)
    {
        // One wand slot and one ring slot (older saves stored wands as unequippable, rings in either slot).
        if (PrototypeWands.IsWand(item.ItemId)) return target == WandSlot;
        if (PrototypeRings.IsRing(item.ItemId)) return target == RingSlot;
        return item.EquipmentSlot != PrototypeEquipmentSlot.None && item.EquipmentSlot == target;
    }

    public PrototypeInventoryItem RemoveAt(int index)
    {
        if (!IsValidIndex(index))
        {
            return null;
        }

        var item = slots[index];
        slots[index] = null;
        if (item != null)
        {
            InventoryChanged?.Invoke();
        }

        return item;
    }

    /// <summary>Removes one unit from a slot (the whole item unless it is a stack) and returns it.</summary>
    public PrototypeInventoryItem TakeOneAt(int index)
    {
        var item = GetSlot(index);
        if (item == null) return null;
        if (item.Quantity <= 1) return RemoveAt(index);
        item.Quantity--;
        InventoryChanged?.Invoke();
        return new PrototypeInventoryItem(item.ItemId, item.EquipmentSlot)
        {
            UpgradeLevel = item.UpgradeLevel,
            IsCursed = item.IsCursed,
            IsIdentified = item.IsIdentified
        };
    }

    public const PrototypeEquipmentSlot WandSlot = PrototypeEquipmentSlot.ArtifactOrRingA;
    public const PrototypeEquipmentSlot RingSlot = PrototypeEquipmentSlot.ArtifactOrRingB;

    /// <summary>The slot an item equips into (wands and rings by kind, the rest by their own slot).</summary>
    public static PrototypeEquipmentSlot SlotFor(PrototypeInventoryItem item) =>
        PrototypeWands.IsWand(item.ItemId) ? WandSlot : PrototypeRings.IsRing(item.ItemId) ? RingSlot : item.EquipmentSlot;

    /// <summary>
    /// Older saves had two ring/wand slots: puts a worn wand in the wand slot and a worn ring in the
    /// ring slot, moving a second wand or ring to the backpack (if there is room). Call after restoring.
    /// </summary>
    public void SortWandAndRingSlots()
    {
        var wandIndex = (int)WandSlot - 1;
        var ringIndex = (int)RingSlot - 1;
        bool IsWand(int i) => slots[i] != null && PrototypeWands.IsWand(slots[i].ItemId);
        bool IsRing(int i) => slots[i] != null && PrototypeRings.IsRing(slots[i].ItemId);
        if ((slots[wandIndex] == null || IsRing(wandIndex)) && (slots[ringIndex] == null || IsWand(ringIndex)))
            (slots[wandIndex], slots[ringIndex]) = (slots[ringIndex], slots[wandIndex]);
        if (IsRing(wandIndex)) MoveToBackpack(wandIndex);
        if (IsWand(ringIndex)) MoveToBackpack(ringIndex);
        InventoryChanged?.Invoke();
    }

    private void MoveToBackpack(int index)
    {
        for (var i = EquipmentSlotCount; i < SlotCount; i++)
        {
            if (slots[i] != null) continue;
            slots[i] = slots[index];
            slots[index] = null;
            return;
        }
    }

    /// <summary>Replaces a slot's contents; used when restoring a saved game.</summary>
    public void SetSlot(int index, PrototypeInventoryItem item)
    {
        if (!IsValidIndex(index)) return;
        slots[index] = item;
        InventoryChanged?.Invoke();
    }

    public bool ConsumeOneAt(int index)
    {
        var item = GetSlot(index);
        if (item == null) return false;
        if (item.Quantity > 1)
        {
            item.Quantity--;
            InventoryChanged?.Invoke();
        }
        else RemoveAt(index);
        return true;
    }

    public bool HasItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        foreach (var item in slots)
        {
            if (item != null && string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A thief's pick: one random thing from the backpack (never worn, never something that must stay).</summary>
    public bool TryStealFromBackpack(out PrototypeInventoryItem stolen)
    {
        var chosen = -1;
        var seen = 0;
        for (var index = EquipmentSlotCount; index < SlotCount; index++)
        {
            if (slots[index] == null || !PrototypeItemCatalog.CanLeaveInventory(slots[index].ItemId) || PrototypeQuestItems.IsQuestItem(slots[index].ItemId)) continue;
            if (UnityEngine.Random.Range(0, ++seen) == 0) chosen = index;
        }
        stolen = chosen >= 0 ? TakeOneAt(chosen) : null;
        return stolen != null;
    }

    public bool TryConsume(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        for (var index = 0; index < slots.Length; index++)
        {
            var item = slots[index];
            if (item == null || !string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return ConsumeOneAt(index);
        }

        return false;
    }

    private static bool IsValidIndex(int index)
    {
        return index >= 0 && index < SlotCount;
    }
}
