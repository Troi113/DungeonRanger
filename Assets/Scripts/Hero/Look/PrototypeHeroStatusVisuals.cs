using UnityEngine;

/// <summary>
/// Presentation only: a visible effect on the ranger for every buff and debuff while it lasts,
/// so the state reads in the world and not only on the HUD tags. One small particle emitter per
/// effect (built once, switched on and off; no per-frame allocation); Burning and Healing also
/// glow. Invisibility already fades the model (PrototypeHeroModel).
///   Burning   flames + orange light        Poisoned  green bubbles rising
///   Toxic     yellow-green gas puffs       Paralyzed yellow sparks crackling
///   Gripped   dark ring at the feet        Bleeding  red drops falling
///   Oozed     dark ooze dripping           Slowed    slow blue motes
///   Crippled  grey dust at the legs        Barkskin  brown bark flakes circling
///   Invisible faint shimmer                Healing   green sparkles + soft light
///   Hungry    a few amber motes at the belly   Famished (Starving) dark purple wisps
/// </summary>
public sealed class PrototypeHeroStatusVisuals : MonoBehaviour
{
    [SerializeField] private float heroHeight = 3.6f;

    private enum Fx { Burning, Poisoned, Toxic, Paralyzed, Gripped, Bleeding, Oozed, Slowed, Crippled, Barkskin, Invisible, Healing, Hungry, Famished, Count }

    private PrototypeStatusEffects statuses;
    private PrototypeHunger hunger;
    private PrototypePlayerStats stats;
    private readonly ParticleSystem[] emitters = new ParticleSystem[(int)Fx.Count];
    private readonly bool[] on = new bool[(int)Fx.Count];
    private Light fireLight;
    private Light healLight;
    private static Material additive;
    private static Material alpha;

    private void Start()
    {
        statuses = GetComponent<PrototypeStatusEffects>();
        hunger = GetComponent<PrototypeHunger>();
        stats = GetComponent<PrototypePlayerStats>();
        additive = additive != null ? additive : PrototypeDoorFire.ParticleMaterial("Hero Status Glow", true);
        alpha = alpha != null ? alpha : PrototypeDoorFire.ParticleMaterial("Hero Status Smoke", false);
        var h = heroHeight;
        // color, size, life, rate, radius, height band, center height above the feet, rise speed, additive, gravity[, noise, orbit]
        Make(Fx.Burning, new Color(1f, 0.55f, 0.15f), 0.35f, 0.7f, 40f, 0.45f, h * 0.7f, h * 0.45f, 2.5f, true, 0f);
        Make(Fx.Poisoned, new Color(0.35f, 0.95f, 0.25f), 0.18f, 1.1f, 10f, 0.5f, h * 0.5f, h * 0.4f, 1.2f, true, 0f);
        Make(Fx.Toxic, new Color(0.65f, 0.75f, 0.2f, 0.55f), 0.8f, 1.6f, 8f, 0.7f, h * 0.4f, h * 0.55f, 0.4f, false, 0f);
        Make(Fx.Paralyzed, new Color(1f, 0.95f, 0.4f), 0.12f, 0.2f, 30f, 0.55f, h * 0.8f, h * 0.5f, 0f, true, 0f, 4f);
        Make(Fx.Gripped, new Color(0.2f, 0.17f, 0.14f, 0.8f), 0.3f, 0.8f, 18f, 0.7f, 0.05f, 0.1f, 0f, false, 0f);
        Make(Fx.Bleeding, new Color(0.75f, 0.03f, 0.03f), 0.14f, 0.7f, 8f, 0.35f, h * 0.4f, h * 0.55f, 0f, false, 1.2f);
        Make(Fx.Oozed, new Color(0.15f, 0.25f, 0.08f, 0.9f), 0.2f, 0.8f, 10f, 0.4f, h * 0.5f, h * 0.6f, 0f, false, 0.9f);
        Make(Fx.Slowed, new Color(0.45f, 0.6f, 1f), 0.2f, 1.8f, 10f, 0.7f, h * 0.7f, h * 0.45f, 0.15f, true, 0f);
        Make(Fx.Crippled, new Color(0.55f, 0.5f, 0.45f, 0.6f), 0.35f, 0.9f, 10f, 0.45f, h * 0.15f, h * 0.15f, 0.3f, false, 0f);
        Make(Fx.Barkskin, new Color(0.5f, 0.33f, 0.15f), 0.2f, 1.2f, 12f, 0.75f, h * 0.7f, h * 0.45f, 0.2f, false, 0f, 0f, 1.5f);
        Make(Fx.Invisible, new Color(0.7f, 0.85f, 1f, 0.5f), 0.12f, 1f, 8f, 0.5f, h * 0.8f, h * 0.45f, 0.3f, true, 0f);
        Make(Fx.Healing, new Color(0.45f, 1f, 0.5f), 0.2f, 1f, 18f, 0.55f, h * 0.7f, h * 0.4f, 1.6f, true, 0f);
        Make(Fx.Hungry, new Color(0.95f, 0.7f, 0.25f), 0.14f, 1.2f, 3f, 0.3f, h * 0.15f, h * 0.45f, 0.4f, true, 0f);
        Make(Fx.Famished, new Color(0.3f, 0.12f, 0.35f, 0.6f), 0.6f, 1.6f, 7f, 0.5f, h * 0.5f, h * 0.45f, 0.5f, false, 0f);
        fireLight = MakeLight("Hero_Burn_Light", new Color(1f, 0.5f, 0.18f), 7f);
        healLight = MakeLight("Hero_Heal_Light", new Color(0.4f, 1f, 0.5f), 5f);
    }

    private void LateUpdate()
    {
        if (statuses == null) return;
        var dead = stats != null && stats.IsDead;
        var state = hunger != null ? hunger.State : PrototypeHungerState.Satiated;
        Set(Fx.Burning, !dead && statuses.Has(PrototypeStatusEffectType.Burning));
        Set(Fx.Poisoned, !dead && statuses.Has(PrototypeStatusEffectType.Poisoned));
        Set(Fx.Toxic, !dead && statuses.Has(PrototypeStatusEffectType.Toxic));
        Set(Fx.Paralyzed, !dead && statuses.Has(PrototypeStatusEffectType.Paralyzed));
        Set(Fx.Gripped, !dead && statuses.Has(PrototypeStatusEffectType.Gripped));
        Set(Fx.Bleeding, !dead && statuses.Has(PrototypeStatusEffectType.Bleeding));
        Set(Fx.Oozed, !dead && statuses.Has(PrototypeStatusEffectType.Oozed));
        Set(Fx.Slowed, !dead && statuses.Has(PrototypeStatusEffectType.Slowed));
        Set(Fx.Crippled, !dead && statuses.Has(PrototypeStatusEffectType.Crippled));
        Set(Fx.Barkskin, !dead && statuses.Has(PrototypeStatusEffectType.Barkskin));
        Set(Fx.Invisible, !dead && statuses.Has(PrototypeStatusEffectType.Invisible));
        Set(Fx.Healing, !dead && statuses.Has(PrototypeStatusEffectType.Healing));
        Set(Fx.Hungry, !dead && state == PrototypeHungerState.Hungry);
        Set(Fx.Famished, !dead && state == PrototypeHungerState.Starving);

        var flicker = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, 0.5f);
        fireLight.enabled = on[(int)Fx.Burning];
        fireLight.intensity = 2.2f * flicker;
        healLight.enabled = on[(int)Fx.Healing];
        healLight.intensity = 1.2f + 0.4f * Mathf.Sin(Time.time * 4f);
    }

    private void Set(Fx fx, bool active)
    {
        var index = (int)fx;
        if (on[index] == active) return;
        on[index] = active;
        if (active) emitters[index].Play();
        else emitters[index].Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Make(Fx fx, Color color, float size, float life, float rate, float radius, float height, float center,
        float rise, bool additiveBlend, float gravity, float noise = 0f, float orbit = 0f)
    {
        var obj = new GameObject($"Hero_Status_{fx}");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = Vector3.up * (center - 1f); // the player root sits 1 above the feet
        var particles = obj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startSpeed = 0f;
        main.startColor = color;
        main.gravityModifier = gravity;
        // Orbiting effects (bark) move with the ranger; the rest trail behind in the world.
        main.simulationSpace = orbit > 0f ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var shape = particles.shape;
        if (fx == Fx.Gripped)
        {
            // A ring on the floor around the feet.
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(90f, 0f, 0f);
        }
        else
        {
            // A column around the body, `height` tall, centered on `center`.
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 2f, height, radius * 2f);
        }
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        // Every velocity curve must use the same mode (two constants), orbital ones too.
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(orbit, orbit);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, 1f);
        if (noise > 0f)
        {
            var jitter = particles.noise;
            jitter.enabled = true;
            jitter.strength = noise;
            jitter.frequency = 3f;
        }
        var sizeOverLife = particles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, additiveBlend
            ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f))
            : new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.3f)));
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }
        };
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = additiveBlend ? additive : alpha;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        emitters[(int)fx] = particles;
    }

    private Light MakeLight(string lightName, Color color, float range)
    {
        var light = new GameObject(lightName).AddComponent<Light>();
        light.transform.SetParent(transform, false);
        light.transform.localPosition = Vector3.up * 1.2f;
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.shadows = LightShadows.None;
        light.enabled = false;
        return light;
    }
}
