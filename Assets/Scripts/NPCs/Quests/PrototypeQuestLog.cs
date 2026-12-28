using System.Collections.Generic;
using UnityEngine;

/// <summary>The run's quests. A new quest only needs a line in Initialize.</summary>
public sealed class PrototypeQuestLog
{
    private readonly List<PrototypeQuest> quests = new();

    /// <summary>The run in progress.</summary>
    public static PrototypeQuestLog Current { get; private set; }

    public void Initialize(PrototypeDungeonRun run, int runSeed)
    {
        Current = this;
        quests.Clear();
        quests.Add(new PrototypeGhostQuest());
        quests.Add(new PrototypeWandmakerQuest());
        quests.Add(new PrototypeBlacksmithQuest());
        for (var i = 0; i < quests.Count; i++) quests[i].Initialize(run, runSeed + 60601 + i * 7919);
    }

    /// <summary>The quest whose giver should stand on this floor, or null.</summary>
    public PrototypeQuest GiverOn(int floor)
    {
        foreach (var quest in quests) if (quest.Floor == floor && quest.GiverStays) return quest;
        return null;
    }

    public PrototypeQuest Find(string id) => quests.Find(quest => quest.Id == id);

    public void OnKill(string mobId, Vector3 at, Transform floorRoot, int floor)
    {
        foreach (var quest in quests) quest.NotifyKill(mobId, at, floorRoot, floor);
    }

    public void OnPickedUp(string itemId, PrototypePlayerMovement player)
    {
        foreach (var quest in quests) quest.NotifyPickedUp(itemId, player);
    }

    public List<PrototypeQuestSave> Save() => quests.ConvertAll(quest => quest.Save());

    public void Restore(List<PrototypeQuestSave> saved)
    {
        if (saved == null) return;
        foreach (var save in saved) Find(save.Id)?.Restore(save);
    }
}
