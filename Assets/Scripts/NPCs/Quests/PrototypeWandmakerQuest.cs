using System.Collections.Generic;
using UnityEngine;

/// <summary>Old Wandmaker (prison): needs a dangerous ingredient and pays with one of two wands.</summary>
public sealed class PrototypeWandmakerQuest : PrototypeQuest
{
    private const int Dust = 0, Berry = 1;
    private const int WraithsForDust = 3;
    private const int GasFromBerry = 140;
    private const int PiranhasWithFish = 2;

    public override string Id => "wandmaker";
    public override string GiverName => "the old wandmaker";
    public override string GiverModel => "wandmaker";
    public override Color GiverLight => new(0.8f, 0.7f, 1f);
    protected override int EarliestFloor => 7;
    protected override int VariantCount => 3;

    private string Ingredient => Variant switch { Dust => PrototypeQuestItems.CorpseDust, Berry => PrototypeQuestItems.RotberrySeed, _ => PrototypeQuestItems.PhantomFish };

    protected override string Request => "Oh! Someone with manners, for once. I make wands, or I did, before my knees gave out. " + Variant switch
    {
        Dust => "I am short of corpse dust. There is some on this floor. The dead are rather attached to it, so be ready to run.",
        Berry => "I need a rotberry seed. One has rooted on this floor. Pick it, then hold your breath and leave quickly.",
        _ => "I need a phantom fish. The piranhas of this floor swallowed the last one. You see the difficulty."
    };

    protected override string Reminder => Variant switch
    {
        Dust => "The corpse dust, dear. Somewhere on this floor. Mind the wraiths.",
        Berry => "No seed yet? Look for something small and red. Do not linger where it lay.",
        _ => "The fish is inside a piranha, I am afraid. They cannot leave the water. You can."
    };

    protected override bool IsDone(PrototypeInventory inventory) => inventory.HasItem(Ingredient);

    protected override void Begin()
    {
        if (Variant != Dust && Variant != Berry)
        {
            // A floor without a big enough pool: the fish simply lies somewhere.
            if (!Run.SummonInWater("piranha", PiranhasWithFish)) Run.PlaceFarAway(Ingredient, 1);
        }
        else Run.PlaceFarAway(Ingredient, 1);
    }

    public override void OnPickedUp(string itemId, PrototypePlayerMovement player)
    {
        if (itemId != Ingredient || Counter != 0) return;
        Counter = 1;
        if (Variant == Dust)
        {
            Run.SummonNear("wraith", player.transform.position, WraithsForDust);
            PrototypeGameUI.ShowNotice("The dead rise to take it back!");
        }
        else if (Variant == Berry)
        {
            PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.ToxicGas, player.transform.position, GasFromBerry);
            PrototypeGameUI.ShowNotice("The plant bursts into toxic gas!");
        }
    }

    public override void OnKill(string mobId, Vector3 at, Transform floorRoot, int floor)
    {
        if (Variant == Dust || Variant == Berry || mobId != "piranha" || Counter != 0) return;
        Counter = 1;
        Drop(floorRoot, at, PrototypeQuestItems.PhantomFish);
    }

    protected override void Reward(PrototypePlayerMovement player, PrototypeQuestGiver giver)
    {
        var random = new System.Random(RewardSeed);
        var first = PrototypeWands.RandomWand(random);
        PrototypeInventoryItem second;
        do second = PrototypeWands.RandomWand(random); while (second.ItemId == first.ItemId);
        OfferChoice(player, giver, "Splendid! And all your fingers, too. I have two wands left. One is yours.", "Point it away from yourself. Good luck, dear.",
            new List<PrototypeInventoryItem> { Fine(first), Fine(second) }, Ingredient);
    }
}
