using UnityEngine;

/// <summary>
/// Presentation only: the mimic hops after its prey with its lid flapping, breathes slowly at
/// rest with the lid ajar, and when it attacks it gapes wide and slams shut.
/// </summary>
public sealed class PrototypeMimicMotion : MonoBehaviour
{
    [SerializeField] private float hopLength = 1.6f;
    [SerializeField] private float hopHeight = 0.45f;
    [SerializeField] private float turnSpeed = 9f;
    [SerializeField] private float chompSeconds = 0.4f;

    private PrototypeChestModel chest;
    private Transform body;
    private PrototypeEnemy enemy;
    private Vector3 lastPosition;
    private Quaternion facing;
    private float phase, blend, chompStart = -1f;

    public void Setup(PrototypeChestModel model) => chest = model;

    /// <summary>Gape and slam (also used when it springs).</summary>
    public void Chomp() => chompStart = Time.time;

    private void Start()
    {
        body = transform.parent;
        if (body == null) return;
        lastPosition = body.position;
        facing = body.rotation;
        enemy = body.GetComponent<PrototypeEnemy>();
        if (enemy != null) enemy.Attacked += Chomp;
    }

    private void OnDestroy()
    {
        if (enemy != null) enemy.Attacked -= Chomp;
    }

    private void LateUpdate()
    {
        if (body == null) return;
        var deltaTime = Time.deltaTime;
        var moved = body.position - lastPosition;
        moved.y = 0f;
        lastPosition = body.position;
        if (deltaTime <= 0f) return;

        blend = Mathf.MoveTowards(blend, moved.magnitude / deltaTime > 0.2f ? 1f : 0f, 6f * deltaTime);
        phase += moved.magnitude / hopLength * Mathf.PI;
        var hop = Mathf.Abs(Mathf.Sin(phase)) * blend;
        var time = Time.time;
        var lid = Mathf.Lerp(0.05f + 0.04f * Mathf.Sin(time * 1.7f), 0.1f + 0.3f * hop, blend);

        var lean = 0f;
        if (chompStart >= 0f)
        {
            var t = (time - chompStart) / chompSeconds;
            if (t >= 1f) chompStart = -1f;
            else if (t < 0.35f) { lid = Mathf.Lerp(lid, 0.85f, Mathf.SmoothStep(0f, 1f, t / 0.35f)); lean = -8f * t / 0.35f; }
            else if (t < 0.5f) { lid = Mathf.Lerp(0.85f, 0f, (t - 0.35f) / 0.15f); lean = Mathf.Lerp(-8f, 10f, (t - 0.35f) / 0.15f); }
            else { lid = Mathf.Lerp(0f, lid, (t - 0.5f) / 0.5f); lean = 10f * (1f - (t - 0.5f) / 0.5f); }
        }
        if (chest != null) chest.SetOpen(Mathf.Clamp01(lid));

        facing = Quaternion.Slerp(facing, body.rotation, 1f - Mathf.Exp(-turnSpeed * deltaTime));
        transform.SetPositionAndRotation(body.position + Vector3.up * (hop * hopHeight), facing * Quaternion.Euler(lean - hop * 6f, 0f, 0f));
    }
}
