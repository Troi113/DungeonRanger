using UnityEngine;

/// <summary>
/// Straight arrow with swept collision so fast shots cannot skip enemies or walls.
/// Shots at an enemy within one block of the archer can miss: the arrow flies past that enemy.
/// </summary>
public sealed class PrototypeProjectile : PrototypeProjectileBase
{
    private int damage;
    private Vector3 origin;
    private float pointBlankMissChance;
    private PrototypeEnemy missed;

    /// <summary>The ranger's inventory, so hits can train the Spirit Bow.</summary>
    public PrototypeInventory Shooter { get; set; }
    /// <summary>For messages: "arrow", "knife", "arcane bolt".</summary>
    public string Noun { get; set; } = "arrow";
    /// <summary>The shooter's class rules (sneak attacks, armor), if any.</summary>
    public PrototypeHero Hero { get; set; }

    public void Initialize(Vector3 initialDirection, float projectileSpeed, int projectileDamage, float range,
        Vector3 shooterPosition = default, float missChanceWithinOneBlock = 0f)
    {
        origin = shooterPosition;
        pointBlankMissChance = missChanceWithinOneBlock;
        damage = projectileDamage;
        Launch(initialDirection, projectileSpeed, range);
    }

    protected override bool HitOnStep(float distance)
    {
        var closestDistance = float.PositiveInfinity;
        PrototypeEnemy target = null;
        var hitObstacle = false;
        foreach (var collider in Physics.OverlapSphere(transform.position, 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (PrototypeSolids.IsWall(collider))
            {
                target = null;
                hitObstacle = true;
                closestDistance = 0f;
                break;
            }
            var enemy = collider.GetComponentInParent<PrototypeEnemy>();
            if (enemy != null && enemy.IsAlive && enemy != missed) { target = enemy; closestDistance = 0f; }
        }
        foreach (var hit in Physics.SphereCastAll(transform.position, 0.15f, Direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= closestDistance) continue;
            var enemy = hit.collider.GetComponentInParent<PrototypeEnemy>();
            if (enemy == missed) enemy = null;
            var wall = PrototypeSolids.IsWall(hit.collider);
            if ((enemy == null || !enemy.IsAlive) && !wall) continue;
            closestDistance = hit.distance;
            target = enemy;
            hitObstacle = wall && enemy == null;
        }

        if (target != null && RollPointBlankMiss(target))
        {
            // Too close to aim properly: the arrow flies past this enemy and keeps going.
            missed = target;
            PrototypeGameLog.Add($"Your {Noun} misses the {target.DisplayName} at point-blank range.");
            target = null;
            PrototypeGameUI.ShowNotice($"Your {Noun} misses at point-blank range.");
        }

        if (target != null && target.TryEvade())
        {
            // Dodged: the arrow flies past this enemy and keeps going.
            missed = target;
            target = null;
        }

        if (target != null)
        {
            target.TakeDamage(damage * (Hero != null ? Hero.SneakMultiplier(target) : 1), true, Hero != null && Hero.IgnoresArmor);
            PrototypeCombatSounds.ArrowHit();
            PrototypeSpiritBow.OnHit(Shooter, target.transform.position);
            FindAnyObjectByType<PrototypeTalents>()?.OnBowHit(target);
            PrototypeGameFeel.Sparks(transform.position, new Color(0.8f, 0.95f, 1f), 8);
            PrototypeGameFeel.Shake(0.1f, 0.1f);
        }
        if (target == null && hitObstacle) PrototypeGameLog.Add($"Your {Noun} hits a wall.");
        if (target == null && !hitObstacle) return false;
        Destroy(gameObject);
        return true;
    }

    /// <summary>True if the enemy is within one block of where the arrow was shot and the miss roll succeeds.</summary>
    private bool RollPointBlankMiss(PrototypeEnemy enemy)
    {
        if (pointBlankMissChance <= 0f) return false;
        var collider = enemy.GetComponent<Collider>();
        var closest = collider != null ? collider.ClosestPoint(origin) : enemy.transform.position;
        var offset = closest - origin;
        offset.y = 0f;
        return offset.magnitude <= PrototypeLevelGenerator.TileSize && Random.value < pointBlankMissChance;
    }
}
