using UnityEngine;

/// <summary>A marked circle on the floor that fills up, then erupts and hurts the hero if they still stand in it.</summary>
public sealed class PrototypeBossSlam : MonoBehaviour
{
    private const float MarkerHeight = 0.1f;

    private PrototypeEnemy owner;
    private PrototypePlayerMovement player;
    private Transform fill;
    private float radius;
    private float delay;
    private float age;
    private int damage;
    private float stunSeconds;

    public static void Create(PrototypeEnemy boss, PrototypePlayerMovement hero, Vector3 center, float radius, float delay, int damage, float stunSeconds = 0f)
    {
        var marker = new GameObject("Boss_Slam").AddComponent<PrototypeBossSlam>();
        marker.transform.SetParent(boss.transform.parent, false);
        marker.transform.position = new Vector3(center.x, MarkerHeight, center.z);
        marker.owner = boss;
        marker.player = hero;
        marker.radius = radius;
        marker.delay = Mathf.Max(0.1f, delay);
        marker.damage = damage;
        marker.stunSeconds = stunSeconds;
        PrototypeModelPaint.Part(marker.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 2f, 0.01f, radius * 2f), PrototypeGooFx.TelegraphLane);
        marker.fill = PrototypeModelPaint.Part(marker.transform, PrimitiveType.Cylinder, Vector3.up * 0.02f, new Vector3(0.01f, 0.01f, 0.01f), PrototypeGooFx.TelegraphFill);
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        if (owner == null || !owner.IsAlive || player == null) { Destroy(gameObject); return; }
        age += Time.deltaTime;
        var width = radius * 2f * Mathf.Clamp01(age / delay);
        fill.localScale = new Vector3(width, 0.01f, width);
        if (age < delay) return;

        var offset = player.transform.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude <= radius * radius)
        {
            owner.ResolveHit(damage);
            if (stunSeconds > 0f) player.GetComponent<PrototypeStatusEffects>()?.Apply(PrototypeStatusEffectType.Paralyzed, stunSeconds);
        }
        PrototypeGameFeel.Sparks(transform.position + Vector3.up * 0.4f, PrototypeGooFx.EmberColor, 26);
        PrototypeGameFeel.Shake(0.35f, 0.25f);
        PrototypeCombatSounds.Land();
        Destroy(gameObject);
    }
}
