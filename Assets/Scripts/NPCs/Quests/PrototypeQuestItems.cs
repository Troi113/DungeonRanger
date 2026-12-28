using System.Collections.Generic;
using UnityEngine;

/// <summary>Things that only matter to a quest: they stack, cannot be sold or stolen, and do nothing on their own.</summary>
public static class PrototypeQuestItems
{
    public const string Rose = "dried_rose";
    public const string RatSkull = "rat_skull";
    public const string CorpseDust = "corpse_dust";
    public const string RotberrySeed = "rotberry_seed";
    public const string PhantomFish = "phantom_fish";
    public const string DarkGold = "dark_gold";
    public const string BatFang = "bat_fang";

    private static readonly Dictionary<string, (string name, Color color, string text)> All = new()
    {
        [Rose] = ("Dried Rose", new Color(0.75f, 0.2f, 0.3f), "Its colour is long gone, but someone cared for it."),
        [RatSkull] = ("Giant Rat Skull", new Color(0.85f, 0.82f, 0.68f), "It still smells. Proof that the fetid rat is dead."),
        [CorpseDust] = ("Corpse Dust", new Color(0.55f, 0.55f, 0.5f), "Cold to the touch. The dead want it back."),
        [RotberrySeed] = ("Rotberry Seed", new Color(0.6f, 0.15f, 0.2f), "A poisonous plant's seed. Prized by wandmakers."),
        [PhantomFish] = ("Phantom Fish", new Color(0.5f, 0.8f, 0.85f), "You can see right through it."),
        [DarkGold] = ("Dark Gold Ore", new Color(0.45f, 0.32f, 0.5f), "Rare metal that only shows its shine underground."),
        [BatFang] = ("Vampire Bat Fang", new Color(0.9f, 0.88f, 0.8f), "Hollow, sharp, and still a little red.")
    };

    public static bool IsQuestItem(string itemId) => itemId != null && All.ContainsKey(itemId);
    public static string NameOf(string itemId) => All[itemId].name;
    public static Color ColorOf(string itemId) => All[itemId].color;
    public static string Description(string itemId) => All[itemId].text + "\nSomeone asked for this.";

    public static int Count(PrototypeInventory inventory, string itemId)
    {
        var count = 0;
        for (var i = 0; i < inventory.Capacity; i++)
            if (inventory.GetSlot(i) is { } item && item.ItemId == itemId) count += item.Quantity;
        return count;
    }

    public static void Take(PrototypeInventory inventory, string itemId, int count)
    {
        for (var i = 0; i < count; i++) if (!inventory.TryConsume(itemId)) return;
    }
}
