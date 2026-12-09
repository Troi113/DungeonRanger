using UnityEngine;

/// <summary>A flying caustic glob: hits the ranger (slow + Oozed) or splats on walls.</summary>
public sealed class PrototypeCausticGlob : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float effectSeconds;
    private float life = 4f;
    private PrototypePlayerMovement player;

    public void Launch(Vector3 flightDirection, float flightSpeed, float effectDuration)
    {
        direction = flightDirection;
        speed = flightSpeed;
        effectSeconds = effectDuration;
        player = FindAnyObjectByType<PrototypePlayerMovement>();
        AddTrail();
    }

    /// <summary>Dripping streak of caustic slime behind the glob.</summary>
    private void AddTrail()
    {
        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.32f;
        trail.minVertexDistance = 0.2f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        trail.widthMultiplier = transform.lossyScale.x * 0.9f;
        trail.sharedMaterial = PrototypeGooFx.Particle;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(0.85f, 1f, 0.4f), 0f), new GradientColorKey(new Color(0.25f, 0.55f, 0.08f), 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        var step = speed * Time.deltaTime;
        life -= Time.deltaTime;
        foreach (var hit in Physics.SphereCastAll(transform.position, 0.4f, direction, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var name = hit.collider.name;
            if (!name.StartsWith("Wall_") && name != "Door_Panel" && !name.StartsWith("Frame_")) continue;
            Splat();
            return;
        }
        transform.position += direction * step;
        // Tumbling wobble in flight.
        var wobble = 0.08f * Mathf.Sin(Time.time * 28f);
        var size = transform.localScale.x;
        transform.localScale = new Vector3(size, size * (1f - wobble), size);

        if (player != null)
        {
            var offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < 1.1f * 1.1f)
            {
                var statuses = player.GetComponent<PrototypeStatusEffects>();
                statuses?.Apply(PrototypeStatusEffectType.Oozed, effectSeconds);
                statuses?.Apply(PrototypeStatusEffectType.Slowed, effectSeconds);
                PrototypeGameUI.ShowNotice("Caustic ooze burns and slows you!");
                PrototypeGameFeel.Shake(0.2f, 0.15f);
                Splat();
                return;
            }
        }
        if (life <= 0f) Splat();
    }

    private void Splat()
    {
        PrototypeGameFeel.Sparks(transform.position, new Color(0.55f, 0.95f, 0.2f), 22);
        PrototypeGooFx.Splat(transform.position, 1.3f, transform.parent);
        Destroy(gameObject);
    }
}
