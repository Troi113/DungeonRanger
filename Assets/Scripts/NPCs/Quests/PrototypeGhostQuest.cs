using System.Collections.Generic;
using UnityEngine;

/// <summary>Sad Ghost (sewers): wants a rose found, a fetid rat dead, or a curse broken, and leaves a weapon or armor behind.</summary>
public sealed class PrototypeGhostQuest : PrototypeQuest
{
    private const int FindRose = 0, KillRat = 1;
    private const float RoseChancePerKill = 0.2f;

    public override string Id => "ghost";
    public override string GiverName => "the sad ghost";
    public override string GiverModel => "ghost";
    public override Color GiverLight => new(0.6f, 0.85f, 1f);
    protected override int EarliestFloor => 2;
    protected override int VariantCount => 3;

    protected override string Request => Variant switch
    {
        FindRose => "You... can see me? I fell here long ago. She gave me a rose before I left, and some creature of this floor carried it off. I cannot rest without it.",
        KillRat => "You... can see me? I was a ranger too. A fetid rat was the end of me. It still prowls this floor, foul and fat. Please. Do not breathe near it.",
        _ => "You... can see me? I picked up something cursed, and it wears my shadow now. It walks this floor. Break it, and I am free."
    };

    protected override string Reminder => Variant switch
    {
        FindRose => "The creatures here have my rose. One of them must be carrying it.",
        KillRat => "The rat still lives. I can smell it even now. Strike from afar; every wound lets the gas out.",
        _ => "It is still out there, in my shape. Do not give it time to heal."
    };

    protected override bool IsDone(PrototypeInventory inventory) => Variant switch
    {
        FindRose => inventory.HasItem(PrototypeQuestItems.Rose),
        KillRat => inventory.HasItem(PrototypeQuestItems.RatSkull),
        _ => Counter > 0
    };

    protected override void Begin()
    {
        if (Variant == KillRat) Run.SummonFarAway(PrototypeRareMobs.FetidRat.Id);
        else if (Variant != FindRose) Run.SummonFarAway("curse");
    }

    public override void OnKill(string mobId, Vector3 at, Transform floorRoot, int floor)
    {
        if (Variant == FindRose)
        {
            // More likely with every kill on the ghost's floor. Counter below zero: already dropped.
            if (floor != Floor || Counter < 0 || Random.value >= ++Counter * RoseChancePerKill) return;
            Counter = -1;
            Drop(floorRoot, at, PrototypeQuestItems.Rose);
        }
        else if (Variant == KillRat)
        {
            if (mobId == PrototypeRareMobs.FetidRat.Id) Drop(floorRoot, at, PrototypeQuestItems.RatSkull);
        }
        else if (mobId == "curse")
        {
            Counter = 1;
            PrototypeGameUI.ShowNotice("The curse is broken. The ghost is waiting.");
        }
    }

    protected override void Reward(PrototypePlayerMovement player, PrototypeQuestGiver giver)
    {
        var random = new System.Random(RewardSeed);
        OfferChoice(player, giver, "It is done. I feel light. I will not need these where I am going. Take one.", "Thank you, ranger. I can see the way up now...",
            new List<PrototypeInventoryItem> { Fine(PrototypeItemGenerator.RandomWeapon(random, Floor)), Fine(PrototypeItemGenerator.RandomArmor(random, Floor)) },
            Variant switch { FindRose => PrototypeQuestItems.Rose, KillRat => PrototypeQuestItems.RatSkull, _ => null });
    }
}
