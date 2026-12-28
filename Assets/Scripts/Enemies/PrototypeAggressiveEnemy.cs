using UnityEngine;

/// <summary>
/// A relentless hunter (Sewer Crab, and the piranha in its pool): sleeps and wakes like the rest, but once awake
/// sees farther, strikes faster, and keeps tracking the hero out of sight.
/// </summary>
public class PrototypeAggressiveEnemy : PrototypeEnemy
{
    [SerializeField] private float sightMultiplier = 1.5f;
    [SerializeField] private float fastAttackCooldown = 0.75f;
    [Tooltip("How far (in sight ranges) it keeps tracking the hero out of sight.")]
    [SerializeField] private float pursuitRanges = 2f;

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        MultiplySightRange(sightMultiplier);
        SetAttackCooldown(fastAttackCooldown);
    }

    protected override bool TracksOutOfSight(float squaredDistance, float sightRangeWorld) =>
        squaredDistance <= sightRangeWorld * sightRangeWorld * pursuitRanges * pursuitRanges;
}
