using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: moves the joints of a PrototypeCreatureModel by what they are called. Legs
/// and arms swing with the stride, Crawl legs scuttle, wings beat, tails sway, Orbit parts circle,
/// the head looks around, and an attack draws back and strikes with the arms and the whole body.
/// </summary>
public sealed class PrototypeCreatureMotion : PrototypeMobMotion
{
    [SerializeField] private float strideLength = 2.6f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float legSwing = 32f;
    [SerializeField] private float armSwing = 22f;
    [SerializeField] private float crawlSwing = 20f;
    [SerializeField] private float wingBeat = 38f;
    [SerializeField] private float wingBeatsPerSecond = 3.2f;
    [SerializeField] private float attackSeconds = 0.42f;
    [SerializeField] private float lunge = 0.7f;
    [SerializeField] private float hoverSwing = 0.16f;

    private enum Kind { Still, Leg, Arm, Crawl, Wing, Tail, Head, Orbit }

    private sealed class Joint
    {
        public Transform Part;
        public Kind Kind;
        public Quaternion Rest;
        public Vector3 RestPosition;
        public float Side;
        public int Index;
    }

    private readonly List<Joint> joints = new();
    private Transform body;
    private Vector3 bodyRest;
    private Vector3 bodyScale;
    private float hover;
    private float offset;
    private float attackStart = -1f;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => strideLength;
    protected override bool IsReady => body != null;
    public override bool SettlesOnDeath => true;

    public void Setup(Transform rig, float hoverHeight)
    {
        body = rig;
        hover = hoverHeight;
        body.localPosition += Vector3.up * hover;
        bodyRest = body.localPosition;
        bodyScale = body.localScale;
        foreach (var part in rig.GetComponentsInChildren<Transform>())
        {
            var kind = KindOf(part.name);
            if (kind == Kind.Still) continue;
            joints.Add(new Joint
            {
                Part = part, Kind = kind, Rest = part.localRotation, RestPosition = part.localPosition,
                Side = part.name.EndsWith("_L") ? -1f : part.name.EndsWith("_R") ? 1f : part.localPosition.x < 0f ? -1f : 1f, Index = joints.Count
            });
        }
    }

    private static Kind KindOf(string name)
    {
        var end = name.IndexOf('_');
        return System.Enum.TryParse(end < 0 ? name : name.Substring(0, end), out Kind kind) ? kind : Kind.Still;
    }

    protected override void OnBegin() => offset = Random.value * 10f;
    protected override void OnAttacked() => attackStart = Time.time;

    protected override void Animate(float speed, float deltaTime)
    {
        var time = Time.time + offset;
        var swing = Mathf.Sin(Phase) * Blend;
        var idle = 1f - Blend;
        var strike = Strike();
        foreach (var joint in joints) Pose(joint, time, swing, idle, strike);

        var breath = Mathf.Sin(time * 2.4f) * 0.012f;
        body.localScale = Vector3.Scale(bodyScale, new Vector3(1f - breath * 0.5f, 1f + breath, 1f - breath * 0.5f));
        body.localPosition = bodyRest + Vector3.up * (hover > 0f ? Mathf.Sin(time * 2.1f) * hoverSwing : Mathf.Abs(Mathf.Cos(Phase)) * 0.08f * Blend);
        transform.SetPositionAndRotation(Root.position + Facing * new Vector3(0f, 0f, strike * lunge), Facing * Quaternion.Euler(strike * 9f, 0f, swing * 2f));
    }

    private void Pose(Joint joint, float time, float swing, float idle, float strike)
    {
        switch (joint.Kind)
        {
            case Kind.Leg:
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(swing * joint.Side * legSwing, 0f, 0f);
                break;
            case Kind.Arm:
                var hang = -swing * joint.Side * armSwing + Mathf.Sin(time * 1.9f + joint.Side) * 2.5f * idle;
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(hang * (1f - Mathf.Abs(strike)) - strike * 85f, 0f, 0f);
                break;
            case Kind.Crawl:
                var step = Phase * 1.6f + joint.Index * Mathf.PI * 0.75f;
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(0f, Mathf.Sin(step) * crawlSwing * Blend, Mathf.Max(0f, Mathf.Cos(step)) * 12f * Blend * joint.Side);
                break;
            case Kind.Wing:
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(0f, 0f, Mathf.Sin(time * wingBeatsPerSecond * Mathf.PI * 2f) * wingBeat * joint.Side * (0.55f + 0.45f * Blend));
                break;
            case Kind.Tail:
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(strike * 25f, Mathf.Sin(time * 2.2f + joint.Index) * 9f, 0f);
                break;
            case Kind.Head:
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(strike * 10f, Mathf.Sin(time * 0.7f) * 18f * idle * Mathf.Max(0f, Mathf.Sin(time * 0.31f)), 0f);
                break;
            case Kind.Orbit:
                var turn = time * (1.4f + joint.Index % 3 * 0.5f) * (joint.Index % 2 == 0 ? 1f : -1f);
                joint.Part.localPosition = Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f) * joint.RestPosition + Vector3.up * (Mathf.Sin(time * 3f + joint.Index) * 0.15f);
                joint.Part.localRotation = joint.Rest * Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f);
                break;
        }
    }

    /// <summary>Draws back a little (first 35%), strikes to 1, then recovers.</summary>
    private float Strike()
    {
        if (attackStart < 0f) return 0f;
        var t = (Time.time - attackStart) / attackSeconds;
        if (t >= 1f) { attackStart = -1f; return 0f; }
        if (t < 0.35f) return Mathf.SmoothStep(0f, -0.35f, t / 0.35f);
        if (t < 0.52f) return Mathf.Lerp(-0.35f, 1f, (t - 0.35f) / 0.17f);
        return Mathf.SmoothStep(1f, 0f, (t - 0.52f) / 0.48f);
    }
}
