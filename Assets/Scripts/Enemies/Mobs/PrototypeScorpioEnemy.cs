using UnityEngine;

/// <summary>Scorpio: only ever stings from afar, and backs off while it readies the next barb.</summary>
public class PrototypeScorpioEnemy : PrototypeRangedEnemy
{
    [SerializeField] private float comfortCells = 3f;

    protected override bool IsFleeing => !IsAttackReady && HeroIsWithin(comfortCells);

    public override void Configure(PrototypeMobs.MobData data)
    {
        base.Configure(data);
        SetAttackReach(0f);
    }
}
