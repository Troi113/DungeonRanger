using UnityEngine;

/// <summary>
/// Goo, the sewers' boss: a telegraphed charge (PrototypeGooCharge), caustic globs, healing in
/// water, and a touch that ignores armor.
/// </summary>
public sealed class PrototypeGooBoss : PrototypeBossEnemy
{
    [SerializeField] private float patrolPace = 5f;
    [SerializeField] private float chasePace = 6f;
    [Tooltip("Reaches to the edge of its big model, not just its small body.")]
    [SerializeField] private float reach = 4.2f;
    [Tooltip("Touching it hurts a fixed amount (armor does not help) once per interval.")]
    [SerializeField] private int contactDamage = 3;
    [SerializeField] private float contactInterval = 1f;
    [Tooltip("Its body for hits and movement is about one tile wide, so it fits corridors.")]
    [SerializeField] private float bodyRadius = 1.6f;
    [Tooltip("A little see-through (PrototypeGooFace makes the body material transparent).")]
    [SerializeField] private Color slimeColor = new(0.2f, 0.75f, 0.35f, 0.72f);

    private PrototypeGooCharge charge;

    public override bool LeavesCorpse => false;
    protected override bool IsBusy => charge != null && charge.IsActive;
    protected override bool TryStartSpecial() => charge != null && charge.TryStart();

    public override void Configure(PrototypeMobs.MobData data)
    {
        gameObject.AddComponent<PrototypeGooFx>(); // first: the charge looks it up
        ApplyMobData(data);
        SetColors(slimeColor, slimeColor * 0.4f);
        SetSpeeds(patrolPace, chasePace);
        SetAttackReach(reach);
        SetAttackCooldown(contactInterval);
        WakeUp();
        charge = gameObject.AddComponent<PrototypeGooCharge>();
        charge.Initialize(Player, ChaseSpeed);
        gameObject.AddComponent<PrototypeGooFace>();
        gameObject.AddComponent<PrototypeSlimeTrail>();
        gameObject.AddComponent<PrototypeGooWaterHeal>();
        gameObject.AddComponent<PrototypeGooGlob>();
        ShrinkBody(data.Scale);
        IgnoreHeroBody();
    }

    protected override int DealMeleeDamage(PrototypePlayerStats stats, int extra)
    {
        var before = stats.CurrentHealth;
        stats.TakeDamage(contactDamage + extra);
        return before - stats.CurrentHealth;
    }

    /// <summary>The big slime model stays; the collider is low enough for arrows.</summary>
    private void ShrinkBody(Vector3 scale)
    {
        if (GetComponent<Collider>() is not SphereCollider body) return;
        body.radius = bodyRadius / Mathf.Max(scale.x, scale.z);
        body.center = new Vector3(0f, (bodyRadius - scale.y * 0.5f) / scale.y, 0f);
    }
}
