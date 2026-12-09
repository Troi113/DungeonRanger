using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistent high scores: the top runs (death or victory), each with the player's name, saved as
/// JSON in Application.persistentDataPath. The last name typed is remembered (PlayerPrefs). Kept separate from gameplay; the run reports results here.
/// </summary>
public static class PrototypeLeaderboard
{
    [Serializable]
    public sealed class Entry
    {
        public string Name;
        public int Score;
        public int Floor;
        public float Seconds;
        public bool Victory;
        public string DateUtc;

        public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "Ranger" : Name;

        public string DateText => DateTime.TryParse(DateUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d)
            ? d.ToLocalTime().ToString("MMM d, yyyy") : "";
    }

    [Serializable]
    private sealed class Table
    {
        public List<Entry> Entries = new();
    }

    private const string FileName = "leaderboard.json";
    private const int MaxEntries = 10;
    private const string NamePrefKey = "leaderboard.lastName";
    public const int MaxNameLength = 16;
    private static Table cache;

    /// <summary>The most recently recorded run (shown on the game-over and victory screens).</summary>
    public static Entry LastRun { get; private set; }
    public static bool LastRunWasBest { get; private set; }

    private static string PathOnDisk => Path.Combine(Application.persistentDataPath, FileName);

    public static IReadOnlyList<Entry> Entries => Load().Entries;
    public static int BestScore => Load().Entries.Count > 0 ? Load().Entries[0].Score : 0;

    /// <summary>True when the last run made the top 10 (so it can be named).</summary>
    public static bool LastRunOnBoard => LastRun != null && Load().Entries.Contains(LastRun);

    /// <summary>The name typed last time, to prefill the box.</summary>
    public static string LastUsedName => PlayerPrefs.GetString(NamePrefKey, "");

    /// <summary>Puts a name on the last recorded run and saves the table.</summary>
    public static void NameLastRun(string name)
    {
        if (LastRun == null) return;
        name = (name ?? "").Trim();
        if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
        LastRun.Name = name;
        PlayerPrefs.SetString(NamePrefKey, name);
        PlayerPrefs.Save();
        Save(Load());
    }

    /// <summary>Clears every recorded run.</summary>
    public static void Reset()
    {
        cache = new Table();
        LastRun = null;
        Save(cache);
    }

    private static void Save(Table table)
    {
        try
        {
            File.WriteAllText(PathOnDisk, JsonUtility.ToJson(table));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not save the leaderboard: {exception.Message}");
        }
    }

    public static void Record(int score, int floor, float seconds, bool victory)
    {
        var table = Load();
        var previousBest = BestScore;
        LastRun = new Entry
        {
            Score = score,
            Floor = floor,
            Seconds = seconds,
            Victory = victory,
            Name = LastUsedName,
            DateUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        };
        LastRunWasBest = score > previousBest;
        table.Entries.Add(LastRun);
        table.Entries.Sort((a, b) => b.Score.CompareTo(a.Score));
        if (table.Entries.Count > MaxEntries) table.Entries.RemoveRange(MaxEntries, table.Entries.Count - MaxEntries);
        Save(table);
    }

    private static Table Load()
    {
        if (cache != null) return cache;
        cache = new Table();
        try
        {
            if (File.Exists(PathOnDisk)) cache = JsonUtility.FromJson<Table>(File.ReadAllText(PathOnDisk)) ?? new Table();
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not read the leaderboard: {exception.Message}");
        }
        cache.Entries ??= new List<Entry>();
        return cache;
    }

    public static string FormatTime(float seconds)
    {
        var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }
}
