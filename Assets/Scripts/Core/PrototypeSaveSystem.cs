using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>Serializable snapshot of one inventory item.</summary>
[Serializable]
public sealed class PrototypeItemSave
{
    public bool Empty = true;
    public string ItemId;
    public int EquipmentSlot;
    public int UpgradeLevel;
    public bool IsCursed;
    public bool IsIdentified = true;
    public int Quantity = 1;
    public int Hits;
    public int Charges;

    public static PrototypeItemSave From(PrototypeInventoryItem item)
    {
        if (item == null) return new PrototypeItemSave();
        return new PrototypeItemSave
        {
            Empty = false,
            ItemId = item.ItemId,
            EquipmentSlot = (int)item.EquipmentSlot,
            UpgradeLevel = item.UpgradeLevel,
            IsCursed = item.IsCursed,
            IsIdentified = item.IsIdentified,
            Quantity = item.Quantity,
            Hits = item.Hits,
            Charges = item.Charges
        };
    }

    public PrototypeInventoryItem ToItem()
    {
        if (Empty || string.IsNullOrEmpty(ItemId)) return null;
        return new PrototypeInventoryItem(ItemId, (PrototypeEquipmentSlot)EquipmentSlot)
        {
            UpgradeLevel = UpgradeLevel,
            IsCursed = IsCursed,
            IsIdentified = IsIdentified,
            Hits = Hits,
            Charges = Charges,
            Quantity = Mathf.Max(1, Quantity)
        };
    }
}

/// <summary>An item lying on a floor that was not placed by generation (dropped, thrown, or from a chest).</summary>
[Serializable]
public sealed class PrototypeLooseItemSave
{
    public PrototypeItemSave Item;
    public float X;
    public float Z;
}

[Serializable]
public sealed class PrototypeEnemySave
{
    public bool Alive;
    public int Health;
    public float X;
    public float Z;
    public bool Awake;
    /// <summary>Set for creatures from a summoning trap (their mob id); empty for generated enemies.</summary>
    public string Mob;
    /// <summary>Gold a thief is carrying.</summary>
    public int StolenGold;
    /// <summary>What a thief took or a statue holds.</summary>
    public PrototypeItemSave Carried;
}

/// <summary>A gold pile that was dropped (generated piles are only marked as taken).</summary>
[Serializable]
public sealed class PrototypeGoldSave
{
    public int Amount;
    public float X;
    public float Z;
}

/// <summary>Differences from a floor's freshly generated state.</summary>
[Serializable]
public sealed class PrototypeFloorSave
{
    public int Floor;
    public List<int> TakenGeneratedPickups = new();
    public List<PrototypeLooseItemSave> LooseItems = new();
    public List<PrototypeEnemySave> Enemies = new();
    public List<int> ActivatedTraps = new();
    public List<int> RevealedTraps = new();
    public List<int> BurntDoors = new();
    // Indexes of generated-hidden doors the ranger has found.
    public List<int> FoundDoors = new();
    public bool ChestOpened;
    public bool GoldChestOpened;
    // The floor's mimic chest has sprung (the mimic is saved with the summoned enemies).
    public bool MimicSprung;
    // Indexes of locked (treasure room) doors the ranger has unlocked.
    public List<int> UnlockedDoors = new();
    // Keys found on this floor and not yet used: regular, silver, gold.
    public List<int> Keys = new();
    public List<int> VisitedCells = new();
    public List<int> MappedCells = new();
    // Indexes of generated gold piles picked up, piles dropped later, and shop wares bought.
    public List<int> TakenGold = new();
    public List<PrototypeGoldSave> LooseGold = new();
    public List<int> ShopSold = new();
    public bool TombOpened;
    public bool AmuletPresent;
    public float AmuletX;
    public float AmuletZ;
}

/// <summary>A whole run in progress. Floors are regenerated from the seed, then their saved differences are applied.</summary>
[Serializable]
public sealed class PrototypeSaveData
{
    public int Version = 1;
    public string LastPlayedUtc;
    public int RunSeed;
    public int Floor;
    public float PlayerX;
    public float PlayerZ;
    public int Health;
    public int Strength;
    public int Level;
    public int Experience;
    public int MaxHealth;
    public List<string> KnownPotions = new();
    public List<string> KnownRings = new();
    public List<int> TalentRanks = new();
    public float HungerMovingTime;
    public int Score;
    public float ElapsedSeconds;
    public int DeepestFloor;
    public int Gold;
    /// <summary>PrototypeHeroClass and PrototypeSubclass values (0 = Hunter / none, so older saves load as before).</summary>
    public int HeroClass;
    public int Subclass;
    public bool SubclassUnlocked;
    public List<PrototypeItemSave> Inventory = new();
    public List<string> KnownScrolls = new();
    public List<PrototypeFloorSave> Floors = new();
    public List<PrototypeQuestSave> Quests = new();

    public DateTime LastPlayedLocal =>
        DateTime.TryParse(LastPlayedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
            ? time.ToLocalTime()
            : DateTime.MinValue;
}

/// <summary>
/// Reads and writes the three game-in-progress slots as JSON in Application.persistentDataPath
/// (slot 1 keeps the old single-slot file name, so an existing save shows up there). The main
/// menu picks `ActiveSlot`; saving, deleting on death and continuing all use that slot.
/// Kept separate from gameplay; PrototypeDungeonRun builds and applies the data.
/// </summary>
public static class PrototypeSaveSystem
{
    public const int SlotCount = 3;
    private static PrototypeSaveData pendingContinue;

    /// <summary>The slot the current run saves to (0-based).</summary>
    public static int ActiveSlot { get; set; }

    private static string SlotPath(int slot) =>
        Path.Combine(Application.persistentDataPath, slot <= 0 ? "game_in_progress.json" : $"game_in_progress_{slot + 1}.json");

    public static bool HasSave(int slot) => File.Exists(SlotPath(slot));

    public static void Save(PrototypeSaveData data)
    {
        data.LastPlayedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        try
        {
            File.WriteAllText(SlotPath(ActiveSlot), JsonUtility.ToJson(data));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not save the game in progress: {exception.Message}");
        }
    }

    public static PrototypeSaveData Load(int slot)
    {
        if (!HasSave(slot)) return null;
        try
        {
            return JsonUtility.FromJson<PrototypeSaveData>(File.ReadAllText(SlotPath(slot)));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not read the game in progress: {exception.Message}");
            return null;
        }
    }

    /// <summary>Deletes the active slot's save (a finished run).</summary>
    public static void Delete() => Delete(ActiveSlot);

    public static void Delete(int slot)
    {
        try
        {
            if (HasSave(slot)) File.Delete(SlotPath(slot));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not delete the game in progress: {exception.Message}");
        }
    }

    /// <summary>Main menu sets this before loading the gameplay scene; the run consumes it once.</summary>
    public static void RequestContinue(PrototypeSaveData data) => pendingContinue = data;

    public static PrototypeSaveData ConsumeContinue()
    {
        var data = pendingContinue;
        pendingContinue = null;
        return data;
    }
}
