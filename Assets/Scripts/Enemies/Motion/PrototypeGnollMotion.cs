using UnityEngine;

/// <summary>
/// Presentation only: a two-legged walk for the gnoll model. Legs and arms swing in opposition
/// while the enemy root moves, the hips bob, and the head sways; at rest it breathes and glances
/// around. When the gnoll attacks it draws back and jabs its spear. Turns smoothly to face
/// where the enemy root faces.
/// </summary>
public sealed class PrototypeGnollMotion : PrototypeMobMotion
{
    [SerializeField] private float strideLength = 2.6f;
    [SerializeField] private float legSwing = 32f;
    [SerializeField] private float armSwing = 24f;
    [SerializeField] private float bob = 0.12f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float attackSeconds = 0.4f;

    private Transform hips, torso, head, legL, legR, armL, armR;
    private Quaternion torsoRest, headRest;
    private Vector3 hipsRest;
    private float attackStart = -1f;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => strideLength;
    protected override bool IsReady => hips != null;

    public void Setup(Transform hipsPivot, Transform torsoPivot, Transform headPivot, Transform leftLeg, Transform rightLeg,
        Transform leftArm, Transform rightArm)
    {
        hips = hipsPivot; torso = torsoPivot; head = headPivot;
        legL = leftLeg; legR = rightLeg; armL = leftArm; armR = rightArm;
        hipsRest = hips.localPosition;
        torsoRest = torso.localRotation;
        headRest = head.localRotation;
    }

    protected override void OnAttacked() => attackStart = Time.time;

    protected override void Animate(float speed, float deltaTime)
    {
        var swing = Mathf.Sin(Phase) * Blend;
        var time = Time.time;
        var idle = 1f - Blend;

        legL.localRotation = Quaternion.Euler(-swing * legSwing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(swing * legSwing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(swing * armSwing, 0f, 0f);
        var jab = Jab();
        armR.localRotation = Quaternion.Euler(-swing * armSwing * (1f - Mathf.Abs(jab)) + jab * 70f, 0f, 0f);
        hips.localPosition = hipsRest + Vector3.up * (Mathf.Abs(Mathf.Cos(Phase)) * bob * Blend + Mathf.Sin(time * 2.6f) * 0.03f * idle);
        torso.localRotation = torsoRest * Quaternion.Euler(Mathf.Min(0f, jab) * -12f + Mathf.Sin(time * 2.6f) * 1.5f * idle, swing * 6f, 0f);
        head.localRotation = headRest * Quaternion.Euler(0f, Mathf.Sin(time * 0.7f) * 25f * idle * Mathf.Max(0f, Mathf.Sin(time * 0.31f)), -swing * 4f);

        transform.SetPositionAndRotation(Root.position, Facing);
    }

    /// <summary>Draw back (positive, first 40%), then jab forward (negative) and recover.</summary>
    private float Jab()
    {
        if (attackStart < 0f) return 0f;
        var t = (Time.time - attackStart) / attackSeconds;
        if (t >= 1f) { attackStart = -1f; return 0f; }
        if (t < 0.4f) return Mathf.SmoothStep(0f, 0.5f, t / 0.4f);
        if (t < 0.55f) return Mathf.Lerp(0.5f, -1f, (t - 0.4f) / 0.15f);
        return Mathf.Lerp(-1f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.45f));
    }
}
