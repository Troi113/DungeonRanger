using UnityEngine;

/// <summary>
/// Presentation only: a two-legged walk for the gnoll model. Legs and arms swing in opposition
/// while the enemy root moves, the hips bob, and the head sways; at rest it breathes and glances
/// around. When the gnoll attacks it draws back and jabs its spear. Turns smoothly to face
/// where the enemy root faces.
/// </summary>
public sealed class PrototypeGnollMotion : MonoBehaviour
{
    [SerializeField] private float strideLength = 2.6f;
    [SerializeField] private float legSwing = 32f;
    [SerializeField] private float armSwing = 24f;
    [SerializeField] private float bob = 0.12f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float attackSeconds = 0.4f;

    private Transform body, hips, torso, head, legL, legR, armL, armR;
    private Quaternion torsoRest, headRest;
    private Vector3 hipsRest;
    private Vector3 lastPosition;
    private Quaternion facing;
    private PrototypeEnemy enemy;
    private float phase, blend, attackStart = -1f;

    public void Setup(Transform hipsPivot, Transform torsoPivot, Transform headPivot, Transform leftLeg, Transform rightLeg,
        Transform leftArm, Transform rightArm)
    {
        hips = hipsPivot; torso = torsoPivot; head = headPivot;
        legL = leftLeg; legR = rightLeg; armL = leftArm; armR = rightArm;
        hipsRest = hips.localPosition;
        torsoRest = torso.localRotation;
        headRest = head.localRotation;
    }

    private void Start()
    {
        body = transform.parent;
        if (body == null) return;
        lastPosition = body.position;
        facing = body.rotation;
        enemy = body.GetComponent<PrototypeEnemy>();
        if (enemy != null) enemy.Attacked += OnAttacked;
    }

    private void OnDestroy()
    {
        if (enemy != null) enemy.Attacked -= OnAttacked;
    }

    private void OnAttacked() => attackStart = Time.time;

    private void LateUpdate()
    {
        if (body == null || hips == null) return;
        var deltaTime = Time.deltaTime;
        var moved = body.position - lastPosition;
        moved.y = 0f;
        lastPosition = body.position;
        if (deltaTime <= 0f) return;

        blend = Mathf.MoveTowards(blend, moved.magnitude / deltaTime > 0.2f ? 1f : 0f, 8f * deltaTime);
        phase += moved.magnitude / strideLength * Mathf.PI * 2f;
        var swing = Mathf.Sin(phase) * blend;
        var time = Time.time;
        var idle = 1f - blend;

        legL.localRotation = Quaternion.Euler(-swing * legSwing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(swing * legSwing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(swing * armSwing, 0f, 0f);
        var jab = Jab();
        armR.localRotation = Quaternion.Euler(-swing * armSwing * (1f - Mathf.Abs(jab)) + jab * 70f, 0f, 0f);
        hips.localPosition = hipsRest + Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * bob * blend + Mathf.Sin(time * 2.6f) * 0.03f * idle);
        torso.localRotation = torsoRest * Quaternion.Euler(Mathf.Min(0f, jab) * -12f + Mathf.Sin(time * 2.6f) * 1.5f * idle, swing * 6f, 0f);
        head.localRotation = headRest * Quaternion.Euler(0f, Mathf.Sin(time * 0.7f) * 25f * idle * Mathf.Max(0f, Mathf.Sin(time * 0.31f)), -swing * 4f);

        facing = Quaternion.Slerp(facing, body.rotation, 1f - Mathf.Exp(-turnSpeed * deltaTime));
        transform.SetPositionAndRotation(body.position, facing);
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
