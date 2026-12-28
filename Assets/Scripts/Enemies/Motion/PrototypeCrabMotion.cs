using UnityEngine;

/// <summary>
/// Presentation only: the crab scuttles with its legs flickering in alternating sets and its
/// body jittering low, snaps its pincers now and then while it waits, and on an attack raises
/// both claws and slams them shut. Turns quickly toward where the enemy root faces.
/// </summary>
public sealed class PrototypeCrabMotion : PrototypeCrabMotionBase
{
    [SerializeField] private float strideLength = 1.1f;
    [SerializeField] private float legSwing = 22f;
    [SerializeField] private float turnSpeed = 16f;
    [SerializeField] private float attackSeconds = 0.32f;

    private Transform body;
    private Transform[] legs, claws, fingers;
    private Quaternion[] legRest;
    private Vector3 bodyRest;
    private float attackStart = -1f, nextSnap;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => strideLength;
    protected override float BlendSpeed => 10f;
    protected override bool IsReady => body != null;

    public void Setup(Transform bodyPivot, Transform[] legPivots, Transform[] clawPivots, Transform[] fingerPivots)
    {
        body = bodyPivot;
        legs = legPivots;
        claws = clawPivots;
        fingers = fingerPivots;
        bodyRest = body.localPosition;
        legRest = new Quaternion[legs.Length];
        for (var i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;
    }

    protected override void OnBegin() => nextSnap = Time.time + Random.Range(1f, 3f);
    protected override void OnAttacked() => attackStart = Time.time;

    protected override void Animate(float speed, float deltaTime)
    {
        var time = Time.time;
        for (var i = 0; i < legs.Length; i++)
        {
            // Alternate sets: legs 0, 2, 4 against 1, 3, 5.
            var set = i % 2 == 0 ? 1f : -1f;
            var swing = Mathf.Sin(Phase + (i % 3) * 0.6f) * set * Blend;
            var lift = Mathf.Max(0f, Mathf.Cos(Phase) * set) * Blend;
            var side = i < 3 ? -1f : 1f;
            legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, swing * legSwing, side * lift * 15f);
        }
        body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(Phase * 2f)) * 0.06f * Blend + Mathf.Sin(time * 3f) * 0.02f * (1f - Blend));

        // Claws: raised for the strike and snapped shut; otherwise an idle snap now and then.
        var raise = 0f;
        var open = 0.15f;
        if (attackStart >= 0f)
        {
            var t = (time - attackStart) / attackSeconds;
            if (t >= 1f) attackStart = -1f;
            else if (t < 0.45f) { raise = Mathf.SmoothStep(0f, 1f, t / 0.45f); open = Mathf.Lerp(0.15f, 1f, t / 0.45f); }
            else if (t < 0.6f) { raise = Mathf.Lerp(1f, -0.3f, (t - 0.45f) / 0.15f); open = 0f; }
            else { raise = Mathf.Lerp(-0.3f, 0f, (t - 0.6f) / 0.4f); open = 0f; }
        }
        else if (time >= nextSnap)
        {
            var t = (time - nextSnap) / 0.25f;
            open = t < 0.5f ? Mathf.Lerp(0.15f, 0.9f, t * 2f) : Mathf.Lerp(0.9f, 0f, (t - 0.5f) * 2f);
            if (t >= 1f) nextSnap = time + Random.Range(1.2f, 3.5f);
        }
        for (var i = 0; i < claws.Length; i++)
        {
            claws[i].localRotation = Quaternion.Euler(-35f * raise, 0f, 0f);
            fingers[i].localRotation = Quaternion.Euler(-35f * open, 0f, 0f);
        }

        transform.SetPositionAndRotation(Root.position + JinkOffset, Facing);
    }
}
