using UnityEngine;

/// <summary>Telegraphed, straight-line boss attack for the prototype Goo.</summary>
public sealed class PrototypeGooCharge : MonoBehaviour
{
    [SerializeField] private float cooldown = 10f;
    [SerializeField] private float windupDuration = 1f;
    [SerializeField] private float distance = 18f;
    // Charge speed = chase speed x this: 6 x 3.375 = 20.25, 1.5x the original 3 x 4.5.
    [SerializeField] private float speedMultiplier = 3.375f;
    [SerializeField] private float knockbackDistance = 6f;
    [Tooltip("The charge is Goo's big move: 9-13 damage (before armor).")]
    [SerializeField] private int chargeMinDamage = 9;
    [SerializeField] private int chargeMaxDamage = 13;
    [SerializeField] private float knockbackDuration = 0.25f;

    private enum ChargeState { Ready, Windup, Charging }
    private ChargeState state;
    private PrototypePlayerMovement player;
    private Renderer bossRenderer;
    private Color originalColor;
    private Transform telegraph;
    private Transform telegraphFill;
    private readonly Transform[] chevrons = new Transform[5];
    private PrototypeGooFx fx;
    [SerializeField] private float laneWidth = 1.8f;
    private float normalSpeed;
    private float cooldownRemaining;
    private float windupRemaining;
    private float distanceRemaining;
    private float bodyRadius;
    private float hitRadius;
    private int damage;
    private bool hitPlayer;
    private Vector3 lockedDirection;

    public bool IsActive => state != ChargeState.Ready;

    public void Initialize(PrototypePlayerMovement target, float chaseSpeed, int attackDamage)
    {
        player = target;
        normalSpeed = chaseSpeed;
        damage = attackDamage;
        cooldownRemaining = cooldown;
        bossRenderer = GetComponent<Renderer>();
        if (bossRenderer != null) originalColor = bossRenderer.material.color;
        var body = GetComponent<Collider>();
        bodyRadius = body != null ? Mathf.Max(body.bounds.extents.x, body.bounds.extents.z) : 1.5f;

        fx = GetComponent<PrototypeGooFx>();
        BuildTelegraph();
    }

    public bool TryStart()
    {
        if (state != ChargeState.Ready || cooldownRemaining > 0f || player == null) return false;
        // Measured per charge: the small body stops at walls (so Goo can charge down corridors);
        // the bigger model-sized radius decides whether the ranger is run over.
        var body = GetComponent<Collider>();
        bodyRadius = body != null ? Mathf.Max(body.bounds.extents.x, body.bounds.extents.z) : 1.5f;
        hitRadius = bossRenderer != null ? Mathf.Max(bodyRadius, bossRenderer.bounds.extents.x * 0.6f) : bodyRadius;
        state = ChargeState.Windup;
        windupRemaining = windupDuration;
        if (bossRenderer != null) bossRenderer.material.color = new Color(1f, 0.48f, 0.08f);
        telegraph.gameObject.SetActive(true);
        UpdateTelegraph(DirectionToPlayer(), 0f);
        return true;
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused || player == null) return;
        if (state == ChargeState.Ready)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            return;
        }
        if (state == ChargeState.Windup)
        {
            var aim = DirectionToPlayer();
            windupRemaining -= Time.deltaTime;
            UpdateTelegraph(aim, 1f - Mathf.Clamp01(windupRemaining / windupDuration));
            if (windupRemaining > 0f) return;
            lockedDirection = aim;
            distanceRemaining = distance;
            hitPlayer = false;
            telegraph.gameObject.SetActive(false);
            if (bossRenderer != null) bossRenderer.material.color = originalColor;
            transform.rotation = Quaternion.LookRotation(lockedDirection);
            state = ChargeState.Charging;
            if (fx != null) fx.SetCharging(true);
            PrototypeGooFx.Splat(transform.position, bodyRadius * 1.2f, transform.parent);
            return;
        }

        var travel = Mathf.Min(distanceRemaining, normalSpeed * speedMultiplier * Time.deltaTime);
        var wallDistance = travel;
        var hitWall = false;
        foreach (var hit in Physics.SphereCastAll(transform.position, bodyRadius * 0.95f, lockedDirection, travel, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.name.StartsWith("Wall_") && hit.collider.name != "Door_Panel") continue;
            wallDistance = Mathf.Min(wallDistance, Mathf.Max(0f, hit.distance - 0.02f));
            hitWall = true;
        }
        var start = transform.position;
        var end = start + lockedDirection * wallDistance;
        if (!hitPlayer && PlayerTouchesSegment(start, end))
        {
            hitPlayer = true;
            player.GetComponent<PrototypePlayerStats>()?.TakeAttackDamage(Random.Range(chargeMinDamage, chargeMaxDamage + 1));
            PrototypeGameFeel.Shake(0.6f, 0.35f);
            PrototypeGameFeel.HitStop(0.1f);
            player.ApplyKnockback(KnockbackDirection(start, end), knockbackDistance, knockbackDuration);
        }
        transform.position = end;
        distanceRemaining -= wallDistance;
        if (hitWall || distanceRemaining <= 0.001f) FinishCharge();
    }

    /// <summary>Forward along the charge and sideways out of its path.</summary>
    private Vector3 KnockbackDirection(Vector3 start, Vector3 end)
    {
        var position = player.transform.position;
        start.y = end.y = position.y = 0f;
        var segment = end - start;
        var t = segment.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(position - start, segment) / segment.sqrMagnitude) : 0f;
        var sideways = position - (start + segment * t);
        if (sideways.sqrMagnitude < 0.01f) sideways = Vector3.Cross(Vector3.up, lockedDirection);
        return (lockedDirection * 0.6f + sideways.normalized).normalized;
    }

    private Vector3 DirectionToPlayer()
    {
        var offset = player.transform.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude > 0.0001f ? offset.normalized : transform.forward;
    }

    /// <summary>
    /// Ground marker for the charge: a dark lane, an ember fill that grows over the wind-up and
    /// chevrons marching toward the ranger. Lives on the floor (not the scaled boss) in world units.
    /// </summary>
    private void BuildTelegraph()
    {
        telegraph = new GameObject("Goo_Charge_Telegraph").transform;
        telegraph.SetParent(transform.parent, false);
        Slab("Lane", telegraph, new Vector3(0f, 0f, distance * 0.5f), new Vector3(laneWidth, 0.02f, distance), 0f, PrototypeGooFx.TelegraphLane);
        telegraphFill = Slab("Fill", telegraph, Vector3.zero, new Vector3(laneWidth * 0.62f, 0.03f, 0.01f), 0f, PrototypeGooFx.TelegraphFill);
        for (var i = 0; i < chevrons.Length; i++)
        {
            var chevron = new GameObject("Chevron").transform;
            chevron.SetParent(telegraph, false);
            Slab("Arm", chevron, new Vector3(-0.22f, 0.02f, -0.22f), new Vector3(0.16f, 0.03f, 0.75f), 45f, PrototypeGooFx.TelegraphFill);
            Slab("Arm", chevron, new Vector3(0.22f, 0.02f, -0.22f), new Vector3(0.16f, 0.03f, 0.75f), -45f, PrototypeGooFx.TelegraphFill);
            chevrons[i] = chevron;
        }
        telegraph.gameObject.SetActive(false);
    }

    private static Transform Slab(string name, Transform parent, Vector3 position, Vector3 scale, float yaw, Material material)
    {
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = name;
        Destroy(slab.GetComponent<Collider>());
        slab.transform.SetParent(parent, false);
        slab.transform.localPosition = position;
        slab.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        slab.transform.localScale = scale;
        var renderer = slab.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return slab.transform;
    }

    private void UpdateTelegraph(Vector3 direction, float progress)
    {
        telegraph.SetPositionAndRotation(new Vector3(transform.position.x, 0.08f, transform.position.z), Quaternion.LookRotation(direction));
        var length = Mathf.Max(0.01f, distance * progress);
        telegraphFill.localPosition = new Vector3(0f, 0.01f, length * 0.5f);
        telegraphFill.localScale = new Vector3(laneWidth * 0.62f, 0.03f, length);
        for (var i = 0; i < chevrons.Length; i++)
        {
            var along = Mathf.Repeat((float)i / chevrons.Length + Time.time * 0.8f, 1f);
            chevrons[i].localPosition = new Vector3(0f, 0.02f, Mathf.Lerp(1.5f, distance - 0.4f, along));
            var pulse = 0.85f + 0.35f * progress;
            chevrons[i].localScale = new Vector3(pulse, 1f, pulse);
        }
    }

    private bool PlayerTouchesSegment(Vector3 start, Vector3 end)
    {
        var position = player.transform.position;
        start.y = end.y = position.y = 0f;
        var segment = end - start;
        var t = segment.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(position - start, segment) / segment.sqrMagnitude) : 0f;
        var controller = player.GetComponent<CharacterController>();
        var radius = Mathf.Max(hitRadius, bodyRadius) + (controller != null ? controller.radius : 0.45f);
        return (position - (start + segment * t)).sqrMagnitude <= radius * radius;
    }

    private void FinishCharge()
    {
        if (fx != null) fx.SetCharging(false);
        state = ChargeState.Ready;
        cooldownRemaining = cooldown;
    }

    private void OnDisable()
    {
        if (telegraph != null) telegraph.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (telegraph != null) Destroy(telegraph.gameObject);
    }
}
