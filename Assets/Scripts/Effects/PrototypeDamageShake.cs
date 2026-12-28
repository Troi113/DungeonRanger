using UnityEngine;

/// <summary>
/// Presentation only: shakes the camera whenever the ranger loses health, harder for bigger
/// hits (relative to max health). Respects the Screen Shake setting (pause menu), which
/// PrototypeCameraFollow checks.
/// </summary>
[RequireComponent(typeof(PrototypePlayerStats))]
public sealed class PrototypeDamageShake : MonoBehaviour
{
    [SerializeField] private float minStrength = 0.15f;
    [SerializeField] private float maxStrength = 0.55f;
    [SerializeField] private float seconds = 0.2f;

    private PrototypePlayerStats stats;
    private int lastHealth = -1;

    private void Awake()
    {
        stats = GetComponent<PrototypePlayerStats>();
        stats.HealthChanged += OnHealthChanged;
    }

    private void Start() => lastHealth = stats.CurrentHealth;

    private void OnDestroy()
    {
        if (stats != null) stats.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int current, int max)
    {
        var lost = lastHealth >= 0 ? lastHealth - current : 0;
        lastHealth = current;
        if (lost <= 0 || max <= 0) return;
        var share = Mathf.Clamp01(lost / (max * 0.25f));
        PrototypeGameFeel.Shake(Mathf.Lerp(minStrength, maxStrength, share), seconds);
    }
}
