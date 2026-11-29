using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A wand's bolt flying straight ahead (Firebolt, Poison, Flock), with swept collision like the
/// ranger's arrows: it stops at the first living enemy, wall, closed door or sheep, or at the
/// end of its range, then applies the wand's effect (PrototypeWandEffects). Each wand's bolt
/// has its own look: a fireball, a glob of venom, a ball of wool; all with a short trail.
/// Lightning is instant and does not use this.
/// </summary>
public sealed class PrototypeWandBolt : MonoBehaviour
{
    private const float Speed = 30f;
    private const float Range = 40f;
    private const float Radius = 0.25f;

    private string wandId;
    private int level;
    private Vector3 direction;
    private float remaining;
    private Vector3 lastFree;

    public static void Fire(string wandId, int level, Vector3 origin, Vector3 direction)
    {
        var bolt = new GameObject($"Wand_Bolt_{wandId}");
        bolt.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
        var component = bolt.AddComponent<PrototypeWandBolt>();
        component.wandId = wandId;
        component.level = level;
        component.direction = direction.normalized;
        component.remaining = Range;
        component.lastFree = origin;
        BuildLook(bolt.transform, wandId);
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        var distance = Mathf.Min(Speed * Time.deltaTime, remaining);
        if (FindHit(transform.position, direction, distance, out var enemy, out var hitPoint))
        {
            PrototypeWandEffects.Impact(wandId, level, enemy, hitPoint, lastFree);
            Destroy(gameObject);
            return;
        }
        lastFree = transform.position;
        transform.position += direction * distance;
        remaining -= distance;
        if (remaining > 0f) return;
        PrototypeWandEffects.Impact(wandId, level, null, transform.position, lastFree);
        Destroy(gameObject);
    }

    /// <summary>The first enemy or solid thing along the way (walls, closed doors, sheep).</summary>
    public static bool FindHit(Vector3 from, Vector3 direction, float distance, out PrototypeEnemy enemy, out Vector3 point)
    {
        enemy = null;
        point = from + direction * distance;
        var best = float.MaxValue;
        foreach (var hit in Physics.SphereCastAll(from - direction * Radius, Radius, direction, distance + Radius,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var target = hit.collider.GetComponentInParent<PrototypeEnemy>();
            var solid = IsSolid(hit.collider);
            if ((target == null || !target.IsAlive) && !solid) continue;
            var at = hit.distance;
            if (at >= best) continue;
            best = at;
            enemy = target != null && target.IsAlive ? target : null;
            point = hit.point == Vector3.zero ? from : hit.point;
        }
        return best < float.MaxValue;
    }

    private static bool IsSolid(Collider collider) =>
        collider.name.StartsWith("Wall_") || collider.name == "Door_Panel" || collider.GetComponentInParent<PrototypeSheep>() != null;

    // ---- Looks ----

    private static readonly Dictionary<string, Material> Materials = new();

    private static void BuildLook(Transform bolt, string wandId)
    {
        var color = PrototypeWands.ColorOf(wandId);
        switch (wandId)
        {
            case PrototypeWands.Firebolt:
                Ball(bolt, "Core", Vector3.zero, 0.35f, Additive("fire core", new Color(1f, 0.85f, 0.4f, 1f)));
                Ball(bolt, "Flame", new Vector3(0f, 0f, -0.15f), 0.7f, Additive("fire glow", new Color(1f, 0.35f, 0.05f, 0.55f)));
                Trail(bolt, new Color(1f, 0.45f, 0.1f, 0.8f), 0.45f, 0.18f);
                Glow(bolt, new Color(1f, 0.5f, 0.15f), 2.2f, 6f);
                break;
            case PrototypeWands.Poison:
                Ball(bolt, "Glob", Vector3.zero, 0.42f, Additive("venom core", new Color(0.55f, 1f, 0.3f, 1f)));
                Ball(bolt, "Haze", Vector3.zero, 0.75f, Additive("venom haze", new Color(0.3f, 0.75f, 0.1f, 0.4f)));
                Trail(bolt, new Color(0.4f, 0.9f, 0.2f, 0.7f), 0.35f, 0.22f);
                Glow(bolt, color, 1.2f, 4f);
                break;
            default: // Flock: a tumbling tuft of wool
                foreach (var puff in new[] { Vector3.zero, new Vector3(0.18f, 0.1f, 0f), new Vector3(-0.15f, 0.05f, 0.12f), new Vector3(0f, -0.12f, -0.1f) })
                    Ball(bolt, "Wool", puff, 0.38f, Additive("wool", new Color(1f, 1f, 0.95f, 0.85f)));
                Trail(bolt, new Color(1f, 1f, 1f, 0.5f), 0.4f, 0.2f);
                break;
        }
    }

    private static void Ball(Transform parent, string name, Vector3 position, float size, Material material)
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = name;
        ball.transform.SetParent(parent, false);
        ball.transform.localPosition = position;
        ball.transform.localScale = Vector3.one * size;
        var renderer = ball.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ball.GetComponent<Collider>().enabled = false;
    }

    private static void Trail(Transform parent, Color color, float width, float time)
    {
        var trail = parent.gameObject.AddComponent<TrailRenderer>();
        trail.time = time;
        trail.minVertexDistance = 0.05f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
        trail.colorGradient = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) }
        };
        trail.sharedMaterial = Additive("trail", Color.white);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void Glow(Transform parent, Color color, float intensity, float range)
    {
        var light = parent.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    /// <summary>Shared unlit additive materials (also used by the lightning arcs).</summary>
    public static Material Additive(string key, Color color)
    {
        if (Materials.TryGetValue(key, out var material) && material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        material = new Material(shader) { name = $"Wand {key}" };
        material.SetColor("_BaseColor", color);
        material.color = color;
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_BLENDMODE_ADD");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        Materials[key] = material;
        return material;
    }
}
