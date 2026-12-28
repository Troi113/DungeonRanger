using UnityEngine;

/// <summary>
/// DM-300 (caves): a mining machine that leaks toxic gas wherever it goes, shakes rocks from the
/// ceiling, and patches itself up with the parts of sprung traps it rolls over.
/// </summary>
public sealed class PrototypeDm300Boss : PrototypeRegionBoss
{
    [SerializeField] private float leakInterval = 1.5f;
    [SerializeField] private int leakAmount = 12;
    [SerializeField] private int repairHealth = 12;
    [SerializeField] private PrototypeRockfallMove rockfall = new();

    private float nextLeak;
    private Vector2Int lastCell;

    protected override PrototypeBossMove[] CreateMoves() => new PrototypeBossMove[] { rockfall };
    public override void Paralyze(float seconds) { }
    protected override int DamageFrom(PrototypeBlobs.Kind kind, int damage) => kind == PrototypeBlobs.Kind.ToxicGas ? 0 : damage;

    protected override void Update()
    {
        base.Update();
        if (PrototypeGameUI.IsGamePaused || !IsAlive || !IsFighting) return;
        if (Time.time >= nextLeak)
        {
            nextLeak = Time.time + leakInterval;
            PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.ToxicGas, transform.position, leakAmount);
        }
        var cell = PrototypeLevelGenerator.WorldToGrid(transform.position);
        if (cell == lastCell) return;
        lastCell = cell;
        if (CurrentHealth >= MaxHealth || !PrototypeTrap.TryGetAt(cell, out var trap) || !trap.IsActivated) return;
        Heal(repairHealth);
        PrototypeGameLog.Add($"{DisplayName} repairs itself with the parts of a trap.");
        PrototypeGameFeel.Sparks(transform.position + Vector3.up, BoltColor, 20);
    }
}
