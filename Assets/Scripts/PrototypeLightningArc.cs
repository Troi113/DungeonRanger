using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: the Wand of Lightning's bolts. Jagged blue-white lines through the given
/// points (the ranger, then each creature hit), flickering to a new shape a few times and fading
/// out in a quarter of a second, with a brief flash of light at the end.
/// </summary>
public sealed class PrototypeLightningArc : MonoBehaviour
{
    private const float Lifetime = 0.28f;
    private const float Jitter = 0.45f;
    private static readonly Color Core = new(0.85f, 0.95f, 1f, 1f);

    private readonly List<Vector3> anchors = new();
    private LineRenderer line;
    private Light flash;
    private float age;
    private float nextShape;

    public static void Draw(List<Vector3> points)
    {
        if (points == null || points.Count < 2) return;
        var arc = new GameObject("Lightning_Arc").AddComponent<PrototypeLightningArc>();
        arc.anchors.AddRange(points);
        arc.line = arc.gameObject.AddComponent<LineRenderer>();
        arc.line.sharedMaterial = PrototypeWandBolt.Additive("lightning", Color.white);
        arc.line.widthCurve = AnimationCurve.Constant(0f, 1f, 0.16f);
        arc.line.startColor = arc.line.endColor = Core;
        arc.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arc.line.numCapVertices = 2;
        arc.flash = arc.gameObject.AddComponent<Light>();
        arc.flash.type = LightType.Point;
        arc.flash.color = PrototypeWands.ColorOf(PrototypeWands.Lightning);
        arc.flash.range = 10f;
        arc.flash.intensity = 3f;
        arc.transform.position = points[points.Count - 1];
        arc.Reshape();
    }

    private void Update()
    {
        age += Time.unscaledDeltaTime;
        if (age >= Lifetime) { Destroy(gameObject); return; }
        var fade = 1f - age / Lifetime;
        var color = Core;
        color.a = fade;
        line.startColor = line.endColor = color;
        flash.intensity = 3f * fade;
        if (age >= nextShape) Reshape();
    }

    /// <summary>A new zig-zag between each pair of anchors.</summary>
    private void Reshape()
    {
        nextShape = age + 0.06f;
        var positions = new List<Vector3>();
        for (var i = 0; i < anchors.Count - 1; i++)
        {
            var a = anchors[i];
            var b = anchors[i + 1];
            var segments = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a, b) / 1.2f), 2, 30);
            for (var s = 0; s < segments; s++)
            {
                var t = (float)s / segments;
                var point = Vector3.Lerp(a, b, t);
                if (s > 0) point += Random.insideUnitSphere * Jitter;
                positions.Add(point);
            }
        }
        positions.Add(anchors[anchors.Count - 1]);
        line.positionCount = positions.Count;
        line.SetPositions(positions.ToArray());
    }
}
