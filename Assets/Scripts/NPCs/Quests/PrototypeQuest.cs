using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What is saved of a quest; everything else follows from the run seed.</summary>
[Serializable]
public sealed class PrototypeQuestSave
{
    public string Id;
    public int Stage;
    public int Counter;
}

/// <summary>
/// Base of a request someone in the dungeon makes: who asks, on which floor (seeded), what they
/// say, what has to happen, and the reward. After Pixel Dungeon's Sad Ghost, Old Wandmaker and
/// Troll Blacksmith; the words are our own.
/// </summary>
public abstract class PrototypeQuest
{
    protected enum Progress { NotMet, Asked, Rewarded }

    /// <summary>Fixed for the run, so the offered rewards stay the same however often one asks.</summary>
    protected int RewardSeed { get; private set; }
    protected PrototypeDungeonRun Run { get; private set; }
    protected Progress Stage { get; private set; }
    /// <summary>A number the errand may use to remember what happened.</summary>
    protected int Counter { get; set; }
    protected int Variant { get; private set; }

    public int Floor { get; private set; }

    public abstract string Id { get; }
    public abstract string GiverName { get; }
    public abstract string GiverModel { get; }
    public virtual Color GiverLight => new(1f, 0.82f, 0.5f);
    /// <summary>Whether the giver still stands on their floor.</summary>
    public virtual bool GiverStays => Stage != Progress.Rewarded;

    protected abstract int EarliestFloor { get; }
    protected virtual int FloorChoices => 3;
    protected abstract int VariantCount { get; }

    protected abstract string Request { get; }
    protected abstract string Reminder { get; }
    protected virtual string Goodbye => "Thank you. Go safely.";
    protected virtual string AcceptText => "I will help";

    protected bool IsUnderway => Stage == Progress.Asked;

    protected abstract bool IsDone(PrototypeInventory inventory);
    /// <summary>The hero said yes: put what they are after on the floor.</summary>
    protected abstract void Begin();
    protected abstract void Reward(PrototypePlayerMovement player, PrototypeQuestGiver giver);

    /// <summary>A creature died somewhere (only called while the errand is underway).</summary>
    public virtual void OnKill(string mobId, Vector3 at, Transform floorRoot, int floor) { }
    /// <summary>The hero picked something up (only called while the errand is underway).</summary>
    public virtual void OnPickedUp(string itemId, PrototypePlayerMovement player) { }

    public void Initialize(PrototypeDungeonRun run, int seed)
    {
        Run = run;
        var random = new System.Random(seed);
        Floor = EarliestFloor + random.Next(FloorChoices);
        Variant = random.Next(VariantCount);
        RewardSeed = random.Next();
    }

    public void NotifyKill(string mobId, Vector3 at, Transform floorRoot, int floor)
    {
        if (IsUnderway) OnKill(mobId, at, floorRoot, floor);
    }

    public void NotifyPickedUp(string itemId, PrototypePlayerMovement player)
    {
        if (IsUnderway) OnPickedUp(itemId, player);
    }

    public PrototypeQuestSave Save() => new() { Id = Id, Stage = (int)Stage, Counter = Counter };

    public void Restore(PrototypeQuestSave save)
    {
        Stage = (Progress)save.Stage;
        Counter = save.Counter;
    }

    public void Talk(PrototypePlayerMovement player, PrototypeQuestGiver giver)
    {
        if (Stage == Progress.Rewarded) PrototypeDialogue.Open(GiverName, Goodbye);
        else if (Stage == Progress.NotMet)
            PrototypeDialogue.Open(GiverName, Request, new PrototypeDialogue.Answer(AcceptText, () =>
            {
                Stage = Progress.Asked;
                Begin();
                PrototypeGameLog.Add($"You promised to help {GiverName}.");
            }), new PrototypeDialogue.Answer("Not now"));
        else if (player.TryGetComponent<PrototypeInventory>(out var inventory) && IsDone(inventory)) Reward(player, giver);
        else PrototypeDialogue.Open(GiverName, Reminder);
    }

    protected void Finish(PrototypeQuestGiver giver, string lastWords)
    {
        Stage = Progress.Rewarded;
        PrototypeDialogue.Open(GiverName, lastWords);
        if (!GiverStays && giver != null) giver.Leave();
    }

    /// <summary>One answer per reward; picking it takes `price` away, hands the reward over and ends the quest.</summary>
    protected void OfferChoice(PrototypePlayerMovement player, PrototypeQuestGiver giver, string words, string lastWords,
        IReadOnlyList<PrototypeInventoryItem> rewards, string price, int priceCount = 1)
    {
        var answers = new PrototypeDialogue.Answer[rewards.Count];
        for (var i = 0; i < rewards.Count; i++)
        {
            var reward = rewards[i];
            answers[i] = new PrototypeDialogue.Answer(NameOf(player, reward), () =>
            {
                var inventory = player.GetComponent<PrototypeInventory>();
                if (price != null) PrototypeQuestItems.Take(inventory, price, priceCount);
                Give(player, reward);
                Finish(giver, lastWords);
            }, reward.ItemId);
        }
        PrototypeDialogue.Open(GiverName, words, answers);
    }

    protected static string NameOf(PrototypePlayerMovement player, PrototypeInventoryItem item)
    {
        var names = player.GetComponent<PrototypeScrolls>();
        return names != null ? names.DisplayName(item) : item.ItemId.Replace('_', ' ');
    }

    protected void Give(PrototypePlayerMovement player, PrototypeInventoryItem item)
    {
        PrototypeGameLog.Add($"{char.ToUpperInvariant(GiverName[0])}{GiverName.Substring(1)} gives you {NameOf(player, item)}.");
        if (player.GetComponent<PrototypeInventory>().TryAdd(item)) return;
        var at = player.transform.position;
        PrototypeItemPickup.CreateForItem(Run.CurrentFloorRoot, new Vector3(at.x, 0f, at.z), item);
        PrototypeGameUI.ShowNotice("Your inventory is full! It lies at your feet.");
    }

    protected static void Drop(Transform floorRoot, Vector3 at, string itemId)
    {
        PrototypeItemPickup.CreateForItem(floorRoot, new Vector3(at.x, 0f, at.z), new PrototypeInventoryItem(itemId));
        PrototypeGameUI.ShowNotice($"It dropped: {PrototypeQuestItems.NameOf(itemId)}!");
    }

    /// <summary>A trustworthy version of an item, a little better than what lies around.</summary>
    protected static PrototypeInventoryItem Fine(PrototypeInventoryItem item)
    {
        item.IsCursed = false;
        item.IsIdentified = true;
        item.UpgradeLevel = Mathf.Abs(item.UpgradeLevel) + 1;
        if (PrototypeWands.IsWand(item.ItemId)) item.Charges = PrototypeWands.MaxCharges(item);
        return item;
    }
}
