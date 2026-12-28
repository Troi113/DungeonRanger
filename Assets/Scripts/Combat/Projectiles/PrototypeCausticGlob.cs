using UnityEngine;

/// <summary>A flying caustic glob: hits the ranger (slow + Oozed) or splats on walls.</summary>
public sealed class PrototypeCausticGlob : PrototypeProjectileBase
{
    private const float LifeSeconds = 4f;

    private float effectSeconds;
    private PrototypePlayerMovement player;

    public void Throw(Vector3 flightDirection, float flightSpeed, float effectDuration)
    {
        Launch(flightDirection, flightSpeed, flightSpeed * LifeSeconds);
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

    protected override bool HitOnStep(float step)
    {
        foreach (var hit in Physics.SphereCastAll(transform.position, 0.4f, Direction, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!PrototypeSolids.IsWall(hit.collider) && !hit.collider.name.StartsWith("Frame_")) continue;
            Splat();
            return true;
        }
        return false;
    }

    protected override bool HitAfterStep()
    {
        // Tumbling wobble in flight.
        var wobble = 0.08f * Mathf.Sin(Time.time * 28f);
        var size = transform.localScale.x;
        transform.localScale = new Vector3(size, size * (1f - wobble), size);

        if (player == null) return false;
        var offset = player.transform.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude >= 1.1f * 1.1f) return false;
        var statuses = player.GetComponent<PrototypeStatusEffects>();
        statuses?.Apply(PrototypeStatusEffectType.Oozed, effectSeconds);
        statuses?.Apply(PrototypeStatusEffectType.Slowed, effectSeconds);
        PrototypeGameUI.ShowNotice("Caustic ooze burns and slows you!");
        PrototypeGameFeel.Shake(0.2f, 0.15f);
        Splat();
        return true;
    }

    protected override void OnRangeEnd() => Splat();

    private void Splat()
    {
        PrototypeGameFeel.Sparks(transform.position, new Color(0.55f, 0.95f, 0.2f), 22);
        PrototypeGooFx.Splat(transform.position, 1.3f, transform.parent);
        Destroy(gameObject);
    }
}
