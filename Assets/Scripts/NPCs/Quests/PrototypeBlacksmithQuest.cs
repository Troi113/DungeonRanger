using System.Collections.Generic;
using UnityEngine;

/// <summary>Troll Blacksmith (caves): wants ore or a bat's fang, then once forges two of the same thing into a better one.</summary>
public sealed class PrototypeBlacksmithQuest : PrototypeQuest
{
    private const int Ore = 0;
    private const int OreNeeded = 5;
    private const int Paid = 1;

    public override string Id => "blacksmith";
    public override string GiverName => "the troll blacksmith";
    public override string GiverModel => "blacksmith";
    public override Color GiverLight => new(1f, 0.55f, 0.25f);
    public override bool GiverStays => true;
    protected override int EarliestFloor => 12;
    protected override int VariantCount => 2;

    protected override string Request => Variant == Ore
        ? $"Hey, small one! You have legs, I have a forge. Bring me {OreNeeded} lumps of dark gold from this floor and I make something good for you."
        : "Hey, small one! Bats keep me awake. Kill one on this floor and bring me a fang, so I know. Then I make something good for you.";

    protected override string Reminder => Variant == Ore
        ? $"{OreNeeded} lumps, I said. Dark gold. It lies around on this floor. Count them!"
        : "I still hear wings. Bring a fang!";

    protected override string Goodbye => "Busy now. Go hit something with it!";
    protected override string AcceptText => "Deal";

    protected override bool IsDone(PrototypeInventory inventory) => Counter == Paid ||
        (Variant == Ore ? PrototypeQuestItems.Count(inventory, PrototypeQuestItems.DarkGold) >= OreNeeded : inventory.HasItem(PrototypeQuestItems.BatFang));

    protected override void Begin()
    {
        if (Variant == Ore) Run.PlaceFarAway(PrototypeQuestItems.DarkGold, OreNeeded);
        else Run.SummonFarAway(PrototypeRegionMobs.Bat.Id);
    }

    public override void OnKill(string mobId, Vector3 at, Transform floorRoot, int floor)
    {
        if (Variant == Ore || floor != Floor || Counter != 0 || mobId != PrototypeRegionMobs.Bat.Id) return;
        Counter = -1; // dropped, not yet delivered
        Drop(floorRoot, at, PrototypeQuestItems.BatFang);
    }

    protected override void Reward(PrototypePlayerMovement player, PrototypeQuestGiver giver)
    {
        var inventory = player.GetComponent<PrototypeInventory>();
        if (Counter != Paid)
        {
            Counter = Paid;
            if (Variant == Ore) PrototypeQuestItems.Take(inventory, PrototypeQuestItems.DarkGold, OreNeeded);
            else PrototypeQuestItems.Take(inventory, PrototypeQuestItems.BatFang, 1);
        }
        var answers = new List<PrototypeDialogue.Answer>();
        foreach (var (better, other) in Pairs(inventory))
        {
            var item = inventory.GetSlot(better);
            answers.Add(new PrototypeDialogue.Answer($"Two of {NameOf(player, item)}", () => Forge(player, giver, better, other), item.ItemId));
        }
        if (answers.Count == 0)
        {
            PrototypeDialogue.Open(GiverName, "Good! Now bring me two of the same weapon, armor, wand or ring. I beat them into one, stronger. Nothing cursed, and nothing you do not know yourself!");
            return;
        }
        answers.Add(new PrototypeDialogue.Answer("Let me think about it"));
        PrototypeDialogue.Open(GiverName, "Good! Two become one, and better than both. I do this once. Which?", answers.ToArray());
    }

    private void Forge(PrototypePlayerMovement player, PrototypeQuestGiver giver, int better, int other)
    {
        var inventory = player.GetComponent<PrototypeInventory>();
        var item = inventory.GetSlot(better);
        inventory.RemoveAt(other);
        item.UpgradeLevel++;
        if (PrototypeWands.IsWand(item.ItemId)) item.Charges = PrototypeWands.MaxCharges(item);
        inventory.SetSlot(better, item);
        PrototypeGameFeel.Sparks(giver.transform.position + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.2f), 40);
        PrototypeGameLog.Add($"The troll forges {NameOf(player, item)}.");
        Finish(giver, $"Ha! Look at it. {NameOf(player, item)}. Best work this week.");
    }

    /// <summary>Slots of two known, uncursed pieces of the same kind; the better one first (a worn one wins a tie).</summary>
    private static IEnumerable<(int better, int other)> Pairs(PrototypeInventory inventory)
    {
        var best = new Dictionary<string, (int first, int second)>();
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var item = inventory.GetSlot(i);
            if (item == null || item.IsCursed || !item.IsIdentified || !PrototypeItemCatalog.CanLeaveInventory(item.ItemId) || !IsForgeable(item.ItemId)) continue;
            if (!best.TryGetValue(item.ItemId, out var pair)) { best[item.ItemId] = (i, -1); continue; }
            if (item.UpgradeLevel > inventory.GetSlot(pair.first).UpgradeLevel) pair = (i, pair.first);
            else if (pair.second < 0 || item.UpgradeLevel > inventory.GetSlot(pair.second).UpgradeLevel) pair.second = i;
            best[item.ItemId] = pair;
        }
        foreach (var pair in best.Values) if (pair.second >= 0) yield return pair;
    }

    private static bool IsForgeable(string id) =>
        PrototypeMeleeWeapons.TryGet(id, out _) || PrototypeArmors.TryGet(id, out _) || PrototypeWands.IsWand(id) || PrototypeRings.IsRing(id);
}
