using UnityEngine;

/// <summary>
/// Cave Spinner: once its bite has poisoned the hero it scuttles off, trailing sticky webs, and
/// comes back when the poison has run its course.
/// </summary>
public sealed class PrototypeSpinnerEnemy : PrototypeEnemy
{
    [SerializeField, Range(0f, 1f)] private float webChance = 0.5f;

    private Vector2Int lastCell;

    protected override bool IsFleeing => HeroStatuses != null && HeroStatuses.Has(PrototypeStatusEffectType.Poisoned) && HeroIsWithin(8f);

    protected override void Update()
    {
        base.Update();
        if (!IsAlive || Player == null) return;
        var cell = PrototypeLevelGenerator.WorldToGrid(transform.position);
        if (cell == lastCell) return;
        var left = lastCell;
        lastCell = cell;
        if (!IsAwake || !IsFleeing || Random.value >= webChance || !IsWalkableCell(left)) return;
        if (left != PrototypeLevelGenerator.WorldToGrid(Player.transform.position)) PrototypeWeb.Create(transform.parent, left);
    }
}
