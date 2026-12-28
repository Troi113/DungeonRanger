using System.Collections.Generic;
using UnityEngine;

/// <summary>Gnoll Shaman: calls lightning onto the hero, worse for one standing in water.</summary>
public sealed class PrototypeShamanEnemy : PrototypeCasterEnemy
{
    [SerializeField] private float waterMultiplier = 1.5f;

    protected override void Release(Vector3 aim)
    {
        var hero = Player.transform.position;
        if (!HeroIsWithin(Mob.RangedCells + 1f) || !CanSeePlayer()) return;
        PrototypeLightningArc.Draw(new List<Vector3> { transform.position + Vector3.up * 1.6f, hero + Vector3.up * 0.6f });
        PrototypeTrapSounds.Play(PrototypeTrapType.Lightning);
        if (Player.IsTumbling) return;
        var inWater = PrototypeSewerWater.IsWater(hero);
        ResolveHit(Mathf.RoundToInt(RollAttackDamage() * (inWater ? waterMultiplier : 1f)));
    }
}
