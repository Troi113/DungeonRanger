using System.Collections.Generic;
using UnityEngine;

/// <summary>Run-specific scroll labels and the six currently supported effects.</summary>
[RequireComponent(typeof(PrototypeInventory), typeof(PrototypePlayerMovement))]
public sealed class PrototypeScrolls : MonoBehaviour
{
    // The order is what a run's runes are shuffled in: add new scrolls (and a rune each) at the end.
    private static readonly PrototypeScroll[] Kinds =
    {
        new PrototypeChallengeScroll(), new PrototypeUpgradeScroll(), new PrototypeRemoveCurseScroll(),
        new PrototypeTeleportationScroll(), new PrototypeIdentifyScroll(), new PrototypeMagicMappingScroll()
    };
    private static readonly string[] Runes = { "Ash", "Moon", "Oak", "Star", "Sun", "Wave" };
    private readonly Dictionary<string, string> labels = new();
    private readonly HashSet<string> known = new();
    private System.Random random;
    private PrototypeInventory inventory;

    public static int Count => Kinds.Length;
    public static string GetId(int index) => Kinds[index].Id;
    /// <summary>The kind of scroll, or null.</summary>
    public static PrototypeScroll Of(string id) => PrototypeMagicItem.Find(Kinds, id);

    // What a scroll may use of its reader.
    public PrototypeInventory Inventory => inventory;
    public System.Random Random => random;

    private void Awake()
    {
        inventory = GetComponent<PrototypeInventory>();
        Initialize(PrototypeLevelGenerator.Seed);
    }

    public void Initialize(int seed)
    {
        random = new System.Random(seed);
        known.Clear();
        labels.Clear();
        var available = new List<string>(Runes);
        foreach (var kind in Kinds)
        {
            var index = random.Next(available.Count);
            labels.Add(kind.Id, available[index]);
            available.RemoveAt(index);
        }
    }

    public IEnumerable<string> KnownScrolls => known;

    public void RestoreKnown(IEnumerable<string> ids)
    {
        foreach (var id in ids) if (IsScroll(id)) known.Add(id);
    }

    public static bool IsScroll(string id) => Of(id) != null;
    public bool IsKnown(string id) => known.Contains(id);
    public void SetKnown(string id) { if (IsScroll(id)) known.Add(id); }
    public static bool RequiresTarget(string id) => Of(id) is PrototypeTargetedScroll;

    public string Description(string id)
    {
        if (!IsKnown(id)) return "Its effect is unknown until it is identified or read.";
        return Of(id)?.Description ?? string.Empty;
    }

    public string DisplayName(PrototypeInventoryItem item)
    {
        if (item == null) return string.Empty;
        var kind = Of(item.ItemId);
        if (kind != null)
        {
            var scrollName = known.Contains(item.ItemId) ? kind.Name : $"Scroll '{labels[item.ItemId]}'";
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

    public bool CanTarget(string scrollId, PrototypeInventoryItem item) =>
        item != null && Of(scrollId) is PrototypeTargetedScroll scroll && scroll.CanTarget(this, item);

    public bool Read(int scrollIndex, out bool selectTarget, out string message)
    {
        selectTarget = false;
        message = string.Empty;
        var scroll = inventory.GetSlot(scrollIndex);
        if (scroll == null || !IsScroll(scroll.ItemId)) { message = "No scroll selected."; return false; }
        if (GetComponent<PrototypeStatusEffects>() is { } statuses && statuses.Has(PrototypeStatusEffectType.Blinded)) { message = "You cannot read while blinded."; return false; }
        switch (Of(scroll.ItemId))
        {
            case PrototypeTargetedScroll targeted:
                for (var i = 0; i < inventory.Capacity; i++)
                {
                    var item = inventory.GetSlot(i);
                    if (i == scrollIndex || item == null || !targeted.CanTarget(this, item)) continue;
                    selectTarget = true;
                    message = targeted.ChoosePrompt;
                    return true;
                }
                message = targeted.NothingToChoose;
                return false;
            case PrototypeInstantScroll instant:
                if (!instant.Read(this, out message)) return false;
                UseUp(scroll, scrollIndex);
                return true;
            default:
                return false;
        }
    }

    /// <summary>A scroll that worked is known from now on, and gone.</summary>
    private void UseUp(PrototypeInventoryItem scroll, int index)
    {
        known.Add(scroll.ItemId);
        inventory.ConsumeOneAt(index);
        PrototypeCombatSounds.ScrollIncantation();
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
        message = ((PrototypeTargetedScroll)Of(scroll.ItemId)).ReadOn(this, target);
        UseUp(scroll, scrollIndex);
        return true;
    }
}
