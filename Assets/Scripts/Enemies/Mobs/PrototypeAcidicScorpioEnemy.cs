using UnityEngine;

/// <summary>Acidic Scorpio: whoever strikes it up close is splashed by part of the blow.</summary>
public sealed class PrototypeAcidicScorpioEnemy : PrototypeScorpioEnemy
{
    [SerializeField] private float splashCells = 1.6f;
    [SerializeField, Range(0f, 1f)] private float mostReflected = 0.6f;

    protected override void OnDamageTaken(int damage)
    {
        if (!HeroIsWithin(splashCells)) return;
        var splash = Random.Range(0, Mathf.CeilToInt(damage * mostReflected) + 1);
        if (splash <= 0) return;
        PrototypeGameLog.Add("Acid splashes back at you!");
        Player.GetComponent<PrototypePlayerStats>()?.TakeDamage(splash);
    }
}
