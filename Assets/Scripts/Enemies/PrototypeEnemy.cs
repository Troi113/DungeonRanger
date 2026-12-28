using System.Collections.Generic;
using System;
using UnityEngine;

/// <summary>
/// Base class of every creature: health, sleeping and waking, sight, patrolling, chasing and a
/// melee attack. On its own it is a plain melee mob (rat, gnoll, brute...). Subclasses change
/// single steps through the protected virtual members below: PrototypeRangedEnemy,
/// PrototypeAggressiveEnemy, PrototypeBossEnemy and the creatures in Enemies/Mobs.
/// PrototypeEnemyFactory picks the class for a creature.
/// </summary>
public class PrototypeEnemy : MonoBehaviour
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
    [SerializeField] private int minAttackDamage = 1;
    [SerializeField] private int maxAttackDamage = 1;
    [Tooltip("Hits on this enemy are reduced by a random 0..defense, never below 1.")]
    [SerializeField] private int defense;
    [SerializeField] private float hitSlowDuration = 1.5f;
    [SerializeField, Range(0f, 1f)] private float hitSpeedMultiplier = 0.5f;
    [Tooltip("After being hit, the enemy hunts the ranger this long even out of sight (it never gives up mid-fight).")]
    [SerializeField] private float hitHuntSeconds = 10f;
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
    private bool noticedPlayer;
    private PrototypeInventory playerInventory;
    private Vector2Int lastSeenPlayer;
    private float slowRemaining;
    private float huntUntil;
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
    public virtual bool IsBoss => false;
    /// <summary>False for a creature whose body does not stay behind when it dies.</summary>
    public virtual bool LeavesCorpse => true;

    // ---------------- What subclasses can use ----------------

    protected PrototypePlayerMovement Player => player;
    protected PrototypeMobs.MobData Mob => mob;
    protected IReadOnlyList<Vector2Int> WalkableCells => walkableCells;
    protected float ChaseSpeed => chaseSpeed;
    protected float AttackCooldown => attackCooldown;
    protected bool IsAttackReady => Time.time >= nextAttackTime;
    protected virtual int RollAttackDamage() => PrototypeMobs.RollDamage(minAttackDamage, maxAttackDamage);

    protected void SetSpeeds(float patrol, float chase)
    {
        patrolSpeed = patrol;
        chaseSpeed = chase;
    }

    protected void SetAttackReach(float reach) => attackRange = reach;
    protected void SetAttackCooldown(float seconds) => attackCooldown = seconds;
    protected void MultiplySightRange(float multiplier) => sightRangeCells = Mathf.RoundToInt(sightRangeCells * multiplier);

    /// <summary>True while the hero is in sight and has not turned invisible (updated every frame it is awake).</summary>
    protected bool SeesHero { get; private set; }
    protected PrototypeStatusEffects HeroStatuses => playerStatuses;
    protected bool HeroIsWithin(float cells)
    {
        if (player == null) return false;
        var offset = player.transform.position - transform.position;
        offset.y = 0f;
        var reach = cells * PrototypeLevelGenerator.TileSize;
        return offset.sqrMagnitude <= reach * reach;
    }

    private Func<string, Vector3, int, List<PrototypeEnemy>> summoner;

    /// <summary>How this creature may call others onto its floor: (mob id or null for the floor's own, where, how many).</summary>
    public void SetSummoner(Func<string, Vector3, int, List<PrototypeEnemy>> summon) => summoner = summon;

    /// <summary>Calls creatures onto free cells around `center`; returns those that found room.</summary>
    protected List<PrototypeEnemy> Summon(string mobId, Vector3 center, int count) =>
        summoner != null && count > 0 ? summoner(mobId, center, count) : new List<PrototypeEnemy>();

    // ---------------- What subclasses can change ----------------

    /// <summary>Runs from the hero instead of fighting.</summary>
    protected virtual bool IsFleeing => false;
    /// <summary>False for a creature rooted to its spot.</summary>
    protected virtual bool CanMove => true;
    /// <summary>False for a creature that sleeps through everything until it is struck.</summary>
    public virtual bool WakesByItself => true;
    /// <summary>Last say on incoming damage, before armor.</summary>
    protected virtual int FilterDamage(int damage) => damage;
    /// <summary>What gas, fire or electricity does to it: positive hurts, negative heals, 0 nothing.</summary>
    protected virtual int DamageFrom(PrototypeBlobs.Kind kind, int damage) => damage;

    /// <summary>Always heads for the hero, seen or not (unless invisible).</summary>
    protected virtual bool AlwaysHunts => false;
    protected virtual bool CanBeSlowed => true;
    /// <summary>True while a special move is running and normal behaviour must wait.</summary>
    protected virtual bool IsBusy => false;
    /// <summary>A special move tried first whenever the hero is in sight; true when it starts.</summary>
    protected virtual bool TryStartSpecial() => false;
    /// <summary>An attack from beyond melee reach; true when the creature stands its ground for it.</summary>
    protected virtual bool TryRangedAttack(Vector3 planarOffset) => false;
    /// <summary>Once on the hunt, whether it knows where an unseen hero is.</summary>
    protected virtual bool TracksOutOfSight(float squaredDistance, float sightRangeWorld) => false;
    /// <summary>Deals a melee hit's damage and returns how much got through.</summary>
    protected virtual int DealMeleeDamage(PrototypePlayerStats stats, int extra) => stats.TakeAttackDamage(RollAttackDamage() + extra);
    /// <summary>A hit got through the hero's armor, after the usual status effect.</summary>
    protected virtual void OnHitLanded(int dealt) { }
    /// <summary>Took damage (may be dead already).</summary>
    protected virtual void OnDamageTaken(int damage) { }

    private float paralyzedUntil;
    protected bool IsParalyzed => Time.time < paralyzedUntil;

    /// <summary>Paralyzes the enemy (paralytic gas); refreshing extends it.</summary>
    public virtual void Paralyze(float seconds) => paralyzedUntil = Mathf.Max(paralyzedUntil, Time.time + seconds);

    /// <summary>Gas, fire or electricity touches it (blobs, firebolts).</summary>
    public void TakeBlobDamage(PrototypeBlobs.Kind kind, int damage)
    {
        var amount = DamageFrom(kind, damage);
        if (amount > 0) TakeDamage(amount);
        else if (amount < 0) Heal(-amount);
    }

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
    /// <summary>The bestiary id ("rat", "gnoll", "crab", "mimic", "goo", ...).</summary>
    public string MobId => hasMobData ? mob.Id : "";
    /// <summary>Asleep, or awake without having noticed the hero (sneak attacks).</summary>
    public bool IsUnaware => !IsAwake || !noticedPlayer;
    /// <summary>It sees the hero, or was hit moments ago and is still coming.</summary>
    public bool IsFightingHero => IsAlive && IsAwake && noticedPlayer && (SeesHero || Time.time < huntUntil);
    /// <summary>Gold this enemy has stolen (dropped when it dies).</summary>
    public int StolenGold { get; private set; }
    public void RestoreStolenGold(int amount) => StolenGold = Mathf.Max(0, amount);
    protected void AddStolenGold(int amount) => StolenGold += amount;
    /// <summary>An item it carries (stolen, or its own weapon); dropped when it dies.</summary>
    public PrototypeInventoryItem CarriedItem { get; set; }

    protected virtual void Awake()
    {
        enemyRenderer = GetComponent<Renderer>();
        health = Mathf.Max(1, health);
        maxHealth = health;
        ApplySleepVisual();
        gameObject.AddComponent<PrototypeEnemyHealthBar>();
        gameObject.AddComponent<PrototypeHealthNumbers>();
    }

    public virtual void Initialize(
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

    protected virtual void Update()
    {
        if (PrototypeGameUI.IsGamePaused || !IsAlive || player == null || walkableCells == null || walkableCells.Count == 0)
        {
            return;
        }

        if (slowRemaining > 0f) slowRemaining = Mathf.Max(0f, slowRemaining - Time.deltaTime);
        // Paralytic gas: no moving, charging, or attacking.
        if (IsParalyzed) return;
        if (IsBusy) return;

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

        SeesHero = false;
        // Asleep: only the ranger coming close (in clear sight) wakes it here; hits, alarms and
        // a door the ranger opens into its room wake it elsewhere.
        if (!IsAwake)
        {
            if (!WakesByItself) return;
            var wakeWorld = wakeDistanceCells * PrototypeLevelGenerator.TileSize * notice;
            var planar = new Vector3(distanceToPlayer.x, 0f, distanceToPlayer.z);
            if (invisible || planar.sqrMagnitude > wakeWorld * wakeWorld || !HasClearSight(distanceToPlayer)) return;
            WakeUp();
            noticedPlayer = true;
            lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            return;
        }

        var canSeePlayer = !invisible && distanceToPlayer.sqrMagnitude <= sightRangeWorld * sightRangeWorld && HasClearSight(distanceToPlayer);
        SeesHero = canSeePlayer;
        if (IsFleeing)
        {
            Flee();
            return;
        }

        // Bosses hunt from the start: they always head for the ranger (unless invisible).
        if (AlwaysHunts && !invisible && !canSeePlayer)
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
            if (canSeePlayer && TryStartSpecial()) return;
            var planarDistance = distanceToPlayer;
            planarDistance.y = 0f;
            if (canSeePlayer && planarDistance.magnitude <= attackRange)
            {
                AttackPlayer();
                return;
            }
            if (canSeePlayer && TryRangedAttack(planarDistance)) return;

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

        // Some mobs, once on the hunt, track the ranger's real position out of sight.
        var relentless = noticedPlayer && !invisible && TracksOutOfSight(distanceToPlayer.sqrMagnitude, sightRangeWorld);
        if (relentless) lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(player.transform.position);

        // Awake enemies patrol until they notice the player; waking alone does not reveal the player.
        if (noticedPlayer)
        {
            // A tracked target moves, so it re-plans on the usual interval rather than at path end.
            if (Time.time >= nextRepathTime && (pathIndex >= path.Count || AlwaysHunts || relentless))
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
    public string DisplayName => hasMobData ? mob.Name : "Enemy";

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

    public void TakeDamage(int damage, bool slowOnHit = false, bool ignoreArmor = false)
    {
        if (!IsAlive || damage <= 0)
        {
            return;
        }

        WakeUp();
        damage = FilterDamage(damage);
        if (damage <= 0) return;
        if (defense > 0 && !ignoreArmor) damage = Mathf.Max(1, damage - UnityEngine.Random.Range(0, defense + 1));
        if (slowOnHit && CanBeSlowed && damage > 0) slowRemaining = hitSlowDuration;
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
        OnDamageTaken(damage);
        if (health <= 0)
        {
            PrototypeGameLog.Add($"{DisplayName} is defeated!");
            Defeated?.Invoke();
            Destroy(gameObject);
        }
    }

    /// <summary>Applies this creature's stats; call right after Initialize.</summary>
    public virtual void Configure(PrototypeMobs.MobData data)
    {
        ApplyMobData(data);
        SetSpeeds(patrolSpeed * data.SpeedMultiplier, chaseSpeed * data.SpeedMultiplier);
        SetColors(data.Color, data.Color * 0.4f);
    }

    protected void SetColors(Color awake, Color sleeping)
    {
        awakeColor = awake;
        sleepingColor = sleeping;
        sleepingColor.a = 1f;
        if (!IsAwake) ApplySleepVisual();
    }

    /// <summary>The creature's identity, health and attack numbers.</summary>
    protected void ApplyMobData(PrototypeMobs.MobData data)
    {
        mob = data;
        hasMobData = true;
        health = maxHealth = Mathf.Max(1, data.Health);
        hasTakenDamage = false;
        minAttackDamage = data.MinDamage;
        maxAttackDamage = Mathf.Max(data.MinDamage, data.MaxDamage);
        defense = Mathf.Max(0, data.Defense);
    }

    public void Heal(int amount)
    {
        if (!IsAlive || amount <= 0) return;
        health = Mathf.Min(maxHealth, health + amount);
    }

    /// <summary>Gives part of its health away (a swarm splitting).</summary>
    protected void GiveHealth(int amount) => health = Mathf.Max(1, health - amount);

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

    /// <summary>Moves the enemy at once (a blinking boss) and drops its old path.</summary>
    public void BlinkTo(Vector3 position)
    {
        transform.position = new Vector3(position.x, transform.position.y, position.z);
        path.Clear();
        pathIndex = 0;
        nextRepathTime = 0f;
    }

    public bool CanSeePlayer()
    {
        if (player == null) return false;
        return HasClearSight(player.transform.position - transform.position);
    }

    /// <summary>Turns to the hero and starts an attack: its cooldown, and the event the model's motion plays on.</summary>
    protected void BeginAttack(Vector3 planarOffset, float cooldown)
    {
        nextAttackTime = Time.time + cooldown;
        FaceAlong(planarOffset);
        Attacked?.Invoke();
    }

    protected void FaceAlong(Vector3 planarOffset)
    {
        if (planarOffset.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(planarOffset, Vector3.up);
    }

    /// <summary>A bolt from this enemy struck the hero: the same dodge, armor and status rules as its melee hits.</summary>
    public void ResolveHit(int damage)
    {
        if (player == null) return;
        var stats = player.GetComponent<PrototypePlayerStats>();
        if (stats == null || stats.IsDead) return;
        if (playerInventory == null) playerInventory = player.GetComponent<PrototypeInventory>();
        if (DodgedByPlayer(out var extra)) return;
        PrototypeGameLog.Add($"{DisplayName} hits you.");
        ApplyOnHit(stats, stats.TakeAttackDamage(damage + extra));
    }

    private bool DodgedByPlayer(out int extra)
    {
        var dodged = PrototypeRings.RollEvasion(playerInventory, out extra);
        if (!dodged && player.TryGetComponent<PrototypeHero>(out var hero)) dodged = hero.RollDodge();
        if (!dodged) return false;
        PrototypeGameLog.Add($"You dodge the {DisplayName}'s attack.");
        PrototypeFloatingText.Say(player.transform.position + Vector3.up * 2.5f, "dodged", new Color(0.6f, 1f, 0.7f));
        return true;
    }

    /// <summary>What a landed hit does besides its damage: its status effect, then the subclass's own.</summary>
    private void ApplyOnHit(PrototypePlayerStats stats, int dealt)
    {
        if (dealt <= 0) { PrototypeGameLog.Add("Your armor absorbs the blow."); return; }
        if (!hasMobData) return;
        if (mob.HasOnHitEffect && UnityEngine.Random.value < mob.OnHitChance)
        {
            var statuses = player.GetComponent<PrototypeStatusEffects>();
            // Bleeding.set(damage), like the albino rat in Pixel Dungeon.
            if (mob.OnHitEffect == PrototypeStatusEffectType.Bleeding) statuses?.Bleed(dealt);
            else statuses?.Apply(mob.OnHitEffect, mob.OnHitDuration);
        }
        OnHitLanded(dealt);
    }

    private bool HasClearSight(Vector3 offset)
    {
        var distance = offset.magnitude;
        if (distance < 0.01f) return true;
        foreach (var hit in Physics.RaycastAll(transform.position, offset / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform.IsChildOf(player.transform)) continue;
            if (PrototypeSolids.IsWall(hit.collider)) return false;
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
        if (!IsAlive || (!IsAwake && !WakesByItself)) return;
        WakeUp();
        noticedPlayer = true;
        lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(source);
        RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
        nextRepathTime = Time.time + repathInterval;
    }

    public void AlertTo(PrototypePlayerMovement target)
    {
        if (!IsAlive || target == null || (!IsAwake && !WakesByItself)) return;
        player = target;
        WakeUp();
        noticedPlayer = true;
        lastSeenPlayer = PrototypeLevelGenerator.WorldToGrid(target.transform.position);
        RebuildPath(PrototypeLevelGenerator.WorldToGrid(transform.position), lastSeenPlayer);
    }

    private void AttackPlayer()
    {
        if (!IsAttackReady || player == null) return;
        var toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        BeginAttack(toPlayer, attackCooldown);
        var stats = player.GetComponent<PrototypePlayerStats>();
        if (stats == null) return;
        if (playerInventory == null) playerInventory = player.GetComponent<PrototypeInventory>();
        if (DodgedByPlayer(out var extra)) return;
        PrototypeGameLog.Add($"{DisplayName} attacks you.");
        var dealt = DealMeleeDamage(stats, extra);
        var thorns = PrototypeRings.ThornsDamage(playerInventory, dealt);
        if (thorns > 0)
        {
            PrototypeGameLog.Add($"Thorns wound the {DisplayName} for {thorns}.");
            TakeDamage(thorns);
        }
        ApplyOnHit(stats, dealt);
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

    private const int FleeSteps = 9;

    /// <summary>Runs along the walkable cells to whichever spot nearby is farthest from the hero.</summary>
    private void Flee()
    {
        if (Time.time >= nextRepathTime || pathIndex >= path.Count)
        {
            var here = PrototypeLevelGenerator.WorldToGrid(transform.position);
            var hero = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
            RebuildPath(here, FarthestFrom(hero, here));
            nextRepathTime = Time.time + repathInterval * 2f;
        }
        FollowPath(chaseSpeed);
    }

    private Vector2Int FarthestFrom(Vector2Int hero, Vector2Int here)
    {
        var best = here;
        var bestDistance = (here - hero).sqrMagnitude;
        var frontier = new List<Vector2Int> { here };
        var seen = new HashSet<Vector2Int> { here };
        for (var step = 0; step < FleeSteps && frontier.Count > 0; step++)
        {
            var next = new List<Vector2Int>();
            foreach (var cell in frontier)
                foreach (var direction in Directions)
                {
                    var to = cell + direction;
                    if (to == hero || !CanStep(cell, to) || !seen.Add(to)) continue;
                    next.Add(to);
                    var distance = (to - hero).sqrMagnitude;
                    if (distance > bestDistance) { bestDistance = distance; best = to; }
                }
            frontier = next;
        }
        return best;
    }

    private static readonly Vector2Int[] Directions = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

    private bool CanStep(Vector2Int from, Vector2Int to) =>
        walkableLookup.Contains(to) && !blockedEdges.Contains(PrototypeLevelGenerator.EdgeKey(from, to)) &&
        !PrototypeDoor.IsClosedEdge(from, to) && !PrototypeSheep.IsOccupied(to);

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
        if (pathIndex >= path.Count || !CanMove)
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

        while (frontier.Count > 0)
        {
            var current = frontier.Dequeue();
            if (current == target)
            {
                break;
            }

            foreach (var direction in Directions)
            {
                var next = current + direction;
                if (cameFrom.ContainsKey(next) || !CanStep(current, next))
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
