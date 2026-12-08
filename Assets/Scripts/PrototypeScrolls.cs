using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Run-specific scroll labels and the six currently supported effects.</summary>
[RequireComponent(typeof(PrototypeInventory), typeof(PrototypePlayerMovement))]
public sealed class PrototypeScrolls : MonoBehaviour
{
    private static readonly string[] Ids =
    {
        "scroll_challenge", "scroll_upgrade", "scroll_remove_curse",
        "scroll_teleportation", "scroll_identify", "scroll_magic_mapping"
    };
    private static readonly string[] Names =
    {
        "Scroll of Challenge", "Scroll of Upgrade", "Scroll of Remove Curse",
        "Scroll of Teleportation", "Scroll of Identify", "Scroll of Magic Mapping"
    };
    private static readonly string[] Runes = { "Ash", "Moon", "Oak", "Star", "Sun", "Wave" };
    private readonly Dictionary<string, string> labels = new();
    private readonly HashSet<string> known = new();
    private System.Random random;
    private PrototypeInventory inventory;
    private PrototypePlayerMovement player;

    public static int Count => Ids.Length;
    public static string GetId(int index) => Ids[index];

    private void Awake()
    {
        inventory = GetComponent<PrototypeInventory>();
        player = GetComponent<PrototypePlayerMovement>();
        Initialize(PrototypeLevelGenerator.Seed);
    }

    public void Initialize(int seed)
    {
        random = new System.Random(seed);
        known.Clear();
        labels.Clear();
        var available = new List<string>(Runes);
        foreach (var id in Ids)
        {
            var index = random.Next(available.Count);
            labels.Add(id, available[index]);
            available.RemoveAt(index);
        }
    }

    public IEnumerable<string> KnownScrolls => known;

    public void RestoreKnown(IEnumerable<string> ids)
    {
        foreach (var id in ids) if (IsScroll(id)) known.Add(id);
    }

    public static bool IsScroll(string id) => Array.IndexOf(Ids, id) >= 0;
    public bool IsKnown(string id) => known.Contains(id);
    public static bool RequiresTarget(string id) => id == "scroll_identify" || id == "scroll_upgrade";

    public string Description(string id)
    {
        if (!IsKnown(id)) return "Its effect is unknown until it is identified or read.";
        return id switch
        {
            "scroll_challenge" => "Alerts all enemies on this floor to your location.",
            "scroll_upgrade" => "Choose a melee weapon, armor or ring to improve it and remove its curse.",
            "scroll_remove_curse" => "Removes curses from carried and equipped items.",
            "scroll_teleportation" => "Teleports you to another safe cell on this floor.",
            "scroll_identify" => "Choose an unidentified scroll or equipment item to reveal it.",
            "scroll_magic_mapping" => "Reveals the floor layout and hidden traps, but not enemy positions.",
            _ => string.Empty
        };
    }

    public string DisplayName(PrototypeInventoryItem item)
    {
        if (item == null) return string.Empty;
        var index = Array.IndexOf(Ids, item.ItemId);
        if (index >= 0)
        {
            var scrollName = known.Contains(item.ItemId) ? Names[index] : $"Scroll '{labels[item.ItemId]}'";
            return item.Quantity > 1 ? $"{scrollName} x{item.Quantity}" : scrollName;
        }
        if (PrototypePotions.IsPotion(item.ItemId) && PrototypePotions.Current != null)
        {
            var potionName = PrototypePotions.Current.NameOf(item.ItemId);
            return item.Quantity > 1 ? $"{potionName} x{item.Quantity}" : potionName;
        }
        if (PrototypeWands.IsWand(item.ItemId)) return PrototypeWands.DisplayName(item);
        if (PrototypeRings.IsRing(item.ItemId)) return PrototypeRings.DisplayName(item);
        if (item.ItemId == "ranger_bow") return $"Spirit Bow +{item.UpgradeLevel}";
        PrototypeItemCatalog.Describe(item.ItemId, out var label, out _);
        if (item.UpgradeLevel > 0) label += $" +{item.UpgradeLevel}";
        if (item.EquipmentSlot != PrototypeEquipmentSlot.None)
            label += item.IsIdentified ? (item.IsCursed ? " (cursed)" : string.Empty) : " (?)";
        return label;
    }

    public bool CanTarget(string scrollId, PrototypeInventoryItem item)
    {
        if (item == null) return false;
        if (scrollId == "scroll_upgrade")
            return (item.EquipmentSlot == PrototypeEquipmentSlot.Weapon && PrototypeMeleeWeapons.TryGet(item.ItemId, out _)) ||
                   (item.EquipmentSlot == PrototypeEquipmentSlot.Armor && PrototypeArmors.TryGet(item.ItemId, out _)) ||
                   PrototypeRings.IsRing(item.ItemId) || PrototypeWands.IsWand(item.ItemId);
        if (scrollId == "scroll_identify")
            return IsScroll(item.ItemId) ? !IsKnown(item.ItemId)
                : PrototypePotions.IsPotion(item.ItemId) ? PrototypePotions.Current != null && !PrototypePotions.Current.IsKnown(item.ItemId)
                : PrototypeRings.IsRing(item.ItemId) ? !item.IsIdentified || !PrototypeRings.IsKnown(item.ItemId)
                : item.EquipmentSlot != PrototypeEquipmentSlot.None && !item.IsIdentified;
        return false;
    }

    public bool Read(int scrollIndex, out bool selectTarget, out string message)
    {
        selectTarget = false;
        message = string.Empty;
        var scroll = inventory.GetSlot(scrollIndex);
        if (scroll == null || !IsScroll(scroll.ItemId)) { message = "No scroll selected."; return false; }
        if (RequiresTarget(scroll.ItemId))
        {
            for (var i = 0; i < inventory.Capacity; i++)
                if (i != scrollIndex && CanTarget(scroll.ItemId, inventory.GetSlot(i)))
                {
                    selectTarget = true;
                    message = scroll.ItemId == "scroll_upgrade" ? "Select a melee weapon, armor or ring to upgrade." : "Select an unidentified item.";
                    return true;
                }
            message = scroll.ItemId == "scroll_upgrade" ? "No melee weapon, armor or ring to upgrade." : "No unidentified item to identify.";
            return false;
        }

        var fog = FindAnyObjectByType<PrototypeFogOfWar>();
        switch (scroll.ItemId)
        {
            case "scroll_challenge":
                // Like an alarm trap: every monster on the floor heads for where the scroll was read
                // and attacks the ranger once it sees the ranger.
                foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
                    if (enemy != null && enemy.IsAlive) enemy.InvestigateNoise(player.transform.position);
                message = "A challenge rings out! Every monster on this floor comes for this spot.";
                break;
            case "scroll_remove_curse":
                for (var i = 0; i < inventory.Capacity; i++)
                {
                    var item = inventory.GetSlot(i);
                    if (item != null) item.IsCursed = false;
                }
                message = "Your equipment and backpack are cleansed.";
                break;
            case "scroll_teleportation":
                if (fog == null || !fog.TryTeleportPlayer(random)) { message = "No safe teleport destination."; return false; }
                message = "You teleport to another part of this floor.";
                break;
            case "scroll_magic_mapping":
                if (fog == null) { message = "There is no dungeon map to reveal."; return false; }
                fog.RevealEntireMap();
                message = "The map and hidden traps are revealed.";
                break;
            default: return false;
        }
        known.Add(scroll.ItemId);
        inventory.ConsumeOneAt(scrollIndex);
        PrototypeCombatSounds.ScrollIncantation();
        return true;
    }

    public bool ReadOnTarget(int scrollIndex, int targetIndex, out string message)
    {
        var scroll = inventory.GetSlot(scrollIndex);
        var target = inventory.GetSlot(targetIndex);
        if (scroll == null || scrollIndex == targetIndex || !CanTarget(scroll.ItemId, target))
        {
            message = "Select an eligible item.";
            return false;
        }
        if (scroll.ItemId == "scroll_upgrade")
        {
            target.UpgradeLevel++;
            // An upgraded wand also gains a charge (its maximum went up by one).
            if (PrototypeWands.IsWand(target.ItemId)) target.Charges = Mathf.Min(target.Charges + 1, PrototypeWands.MaxCharges(target));
            target.IsCursed = false;
            target.IsIdentified = true;
            message = $"Upgraded {DisplayName(target)}.";
        }
        else
        {
            if (IsScroll(target.ItemId)) known.Add(target.ItemId);
            else if (PrototypePotions.IsPotion(target.ItemId)) PrototypePotions.Current?.SetKnown(target.ItemId);
            else
            {
                // A ring's kind becomes known for the rest of the run, along with this ring's level.
                if (PrototypeRings.IsRing(target.ItemId)) PrototypeRings.SetKnown(target.ItemId);
                target.IsIdentified = true;
            }
            message = $"Identified {DisplayName(target)}.";
        }
        known.Add(scroll.ItemId);
        inventory.ConsumeOneAt(scrollIndex);
        PrototypeCombatSounds.ScrollIncantation();
        return true;
    }
}
