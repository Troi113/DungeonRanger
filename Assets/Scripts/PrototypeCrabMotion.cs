using UnityEngine;

/// <summary>
/// Presentation only: the crab scuttles with its legs flickering in alternating sets and its
/// body jittering low, snaps its pincers now and then while it waits, and on an attack raises
/// both claws and slams them shut. Turns quickly toward where the enemy root faces.
/// </summary>
public sealed class PrototypeCrabMotion : MonoBehaviour
{
    [SerializeField] private float strideLength = 1.1f;
    [SerializeField] private float legSwing = 22f;
    [SerializeField] private float turnSpeed = 16f;
    [SerializeField] private float attackSeconds = 0.32f;
    [SerializeField] private float jinkDistance = 0.9f;
    [SerializeField] private float jinkSeconds = 0.25f;

    private Transform body, root;
    private Transform[] legs, claws, fingers;
    private Quaternion[] legRest;
    private Vector3 bodyRest;
    private Vector3 lastPosition;
    private Quaternion facing;
    private PrototypeEnemy enemy;
    private float phase, blend, attackStart = -1f, nextSnap;
    private float jinkStart = -1f, jinkSide = 1f;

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

    private void Start()
    {
        root = transform.parent;
        if (root == null) return;
        lastPosition = root.position;
        facing = root.rotation;
        enemy = root.GetComponent<PrototypeEnemy>();
        if (enemy != null) { enemy.Attacked += OnAttacked; enemy.Evaded += OnEvaded; }
        nextSnap = Time.time + Random.Range(1f, 3f);
    }

    private void OnDestroy()
    {
        if (enemy != null) { enemy.Attacked -= OnAttacked; enemy.Evaded -= OnEvaded; }
    }

    /// <summary>A quick sideways skitter out of the way, alternating sides.</summary>
    private void OnEvaded()
    {
        jinkStart = Time.time;
        jinkSide = -jinkSide;
    }

    private void OnAttacked() => attackStart = Time.time;

    private void LateUpdate()
    {
        if (root == null || body == null) return;
        var jink = jinkStart >= 0f ? Mathf.Clamp01((Time.time - jinkStart) / jinkSeconds) : 1f;
        transform.localPosition = Vector3.right * (jinkSide * jinkDistance * Mathf.Sin(Mathf.PI * jink));
        var deltaTime = Time.deltaTime;
        var moved = root.position - lastPosition;
        moved.y = 0f;
        lastPosition = root.position;
        if (deltaTime <= 0f) return;

        blend = Mathf.MoveTowards(blend, moved.magnitude / deltaTime > 0.2f ? 1f : 0f, 10f * deltaTime);
        phase += moved.magnitude / strideLength * Mathf.PI * 2f;
        var time = Time.time;

        for (var i = 0; i < legs.Length; i++)
        {
            // Alternate sets: legs 0, 2, 4 against 1, 3, 5.
            var set = i % 2 == 0 ? 1f : -1f;
            var swing = Mathf.Sin(phase + (i % 3) * 0.6f) * set * blend;
            var lift = Mathf.Max(0f, Mathf.Cos(phase) * set) * blend;
            var side = i < 3 ? -1f : 1f;
            legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, swing * legSwing, side * lift * 15f);
        }
        body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.06f * blend + Mathf.Sin(time * 3f) * 0.02f * (1f - blend));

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

        facing = Quaternion.Slerp(facing, root.rotation, 1f - Mathf.Exp(-turnSpeed * deltaTime));
        transform.SetPositionAndRotation(root.position, facing);
    }
}
