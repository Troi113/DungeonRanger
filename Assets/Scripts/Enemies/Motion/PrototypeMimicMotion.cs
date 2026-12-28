using UnityEngine;

/// <summary>
/// Presentation only: the mimic hops after its prey with its lid flapping, breathes slowly at
/// rest with the lid ajar, and when it attacks it gapes wide and slams shut.
/// </summary>
public sealed class PrototypeMimicMotion : PrototypeMobMotion
{
    [SerializeField] private float hopLength = 1.6f;
    [SerializeField] private float hopHeight = 0.45f;
    [SerializeField] private float turnSpeed = 9f;
    [SerializeField] private float chompSeconds = 0.4f;

    private PrototypeChestModel chest;
    private float chompStart = -1f;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => hopLength;
    protected override float StrideRadians => Mathf.PI;
    protected override float BlendSpeed => 6f;

    public void Setup(PrototypeChestModel model) => chest = model;

    /// <summary>Gape and slam (also used when it springs).</summary>
    public void Chomp() => chompStart = Time.time;

    protected override void OnAttacked() => Chomp();

    protected override void Animate(float speed, float deltaTime)
    {
        var hop = Mathf.Abs(Mathf.Sin(Phase)) * Blend;
        var time = Time.time;
        var lid = Mathf.Lerp(0.05f + 0.04f * Mathf.Sin(time * 1.7f), 0.1f + 0.3f * hop, Blend);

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

        transform.SetPositionAndRotation(Root.position + Vector3.up * (hop * hopHeight), Facing * Quaternion.Euler(lean - hop * 6f, 0f, 0f));
    }
}
