using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A wand's bolt flying straight ahead (Firebolt, Poison, Flock), with swept collision like the
/// ranger's arrows: it stops at the first living enemy, wall, closed door or sheep, or at the
/// end of its range, then applies the wand's effect (PrototypeBoltWand.Impact). Each wand builds its
/// own look out of the balls, trail and glow below.
/// Lightning is instant and does not use this.
/// </summary>
public sealed class PrototypeWandBolt : PrototypeProjectileBase
{
    private const float Speed = 30f;
    private const float Range = 40f;
    private const float Radius = 0.25f;

    private PrototypeBoltWand wand;
    private int level;
    private Vector3 lastFree;

    public static void Fire(PrototypeBoltWand wand, int level, Vector3 origin, Vector3 direction)
    {
        var obj = new GameObject($"Wand_Bolt_{wand.Id}");
        obj.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
        var bolt = obj.AddComponent<PrototypeWandBolt>();
        bolt.wand = wand;
        bolt.level = level;
        bolt.lastFree = origin;
        bolt.Launch(direction, Speed, Range);
        wand.BuildBolt(bolt);
    }

    protected override bool HitOnStep(float step)
    {
        if (!FindHit(transform.position, Direction, step, out var enemy, out var hitPoint))
        {
            lastFree = transform.position;
            return false;
        }
        Land(enemy, hitPoint);
        return true;
    }

    protected override void OnRangeEnd() => Land(null, transform.position);

    private void Land(PrototypeEnemy enemy, Vector3 point)
    {
        wand.Impact(level, enemy, point, lastFree);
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
        PrototypeSolids.IsWall(collider) || collider.GetComponentInParent<PrototypeSheep>() != null;

    // ---- Looks ----

    private static readonly Dictionary<string, Material> Materials = new();

    public void AddBall(string name, Vector3 position, float size, Material material)
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = name;
        ball.transform.SetParent(transform, false);
        ball.transform.localPosition = position;
        ball.transform.localScale = Vector3.one * size;
        var renderer = ball.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ball.GetComponent<Collider>().enabled = false;
    }

    public void AddTrail(Color color, float width, float time)
    {
        var trail = gameObject.AddComponent<TrailRenderer>();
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

    public void AddGlow(Color color, float intensity, float range)
    {
        var light = gameObject.AddComponent<Light>();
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
