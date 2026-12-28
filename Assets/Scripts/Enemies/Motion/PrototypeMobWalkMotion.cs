using UnityEngine;

/// <summary>
/// Presentation only: a code-driven four-legged gait for the rat models, which have no rig or
/// animation. While the enemy root moves, the body bounds like a running rodent: each stride
/// it stretches out and rises (hind legs pushing), then lands and bunches up, nose dipping on
/// the landing. There is no side-to-side rocking. At rest it breathes and sniffs. The model
/// turns smoothly toward the direction of travel instead of snapping.
/// An attack adds a bite on top: the rat crouches back, then lunges forward stretched out,
/// head dipping into the bite, and settles.
/// </summary>
public sealed class PrototypeMobWalkMotion : PrototypeMobMotion
{
    [SerializeField] private float strideLength = 1.8f;
    [SerializeField] private float hopHeight = 0.12f;
    [SerializeField] private float pitchDegrees = 6f;
    [SerializeField] private float stretch = 0.08f;
    [SerializeField] private float movingSpeedThreshold = 0.2f;
    [SerializeField] private float blendSpeed = 8f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float biteDuration = 0.35f;
    [SerializeField] private float biteReach = 1.1f;
    [SerializeField] private float biteCrouch = 0.3f;

    private float biteStart = -1f;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => strideLength;
    protected override float BlendSpeed => blendSpeed;
    protected override float MovingSpeed => movingSpeedThreshold;

    public override bool SettlesOnDeath => true;

    protected override void OnAttacked() => biteStart = Time.time;

    protected override void Animate(float speed, float deltaTime)
    {
        if (Blend <= 0f) Phase = 0f;

        // Bounding stride: s goes 0 (landed, bunched) -> 1 (stretched out in the air).
        var s = 0.5f - 0.5f * Mathf.Cos(Phase);
        var lift = hopHeight * s * s * Blend;
        var pitch = -Mathf.Sin(Phase) * pitchDegrees * Blend; // nose up while rising, down on landing
        var length = 1f + (s - 0.5f) * 2f * stretch * Blend;
        var height = 1f - (s - 0.5f) * stretch * Blend;

        // At rest: slow breathing and a little sniff.
        var idle = 1f - Blend;
        var time = Time.time;
        height += Mathf.Sin(time * 3.1f) * 0.015f * idle;
        pitch += Mathf.Sin(time * 7.3f) * Mathf.Max(0f, Mathf.Sin(time * 0.9f)) * 2.5f * idle;

        BitePose(out var forward, out var biteLift, out var bitePitch, out var biteLength);

        transform.rotation = Facing * Quaternion.Euler(pitch + bitePitch, 0f, 0f);
        transform.position = Root.position + Facing * new Vector3(0f, lift + biteLift, forward);
        transform.localScale = new Vector3(1f / Mathf.Sqrt(length * biteLength), height / biteLength, length * biteLength);
    }

    /// <summary>Crouch back (first 45%), lunge forward stretched with the head dipping (to 60%), then settle.</summary>
    private void BitePose(out float forward, out float lift, out float pitch, out float length)
    {
        forward = lift = pitch = 0f;
        length = 1f;
        if (biteStart < 0f) return;
        var t = (Time.time - biteStart) / biteDuration;
        if (t >= 1f) { biteStart = -1f; return; }
        if (t < 0.45f)
        {
            var w = Mathf.SmoothStep(0f, 1f, t / 0.45f);
            forward = -biteCrouch * w;
            lift = -0.06f * w;
            pitch = -6f * w;
            length = 1f - 0.08f * w;
        }
        else if (t < 0.6f)
        {
            var s = (t - 0.45f) / 0.15f;
            s = 1f - (1f - s) * (1f - s);
            forward = Mathf.Lerp(-biteCrouch, biteReach, s);
            lift = Mathf.Lerp(-0.06f, 0.04f, s);
            pitch = Mathf.Lerp(-6f, 12f, s);
            length = Mathf.Lerp(0.92f, 1.14f, s);
        }
        else
        {
            var r = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f);
            forward = biteReach * r;
            lift = 0.04f * r;
            pitch = 12f * r;
            length = 1f + 0.14f * r;
        }
    }
}
