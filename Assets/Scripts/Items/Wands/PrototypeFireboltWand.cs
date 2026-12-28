using UnityEngine;

/// <summary>
/// Wand of Firebolt: 1..(8 + level^2) damage to every creature in the grid cell it lands in, and fire on
/// that cell (adapted from Pixel Dungeon; original code).
/// </summary>
public sealed class PrototypeFireboltWand : PrototypeBoltWand
{
    public override string Id => PrototypeWands.Firebolt;
    public override string Name => "Wand of Firebolt";
    public override string Description => "Shoots a ball of magical fire straight ahead. It burns the first creature it hits and sets the ground there alight.";
    public override Color Color => new(1f, 0.45f, 0.1f);
    public override void BuildModel(Transform parent) => PrototypeWandModel.Firebolt(parent);

    public override void Impact(int level, PrototypeEnemy enemy, Vector3 point, Vector3 lastFree)
    {
        // The blast fills the whole grid cell (block) it lands in: every creature there is hit.
        var fireAt = enemy != null ? enemy.transform.position : lastFree;
        var cell = PrototypeLevelGenerator.WorldToGrid(fireAt);
        foreach (var target in EnemiesInCell(cell, enemy))
        {
            var damage = Random.Range(1, 8 + level * level + 1);
            PrototypeGameLog.Add($"The firebolt burns the {target.DisplayName} for {damage}.");
            target.TakeBlobDamage(PrototypeBlobs.Kind.Fire, damage);
        }
        PrototypeBlobs.Active?.Seed(PrototypeBlobs.Kind.Fire, fireAt, 4);
        CellBurst(cell, new Color(1f, 0.55f, 0.15f));
    }

    public override void BuildBolt(PrototypeWandBolt bolt)
    {
        bolt.AddBall("Core", Vector3.zero, 0.35f, PrototypeWandBolt.Additive("fire core", new Color(1f, 0.85f, 0.4f, 1f)));
        bolt.AddBall("Flame", new Vector3(0f, 0f, -0.15f), 0.7f, PrototypeWandBolt.Additive("fire glow", new Color(1f, 0.35f, 0.05f, 0.55f)));
        bolt.AddTrail(new Color(1f, 0.45f, 0.1f, 0.8f), 0.45f, 0.18f);
        bolt.AddGlow(new Color(1f, 0.5f, 0.15f), 2.2f, 6f);
    }
}
