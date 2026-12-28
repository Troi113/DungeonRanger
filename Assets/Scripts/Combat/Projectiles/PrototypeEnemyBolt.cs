using UnityEngine;

/// <summary>
/// A glowing bolt shot at the hero by a ranged enemy or a boss. Flies straight at chest height,
/// breaks on walls and closed doors, and hits through its shooter's own rules (dodging, armor,
/// status effects). Can also root the hero for a moment (the Turnkey's chain).
/// </summary>
public sealed class PrototypeEnemyBolt : PrototypeProjectileBase
{
    [SerializeField] private float speed = 13f;
    [SerializeField] private float hitRadius = 0.95f;
    [SerializeField] private float maxDistance = 34f;

    private const float FlightHeight = 1.3f;

    private PrototypeEnemy shooter;
    private PrototypePlayerMovement target;
    private int damage;
    private float rootSeconds;
    private Color color;

    public static void Fire(PrototypeEnemy from, PrototypePlayerMovement at, Vector3 direction, int damage, Color color,
        float rootSeconds = 0f, float size = 0.5f)
    {
        direction.y = 0f;
        if (from == null || at == null || direction.sqrMagnitude < 0.0001f) return;
        var bolt = new GameObject("Enemy_Bolt");
        bolt.transform.SetParent(from.transform.parent, false);
        var start = from.transform.position;
        bolt.transform.position = new Vector3(start.x, FlightHeight, start.z);
        bolt.transform.rotation = Quaternion.LookRotation(direction);
        PrototypeModelPaint.Part(bolt.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(size, size, size * 1.7f),
            PrototypeModelPaint.Get(color, color * 1.8f, 0.6f));
        var light = bolt.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 5f;
        light.intensity = 1.6f;
        light.shadows = LightShadows.None;

        var behaviour = bolt.AddComponent<PrototypeEnemyBolt>();
        behaviour.shooter = from;
        behaviour.target = at;
        behaviour.Launch(direction, behaviour.speed, behaviour.maxDistance);
        behaviour.damage = damage;
        behaviour.rootSeconds = rootSeconds;
        behaviour.color = color;
    }

    protected override bool HitOnStep(float step)
    {
        if (target == null) { Destroy(gameObject); return true; }
        if (!PrototypeSolids.Blocks(transform.position, Direction, step + 0.2f)) return false;
        Burst();
        return true;
    }

    protected override bool HitAfterStep()
    {
        var offset = target.transform.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > hitRadius * hitRadius) return false;
        // A shooter that died meanwhile can no longer resolve its hit; the bolt just fizzles.
        var canHurt = shooter != null && shooter.IsAlive;
        if (canHurt && target.IsTumbling) return false;
        if (canHurt)
        {
            shooter.ResolveHit(damage);
            if (rootSeconds > 0f) target.GetComponent<PrototypeStatusEffects>()?.Apply(PrototypeStatusEffectType.Gripped, rootSeconds);
        }
        Burst();
        return true;
    }

    private void Burst()
    {
        PrototypeGameFeel.Sparks(transform.position, color, 8);
        Destroy(gameObject);
    }
}
