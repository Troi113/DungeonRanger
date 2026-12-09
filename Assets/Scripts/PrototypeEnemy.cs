using System.Collections.Generic;
using System;
using UnityEngine;

/// <summary>
/// Minimal sleeping target used to test the ranger's attacks.
/// </summary>
public sealed class PrototypeEnemy : MonoBehaviour
{
    [SerializeField] private int health = 3;
    [SerializeField] private Color sleepingColor = new(0.18f, 0.22f, 0.3f);
    [SerializeField] private Color awakeColor = new(0.85f, 0.12f, 0.1f);
    [SerializeField] private float patrolSpeed = 6.125f; // 1.75x the original 3.5
    [SerializeField] private float chaseSpeed = 7.875f; // 1.75x the original 4.5
    [SerializeField] private int sightRangeCells = 8;
    // A sleeping enemy wakes when the ranger comes this close (cells) in clear sight.
    [SerializeField] private float wakeDistanceCells = 2f;
    [SerializeField] private float repathInterval = 0.35f;
    [SerializeField] private float attackRange = 2.4f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private int minAttackDamage = 1;
    [SerializeField] private int maxAttackDamage = 1;
    // Goo: touching it hurts a fixed amount (armor does not help) once per interval.
    [SerializeField] private int bossContactDamage = 3;
    [SerializeField] private float bossContactInterval = 1f;
    [Tooltip("Hits on this enemy are reduced by a random 0..defense, never below 1.")]
    [SerializeField] private int defense;
    [SerializeField] private float hitSlowDuration = 1.5f;
    [SerializeField, Range(0f, 1f)] private float hitSpeedMultiplier = 0.5f;
    [Tooltip("After being hit, the enemy hunts the ranger this long even out of sight (it never gives up mid-fight).")]
    [SerializeField] private float hitHuntSeconds = 10f;
    [Header("Aggressive mobs (crabs)")]
    [SerializeField] private float aggressiveSightMultiplier = 1.5f;
    [SerializeField] private float aggressiveAttackCooldown = 0.75f;
    [Tooltip("How far (in sight ranges) an aggressive mob keeps tracking the ranger out of sight.")]
    [SerializeField] private float aggressivePursuitRanges = 2f;

    private Renderer enemyRenderer;
    private PrototypeStatusEffects playerStatuses;
    private Renderer[] modelRenderers;
    private MaterialPropertyBlock tintBlock;
    private PrototypePlayerMovement player;
    private List<Vector2Int> walkableCells;
    private HashSet<Vector2Int> walkableLookup;
    private HashSet<long> blockedEdges;
    private readonly List<Vector2Int> path = new();
    private System.Random random;
    private Vector2Int patrolTarget;
    private int pathIndex;
    private float nextRepathTime;
    private float nextAttackTime;
    private PrototypeMobWalkMotion walkMotion;
    private bool noticedPlayer;
    private PrototypeInventory playerInventory;
    private Vector2Int lastSeenPlayer;
    private float slowRemaining;
    private float huntUntil;
    private bool isBoss;
    private PrototypeGooCharge charge;
    private int maxHealth;
    private bool hasTakenDamage;
    private PrototypeMobs.MobData mob;
    private bool hasMobData;
    public event Action Defeated;
    /// <summary>Raised whenever the enemy takes damage and survives or dies.</summary>
    public event Action Damaged;
    /// <summary>Raised when this enemy strikes at the ranger (presentation hooks: bites, chomps, swings).</summary>
    public event Action Attacked;
    /// <summary>Raised when the enemy dodges a hit (see TryEvade).</summary>
    public event Action Evaded;
    private Renderer[] extraRenderers;

    /// <summary>Extra renderers (e.g. a face) that follow this enemy's fog visibility.</summary>
    public void AttachExtraRenderers(Renderer[] renderers)
    {
        if (extraRenderers == null || extraRenderers.Length == 0) extraRenderers = renderers;
        else
        {
            var all = new Renderer[extraRenderers.Length + renderers.Length];
            extraRenderers.CopyTo(all, 0);
            renderers.CopyTo(all, extraRenderers.Length);
            extraRenderers = all;
        }
        SetVisible(IsVisible);
    }

    public bool IsAlive => health > 0 && this != null;
    public bool IsAwake { get; private set; }
    public bool IsSlowed => slowRemaining > 0f;
    public int CurrentHealth => health;
    public int MaxHealth => maxHealth;
    public bool HasTakenDamage => hasTakenDamage;
    public bool IsVisible { get; private set; } = true;
    public bool IsBoss => isBoss;
    private float paralyzedUntil;

    /// <summary>Paralyzes the enemy (paralytic gas); refreshing extends it.</summary>
    public void Paralyze(float seconds) => paralyzedUntil = Mathf.Max(paralyzedUntil, Time.time + seconds);

    public bool IsWalkableCell(Vector2Int cell) => walkableLookup != null && walkableLookup.Contains(cell);

    /// <summary>World bounds of whatever represents this enemy on screen.</summary>
    public Bounds VisualBounds
    {
        get
        {
            if (modelRenderers == null || modelRenderers.Length == 0)
                return enemyRenderer != null ? enemyRenderer.bounds : new Bounds(transform.position, Vector3.one);
            var bounds = modelRenderers[0].bounds;
            for (var i = 1; i < modelRenderers.Length; i++) bounds.Encapsulate(modelRenderers[i].bounds);
            return bounds;
        }
    }

    /// <summary>Shows a 3D model instead of a colored shape; sleeping models are drawn darker.</summary>
    public void UseModel(GameObject model)
    {
        if (model == null) return;
        modelRenderers = model.GetComponentsInChildren<Renderer>(true);
        walkMotion = model.GetComponent<PrototypeMobWalkMotion>();
        tintBlock ??= new MaterialPropertyBlock();
        if (IsAwake) ApplyModelTint(Color.white);
        else ApplySleepVisual();
        SetVisible(IsVisible);
    }

    private void ApplyModelTint(Color tint)
    {
        if (modelRenderers == null) return;
        tintBlock.SetColor("_BaseColor", tint);
        tintBlock.SetColor("_Color", tint);
        foreach (var renderer in modelRenderers) renderer.SetPropertyBlock(tintBlock);
    }
    public string MobName => hasMobData ? mob.Name : "Enemy";
    /// <summary>The bestiary id ("rat", "gnoll", "crab", "mimic"; "goo" for the boss).</summary>
    public string MobId => isBoss ? "goo" : hasMobData ? mob.Id : "";

    private void Awake()
    {
        enemyRenderer = GetComponent<Renderer>();
        health = Mathf.Max(1, health);
        maxHealth = health;
        ApplySleepVisual();
        gameObject.AddComponent<PrototypeEnemyHealthBar>();
        gameObject.AddComponent<PrototypeHealthNumbers>();
    }

    public void Initialize(
        PrototypePlayerMovement targetPlayer,
        IReadOnlyList<Vector2Int> generatedWalkableCells,
        int randomSeed,
        IReadOnlyCollection<long> blockedRoomEdges = null)
    {
        player = targetPlayer;
        walkableCells = new List<Vector2Int>(generatedWalkableCells);
        walkableLookup = new HashSet<Vector2Int>(walkableCells);
        blockedEdges = blockedRoomEdges != null ? new HashSet<long>(blockedRoomEdges) : new HashSet<long>();
        random = new System.Random(randomSeed);
        ChoosePatrolTarget();
        // A kinematic body (moved by script as before) so doorway triggers notice the enemy and open.
        if (!TryGetComponent<Rigidbody>(out var body)) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused || !IsAlive || player == null || walkableCells == null || walkableCells.Count == 0)
        {
            return;
        }

        if (slowRemaining > 0f) slowRemaining = Mathf.Max(0f, slowRemaining - Time.deltaTime);
        // Paralytic gas: no moving, charging, or attacking.
        if (Time.time < paralyzedUntil) return;
        if (charge != null && charge.IsActive) return;

        // Game over: the run has ended, but the dungeon goes on. Awake monsters lose interest and
        // wander around the ranger's body; sleeping ones keep sleeping.
        if (playerStats == null) playerStats = player.GetComponent<PrototypePlayerStats>();
        if (playerStats != null && playerStats.IsDead)
        {
            WanderAroundCorpse();
            return;
        }

        if (playerInventory == null) playerInventory = player.GetComponent<PrototypeInventory>();
        // A Ring of Shadows shrinks how close the ranger must be to wake an enemy and how far an awake one sees.
        var notice = PrototypeRings.NoticeMultiplier(playerInventory);
        var sightRangeWorld = sightRangeCells * PrototypeLevelGenerator.TileSize * notice;
        var distanceToPlayer = player.transform.position - transform.position;
        if (playerStatuses == null) playerStatuses = player.GetComponent<PrototypeStatusEffects>();
        var invisible = playerStatuses != null && playerStatuses.Has(PrototypeStatusEffectType.Invisible);

        // Asleep: only the ranger coming close (in clear sight) wakes it here; hits, alarms and
        // a door the ranger opens into its room wake it elsewhere.
        if (!IsAwake)
        {
            var wakeWorld = wakeDistanceCells * PrototypeLevelGenerator.TileSize * notice;
            var planar = new Vector3(distanceToPlayer.x, 0f, distanceToPlayer.z);
            if (invisible || planar.sqrMagnitude > wakeWorld * wakeWorld || !HasClearSight(distanceToPlayer)) return;
            WakeUp();
            noticedPlayer = true;
            lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            return;
        }

        var canSeePlayer = !invisible && distanceToPlayer.sqrMagnitude <= sightRangeWorld * sightRangeWorld && HasClearSight(distanceToPlayer);
        // Goo hunts from the start: it always heads for the ranger (unless invisible).
        if (isBoss && !invisible && !canSeePlayer)
        {
            noticedPlayer = true;
            lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
        }

        // A hit keeps it hunting: slowed for a moment, but it keeps coming and keeps attacking.
        var hunting = !invisible && Time.time < huntUntil;
        if (canSeePlayer || hunting)
        {
            WakeUp();
            noticedPlayer = true;
            lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            if (canSeePlayer && charge != null && charge.TryStart()) return;
            var planarDistance = distanceToPlayer;
            planarDistance.y = 0f;
            if (canSeePlayer && planarDistance.magnitude <= attackRange)
            {
                AttackPlayer();
                return;
            }

            if (Time.time >= nextRepathTime)
            {
                RebuildPath(
                    PrototypeLevelGenerator.WorldToGrid(transform.position),
                    PrototypeLevelGenerator.WorldToGrid(player.transform.position));
                nextRepathTime = Time.time + repathInterval;
            }

            FollowPath(chaseSpeed);
            return;
        }

        // Hyper aggressive mobs, once on the hunt, track the ranger's real position out of sight.
        var relentless = noticedPlayer && hasMobData && mob.Aggressive && !invisible
            && distanceToPlayer.sqrMagnitude <= sightRangeWorld * sightRangeWorld * aggressivePursuitRanges * aggressivePursuitRanges;
        if (relentless) lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);

        // Awake enemies patrol until they notice the player; waking alone does not reveal the player.
        if (noticedPlayer)
        {
            // Goo's target moves, so it re-plans on the usual interval rather than at path end.
            if (Time.time >= nextRepathTime && (pathIndex >= path.Count || isBoss || relentless))
            {
                RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
                nextRepathTime = Time.time + repathInterval;
            }
            if (PrototypeLevelGenerator.WorldToGrid(transform.position) == lastSeenPlayer)
                noticedPlayer = false;
            else
            {
                FollowPath(chaseSpeed);
                return;
            }
        }

        if (pathIndex >= path.Count)
        {
            ChoosePatrolTarget();
        }

        FollowPath(patrolSpeed);
    }

    /// <summary>Name for messages and the combat log.</summary>
    public string DisplayName => isBoss ? "Goo" : hasMobData ? mob.Name : "Enemy";

    /// <summary>
    /// Rolls this mob's evasion against an incoming bow shot or melee strike. Sleeping mobs never
    /// dodge. On a dodge: wakes up, shows "dodged", logs it and raises Evaded.
    /// </summary>
    public bool TryEvade()
    {
        if (!IsAlive || !hasMobData || mob.Evasion <= 0f || !IsAwake) return false;
        if (UnityEngine.Random.value >= mob.Evasion) return false;
        PrototypeFloatingText.Say(transform.position + Vector3.up * 2f, "dodged", new Color(0.75f, 0.9f, 1f));
        PrototypeGameLog.Add($"The {DisplayName} dodges your attack!");
        Evaded?.Invoke();
        return true;
    }

    public void TakeDamage(int damage, bool slowOnHit = false)
    {
        if (!IsAlive || damage <= 0)
        {
            return;
        }

        WakeUp();
        if (defense > 0) damage = Mathf.Max(1, damage - UnityEngine.Random.Range(0, defense + 1));
        if (slowOnHit && !isBoss && damage > 0) slowRemaining = hitSlowDuration;
        if (player != null)
        {
            noticedPlayer = true;
            huntUntil = Time.time + hitHuntSeconds;
            lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
        }
        health = (int)Math.Max(0L, (long)health - damage);
        hasTakenDamage = true;
        PrototypeGameLog.Add($"{DisplayName} takes {damage} damage ({health}/{maxHealth}).");
        Damaged?.Invoke();
        if (health <= 0)
        {
            PrototypeGameLog.Add($"{DisplayName} is defeated!");
            Defeated?.Invoke();
            Destroy(gameObject);
        }
    }

    /// <summary>Applies a regular mob's stats; call right after Initialize.</summary>
    public void Configure(PrototypeMobs.MobData data)
    {
        ApplyMobData(data);
        health = maxHealth = Mathf.Max(1, data.Health);
        hasTakenDamage = false;
        patrolSpeed *= data.SpeedMultiplier;
        chaseSpeed *= data.SpeedMultiplier;
        // Aggressive mobs sleep and wake like the rest; once awake they see farther and strike faster.
        if (data.Aggressive)
        {
            sightRangeCells = Mathf.RoundToInt(sightRangeCells * aggressiveSightMultiplier);
            attackCooldown = aggressiveAttackCooldown;
        }
        awakeColor = data.Color;
        sleepingColor = data.Color * 0.4f;
        sleepingColor.a = 1f;
        if (!IsAwake) ApplySleepVisual();
    }

    private void ApplyMobData(PrototypeMobs.MobData data)
    {
        mob = data;
        hasMobData = true;
        minAttackDamage = data.MinDamage;
        maxAttackDamage = Mathf.Max(data.MinDamage, data.MaxDamage);
        defense = Mathf.Max(0, data.Defense);
    }

    public void Heal(int amount)
    {
        if (!IsAlive || amount <= 0) return;
        health = Mathf.Min(maxHealth, health + amount);
    }

    /// <summary>Restores saved health, position, and wake state without triggering events.</summary>
    public void RestoreState(int savedHealth, Vector3 position, bool awake)
    {
        health = Mathf.Clamp(savedHealth, 1, maxHealth);
        hasTakenDamage = health < maxHealth;
        transform.position = new Vector3(position.x, transform.position.y, position.z);
        if (awake) WakeUp();
        path.Clear();
        pathIndex = 0;
    }

    public void ConfigureBoss(int bossHealth)
    {
        ApplyMobData(PrototypeMobs.Goo);
        isBoss = true;
        health = Mathf.Max(1, bossHealth);
        maxHealth = health;
        hasTakenDamage = false;
        // A little see-through (PrototypeGooFace makes the body material transparent).
        awakeColor = new Color(0.2f, 0.75f, 0.35f, 0.72f);
        patrolSpeed = 5f; // 2x the original 2.5
        chaseSpeed = 6f; // 2x the original 3
        // Reaches to the edge of its big model, not just its small body.
        attackRange = 4.2f;
        // Toughened: contact 3 damage every second while the ranger is close (was 2).
        attackDamage = 3;
        attackCooldown = bossContactInterval;
        WakeUp();
        charge = gameObject.AddComponent<PrototypeGooCharge>();
        charge.Initialize(player, chaseSpeed, attackDamage);
    }

    private bool HasClearSight(Vector3 offset)
    {
        var distance = offset.magnitude;
        if (distance < 0.01f) return true;
        foreach (var hit in Physics.RaycastAll(transform.position, offset / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform.IsChildOf(player.transform)) continue;
            if (hit.collider.name.StartsWith("Wall_") || hit.collider.name == "Door_Panel") return false;
        }
        return true;
    }

    public void WakeUp()
    {
        if (IsAwake)
        {
            return;
        }

        IsAwake = true;
        if (modelRenderers != null) ApplyModelTint(Color.white);
        else if (enemyRenderer != null)
        {
            enemyRenderer.material.color = awakeColor;
        }
    }

    /// <summary>
    /// Heard a noise (an alarm trap): wakes and heads for where it came from. It is not
    /// hunting the ranger yet; if it sees the ranger on the way it gives chase as usual, and if
    /// it reaches the spot and finds nothing it goes back to wandering.
    /// </summary>
    public void InvestigateNoise(Vector3 source)
    {
        if (!IsAlive) return;
        WakeUp();
        noticedPlayer = true;
        lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(source);
        RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
        nextRepathTime = Time.time + repathInterval;
    }

    public void AlertTo(PrototypePlayerMovement target)
    {
        if (!IsAlive || target == null) return;
        player = target;
        WakeUp();
        noticedPlayer = true;
        lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(target.transform.position);
        RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
    }

    private void AttackPlayer()
    {
        if (Time.time < nextAttackTime || player == null)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        // Face the ranger and play the bite (rat models only; presentation).
        var toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toPlayer, Vector3.up);
        if (walkMotion != null) walkMotion.PlayBite();
        Attacked?.Invoke();
        var stats = player.GetComponent<PrototypePlayerStats>();
        if (stats == null) return;
        if (playerInventory == null) playerInventory = player.GetComponent<PrototypeInventory>();
        if (PrototypeRings.RollEvasion(playerInventory, out var extra))
        {
            PrototypeGameLog.Add($"You dodge the {DisplayName}'s attack.");
            PrototypeFloatingText.Say(player.transform.position + Vector3.up * 2.5f, "dodged", new Color(0.6f, 1f, 0.7f));
            return;
        }
        PrototypeGameLog.Add($"{DisplayName} attacks you.");
        int dealt;
        if (isBoss)
        {
            var before = stats.CurrentHealth;
            stats.TakeDamage(bossContactDamage + extra);
            dealt = before - stats.CurrentHealth;
        }
        else dealt = stats.TakeAttackDamage(PrototypeMobs.RollDamage(minAttackDamage, maxAttackDamage) + extra);
        var thorns = PrototypeRings.ThornsDamage(playerInventory, dealt);
        if (thorns > 0)
        {
            PrototypeGameLog.Add($"Thorns wound the {DisplayName} for {thorns}.");
            TakeDamage(thorns);
        }
        if (dealt <= 0) PrototypeGameLog.Add("Your armor absorbs the blow.");
        if (dealt > 0 && hasMobData && mob.HasOnHitEffect && UnityEngine.Random.value < mob.OnHitChance)
        {
            var statuses = player.GetComponent<PrototypeStatusEffects>();
            // Bleeding.set(damage), like the albino rat in Pixel Dungeon.
            if (mob.OnHitEffect == PrototypeStatusEffectType.Bleeding) statuses?.Bleed(dealt);
            else statuses?.Apply(mob.OnHitEffect, mob.OnHitDuration);
        }
    }

    public void SetVisible(bool visible)
    {
        IsVisible = visible;
        if (extraRenderers != null)
            foreach (var renderer in extraRenderers) if (renderer != null) renderer.enabled = visible;
        if (modelRenderers != null)
        {
            foreach (var renderer in modelRenderers) renderer.enabled = visible;
        }
        else if (enemyRenderer != null)
        {
            enemyRenderer.enabled = visible;
        }
    }

    private PrototypePlayerStats playerStats;
    [Tooltip("After the ranger dies, awake monsters wander within this many cells of the body.")]
    [SerializeField] private int corpseWanderCells = 3;

    private void WanderAroundCorpse()
    {
        if (!IsAwake) return;
        noticedPlayer = false;
        if (pathIndex >= path.Count && Time.time >= nextRepathTime)
        {
            var corpse = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            var here = PrototypeLevelGenerator.WorldToGrid(transform.position);
            for (var attempt = 0; attempt < 12; attempt++)
            {
                var cell = corpse + new Vector2Int(random.Next(-corpseWanderCells, corpseWanderCells + 1), random.Next(-corpseWanderCells, corpseWanderCells + 1));
                if (cell == corpse || cell == here || !walkableLookup.Contains(cell)) continue;
                RebuildPath(here, cell);
                break;
            }
            // A short pause between strolls.
            nextRepathTime = Time.time + 0.5f + (float)random.NextDouble() * 1.5f;
        }
        FollowPath(patrolSpeed);
    }

    private void ChoosePatrolTarget()
    {
        if (random == null || walkableCells == null || walkableCells.Count == 0)
        {
            return;
        }

        patrolTarget = walkableCells[random.Next(walkableCells.Count)];
        RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), patrolTarget);
    }

    private void FollowPath(float speed)
    {
        if (pathIndex >= path.Count)
        {
            return;
        }

        var waypoint = PrototypeLevelGenerator.GridToWorld(path[pathIndex], transform.position.y);
        var offset = waypoint - transform.position;
        offset.y = 0f;

        if (offset.sqrMagnitude <= 0.25f)
        {
            pathIndex++;
            return;
        }

        var direction = offset.normalized;
        var actualSpeed = IsSlowed ? speed * hitSpeedMultiplier : speed;
        transform.position = Vector3.MoveTowards(transform.position, waypoint, actualSpeed * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private void RebuildPath(Vector2Int start, Vector2Int target)
    {
        path.Clear();
        pathIndex = 0;

        if (walkableLookup == null || walkableLookup.Count == 0)
        {
            return;
        }

        start = FindNearestWalkable(start);
        target = FindNearestWalkable(target);

        var frontier = new Queue<Vector2Int>();
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        frontier.Enqueue(start);
        cameFrom[start] = start;

        var directions = new[]
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        while (frontier.Count > 0)
        {
            var current = frontier.Dequeue();
            if (current == target)
            {
                break;
            }

            foreach (var direction in directions)
            {
                var next = current + direction;
                if (!walkableLookup.Contains(next) || cameFrom.ContainsKey(next) ||
                    blockedEdges.Contains(PrototypeLevelGenerator.EdgeKey(current, next)) ||
                    PrototypeDoor.IsClosedEdge(current, next) ||
                    PrototypeSheep.IsOccupied(next))
                {
                    continue;
                }

                frontier.Enqueue(next);
                cameFrom[next] = current;
            }
        }

        if (!cameFrom.ContainsKey(target))
        {
            return;
        }

        var reversePath = new List<Vector2Int>();
        var step = target;
        while (step != start)
        {
            reversePath.Add(step);
            step = cameFrom[step];
        }

        reversePath.Reverse();
        path.AddRange(reversePath);
    }

    private Vector2Int FindNearestWalkable(Vector2Int requested)
    {
        if (walkableLookup.Contains(requested))
        {
            return requested;
        }

        var nearest = walkableCells[0];
        var nearestDistance = (nearest - requested).sqrMagnitude;
        foreach (var cell in walkableCells)
        {
            var distance = (cell - requested).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = cell;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private void ApplySleepVisual()
    {
        if (modelRenderers != null) ApplyModelTint(new Color(0.45f, 0.45f, 0.5f));
        else if (enemyRenderer != null)
        {
            enemyRenderer.material.color = sleepingColor;
        }
    }
}
