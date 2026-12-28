using UnityEngine;

/// <summary>The hero's purse, plus how much gold the dungeon gives at each depth.</summary>
public sealed class PrototypeGold : MonoBehaviour
{
    public int Amount { get; private set; }

    public void Add(int amount) => Amount += Mathf.Max(0, amount);

    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Amount) return false;
        Amount -= amount;
        return true;
    }

    /// <summary>A thief takes up to `amount`; returns what it got.</summary>
    public int Take(int amount)
    {
        var taken = Mathf.Clamp(amount, 0, Amount);
        Amount -= taken;
        return taken;
    }

    public void Restore(int amount) => Amount = Mathf.Max(0, amount);

    /// <summary>A generated pile: about 15 + 6 per floor, give or take 30% (seeded).</summary>
    public static int PileAmount(int floor, System.Random random) =>
        Mathf.Max(1, Mathf.RoundToInt((15 + floor * 6) * (0.7f + 0.6f * (float)random.NextDouble())));

    /// <summary>What an ordinary enemy carries, when it carries anything.</summary>
    public static int DropAmount(int floor) => Random.Range(4, 10) + floor * 2;
}
