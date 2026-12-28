using UnityEngine;

/// <summary>Coins on the floor, collected by walking over them.</summary>
public sealed class PrototypeGoldPile : MonoBehaviour
{
    private static readonly Color Coin = new(1f, 0.76f, 0.2f);

    public int Amount { get; private set; }
    /// <summary>Order among the floor's generated piles, or -1 for dropped gold.</summary>
    public int GeneratedIndex { get; set; } = -1;
    public bool IsTaken { get; private set; }

    public static PrototypeGoldPile Create(Transform floor, Vector3 position, int amount)
    {
        var pile = new GameObject("Gold_Pile");
        pile.transform.SetParent(floor, false);
        pile.transform.position = new Vector3(position.x, 0f, position.z);
        var area = pile.AddComponent<BoxCollider>();
        area.isTrigger = true;
        area.center = Vector3.up;
        area.size = new Vector3(2f, 2f, 2f);

        // More coins for bigger piles.
        var paint = PrototypeModelPaint.Get(Coin, Coin * 0.35f, 0.7f);
        var coins = Mathf.Clamp(4 + amount / 15, 4, 14);
        for (var i = 0; i < coins; i++)
        {
            var angle = i * 137.5f * Mathf.Deg2Rad;
            var distance = 0.14f * Mathf.Sqrt(i) * 1.6f;
            var height = 0.08f + 0.09f * Mathf.Max(0, coins / 3 - i);
            PrototypeModelPaint.Part(pile.transform, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance),
                new Vector3(0.48f, 0.04f, 0.48f), paint, Quaternion.Euler(i % 3 * 9f, i * 40f, i % 2 * 11f));
        }
        PrototypeGlowPulse.Add(pile, null, Coin, 0f, 1.3f, 3.2f, new Vector3(0f, 1f, 0f));

        var gold = pile.AddComponent<PrototypeGoldPile>();
        gold.Amount = Mathf.Max(1, amount);
        return gold;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsTaken) return;
        var purse = other.GetComponentInParent<PrototypeGold>();
        if (purse == null || (purse.TryGetComponent<PrototypePlayerStats>(out var stats) && stats.IsDead)) return;
        purse.Add(Amount);
        PrototypeCombatSounds.Coins();
        PrototypeGameLog.Add($"You pick up {Amount} gold.");
        PrototypeFloatingText.Say(transform.position + Vector3.up * 1.6f, $"+{Amount} gold", Coin);
        Remove();
    }

    /// <summary>Takes the pile off the floor (picked up now, or in the saved game).</summary>
    public void Remove()
    {
        IsTaken = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
