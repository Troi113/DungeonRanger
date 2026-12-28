using UnityEngine;

/// <summary>
/// Wand of Poison: poisons every creature in the cell it lands in for 5 + level seconds (1 damage per
/// second), and bursts into a toxic gas cloud like a toxic gas trap, on a creature or a wall alike
/// (adapted from Pixel Dungeon; original code).
/// </summary>
public sealed class PrototypePoisonWand : PrototypeBoltWand
{
    public override string Id => PrototypeWands.Poison;
    public override string Name => "Wand of Poison";
    public override string Description => "Shoots a glob of venom straight ahead. It poisons the creature it hits and bursts into a cloud of toxic gas wherever it lands. Keep your distance.";
    public override Color Color => new(0.45f, 0.85f, 0.2f);
    public override void BuildModel(Transform parent) => PrototypeWandModel.Poison(parent);

    public override void Impact(int level, PrototypeEnemy enemy, Vector3 point, Vector3 lastFree)
    {
        var gasAt = enemy != null ? enemy.transform.position : lastFree;
        var cell = PrototypeLevelGenerator.WorldToGrid(gasAt);
        var poisoned = 0;
        foreach (var target in EnemiesInCell(cell, enemy))
        {
            PrototypeEnemyPoison.Apply(target, 5 + level);
            PrototypeGameLog.Add($"The {target.DisplayName} is poisoned.");
            poisoned++;
        }
        // The glob bursts into a toxic cloud the size of a toxic gas trap's, on an enemy or a wall alike.
        var floor = Object.FindAnyObjectByType<PrototypeDungeonRun>()?.Floor ?? 1;
        PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.ToxicGas, gasAt, PrototypeToxicGasTrap.CloudSize(floor));
        PrototypeGameLog.Add(poisoned > 0 ? "The venom bursts into a cloud of toxic gas!" : "The glob bursts into a cloud of toxic gas!");
        CellBurst(cell, new Color(0.45f, 0.95f, 0.2f));
    }

    public override void BuildBolt(PrototypeWandBolt bolt)
    {
        bolt.AddBall("Glob", Vector3.zero, 0.42f, PrototypeWandBolt.Additive("venom core", new Color(0.55f, 1f, 0.3f, 1f)));
        bolt.AddBall("Haze", Vector3.zero, 0.75f, PrototypeWandBolt.Additive("venom haze", new Color(0.3f, 0.75f, 0.1f, 0.4f)));
        bolt.AddTrail(new Color(0.4f, 0.9f, 0.2f, 0.7f), 0.35f, 0.22f);
        bolt.AddGlow(Color, 1.2f, 4f);
    }
}
