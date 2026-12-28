using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A single continuous run; explored floors remain in memory until restart.
/// Quitting saves the run (seed, player, and each visited floor's changes); death or victory deletes it.
/// </summary>
public sealed class PrototypeDungeonRun : MonoBehaviour
{
    private sealed class FloorState
    {
        public GameObject Root;
        public Vector3 UpPosition;
        public Vector3 DownPosition;
        public readonly List<PrototypeEnemy> Enemies = new();
        public PrototypeItemPickup[] GeneratedPickups;
        public PrototypeTrap[] Traps;
        public PrototypeChest Chest;
        public PrototypeChest GoldChest;
        public PrototypeFogOfWar Fog;
        public PrototypeLevelGenerator.Layout Layout;
        public int Number;
        // A chest that is really a mimic (at most one per floor), and what it holds.
        public PrototypeMimicChest MimicChest;
        public PrototypeInventoryItem MimicLoot;
        public bool MimicSprung;
        // This floor's boss (boss floors only), and whether its fight has begun.
        public PrototypeBossEnemy Boss;
        public bool BossMet;
        public PrototypeGoldPile[] GeneratedGold = System.Array.Empty<PrototypeGoldPile>();
        public PrototypeShop Shop;
        public PrototypeTomb Tomb;
    }

    // Rat models are drawn well beyond their hit box (2x the earlier 1.4x) so they read clearly from the camera.
    internal const float ModelLengthScale = 3.5f; // 1.25x the earlier 2.8
    private const string StairsModelPath = "KayKit/Dungeon/stairs";
    // Stairs fill their cell: nearly a tile wide and deep, rising to the top of the walls.
    private const float StairsWidth = PrototypeLevelGenerator.TileSize - 0.1f;
    private const float StairsDepth = PrototypeLevelGenerator.TileSize - 0.4f;
    private const float StairsHeight = 2.5f;
    // Share of boss floor cells seeded with water before smoothing (lower = less water).
    private const float BossWaterFill = 0.42f;
    // Goo's body radius in world units (its model is much bigger).

    [Tooltip("Chance that a creature is its rare variant: albino rat, bandit, shielded brute... (Pixel Dungeon uses 1 in 30).")]
    [SerializeField, Range(0f, 1f)] private float rareVariantChance = 1f / 30f;
    [SerializeField, Range(0f, 1f)] private float mimicChance = 0.35f;
    [Header("Special finds (regular floors)")]
    [SerializeField, Range(0f, 1f)] private float statueChance = 0.12f;
    [SerializeField] private int statueFromFloor = 3;
    [SerializeField, Range(0f, 1f)] private float piranhaChance = 0.2f;
    [SerializeField] private int piranhaPoolCells = 8;
    [SerializeField, Range(0f, 1f)] private float tombChance = 0.3f;
    [SerializeField] private int tombFromFloor = 6;
    [Header("Gold")]
    [SerializeField] private int goldPilesMin = 2;
    [SerializeField] private int goldPilesMax = 4;
    [SerializeField, Range(0f, 1f)] private float goldDropChance = 0.35f;
    [Tooltip("A boss drops this much gold times its region number (1-5).")]
    [SerializeField] private int bossGoldPerRegion = 80;
    [Header("Floors")]
    // Share of regular enemies that start awake and wandering (the rest sleep).
    [SerializeField, Range(0f, 1f)] private float wanderingChance = 0.2f;
    // Share of doors (outside the starting room, floors 1-4) generated hidden.
    [SerializeField, Range(0f, 1f)] private float hiddenDoorChance = 0.15f;

    private PrototypePlayerMovement player;
    private GameObject floorRoot;
    private readonly Dictionary<int, FloorState> floors = new();
    private int runSeed;
    private readonly PrototypeQuestLog quests = new();
    // Floors visited earlier but not in the scene right now: only the current floor and its
    // neighbours stay loaded, the rest wait here as save data and are rebuilt when entered again.
    private readonly Dictionary<int, PrototypeFloorSave> storedFloors = new();

    private FloorState Current => floors.TryGetValue(Floor, out var state) ? state : null;
    private PrototypeEnemy CurrentBoss => Current?.Boss;

    /// <summary>Like Pixel Dungeon, the way back up is sealed once the hero meets the boss, until it dies.</summary>
    public bool IsBossSealed => Current is { BossMet: true } state && state.Boss != null && state.Boss.IsAlive;

    /// <summary>The boss while the sealed fight is on (drives the boss health bar), otherwise null.</summary>
    public PrototypeEnemy ActiveBoss => IsBossSealed ? CurrentBoss : null;

    public bool HasWayDown => Floor < PrototypeRegions.FinalFloor;

    /// <summary>A living boss keeps the stairs down shut.</summary>
    public bool IsWayDownSealed => CurrentBoss != null && CurrentBoss.IsAlive;

    private void Update()
    {
        var state = Current;
        if (state == null || state.BossMet || state.Boss == null || !state.Boss.IsAlive || player == null) return;
        // The fight (intro, seal, boss bar, boss music) starts the moment the hero and the boss meet:
        // in the same room (any room; bosses hunt across the floor) or close by in a corridor.
        if (!HeroMeetsBoss(state)) return;
        state.BossMet = true;
        var boss = state.Boss;
        boss.AlertTo(player);
        // Comic-book intro first; the seal notice shows, and the boss starts its moves, when play resumes.
        PrototypeBossIntro.Play(boss.transform, boss.DisplayName, PrototypeRegions.Of(state.Number).BossSubtitle, () =>
        {
            PrototypeGameUI.ShowNotice("The way back is sealed!");
            if (boss != null) boss.Engage();
        });
    }

    [SerializeField] private float bossMeetDistanceCells = 3f;

    private bool HeroMeetsBoss(FloorState state)
    {
        // Only once the boss is actually on screen: lit by the fog of war (read only) and not behind a
        // wall or closed door, so the intro's camera always has it to show.
        var boss = state.Boss;
        if (!boss.IsVisible || !ClearSightTo(boss)) return false;
        var playerCell = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
        var bossCell = PrototypeLevelGenerator.WorldToGrid(boss.transform.position);
        if ((playerCell - bossCell).sqrMagnitude <= bossMeetDistanceCells * bossMeetDistanceCells) return true;
        if (state.Layout == null) return false;
        foreach (var room in state.Layout.RoomBounds)
        {
            // The doorway counts as part of the room.
            var grown = new RectInt(room.xMin - 1, room.yMin - 1, room.width + 2, room.height + 2);
            if (grown.Contains(playerCell) && grown.Contains(bossCell)) return true;
        }
        return false;
    }

    private bool ClearSightTo(PrototypeEnemy boss)
    {
        var from = player.transform.position + Vector3.up;
        var offset = boss.transform.position + Vector3.up - from;
        var distance = offset.magnitude;
        if (distance < 0.01f) return true;
        foreach (var hit in Physics.RaycastAll(from, offset / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (PrototypeSolids.IsWall(hit.collider)) return false;
        return true;
    }

    private static RectInt RoomContaining(PrototypeLevelGenerator.Layout layout, Vector2Int cell)
    {
        foreach (var room in layout.RoomBounds) if (room.Contains(cell)) return room;
        return layout.RoomBounds.Count > 0 ? layout.RoomBounds[layout.RoomBounds.Count - 1] : new RectInt(cell.x - 2, cell.y - 2, 5, 5);
    }
    private bool runEnded;
    public int Floor { get; private set; }
    public bool Victory { get; private set; }
    /// <summary>The current floor's fog of war (for the minimap), or null.</summary>
    public PrototypeFogOfWar CurrentFog => floors.TryGetValue(Floor, out var state) ? state.Fog : null;

    /// <summary>The current floor's up and down stairs positions (the last floor has no down stairs).</summary>
    public bool TryGetStairs(out Vector3 up, out Vector3 down, out bool hasDown)
    {
        up = down = Vector3.zero;
        hasDown = HasWayDown;
        if (!floors.TryGetValue(Floor, out var state)) return false;
        up = state.UpPosition;
        down = state.DownPosition;
        return true;
    }

    /// <summary>The merchant's position, for the minimap (false on floors without a shop).</summary>
    public bool TryGetShop(out Vector3 position)
    {
        var shop = Current?.Shop;
        position = shop != null ? shop.transform.position : Vector3.zero;
        return shop != null;
    }

    /// <summary>This floor's enemies in creation order (dead ones are null).</summary>
    public IReadOnlyList<PrototypeEnemy> CurrentEnemies => Current?.Enemies;

    /// <summary>Parent for items dropped or thrown on the current floor.</summary>
    public Transform CurrentFloorRoot => floorRoot != null ? floorRoot.transform : transform;

    public void Initialize(PrototypePlayerMovement ranger)
    {
        player = ranger;
        WatchPlayerDeath();
        var saved = PrototypeSaveSystem.ConsumeContinue();
        if (saved != null && RestoreRun(saved)) return;

        runSeed = Random.Range(1, 1000000);
        player.GetComponent<PrototypeScrolls>().Initialize(runSeed);
        player.GetComponent<PrototypePotions>()?.Initialize(runSeed);
        PrototypeRings.Initialize(runSeed);
        quests.Initialize(this, runSeed);
        player.GetComponent<PrototypeHero>()?.LearnStartingItems();
        PrototypeKeys.Clear();
        Floor = 1;
        EnterFloor(false);
    }

    public void Descend()
    {
        if (!HasWayDown || IsWayDownSealed || player.GetComponent<PrototypePlayerStats>().IsDead) return;
        Floor++;
        PrototypeGameLog.Add($"You descend to floor {Floor} ({PrototypeRegions.Of(Floor).Name}).");
        EnterFloor(false);
    }

    public void Ascend()
    {
        if (Floor <= 1 || player.GetComponent<PrototypePlayerStats>().IsDead) return;
        Floor--;
        PrototypeGameLog.Add($"You climb up to floor {Floor}.");
        EnterFloor(true);
    }

    public void Restart()
    {
        player.gameObject.SetActive(false);
        Destroy(player.gameObject);
        player = PrototypeBootstrap.CreatePlayer(transform,
            PrototypeBootstrap.CreateMaterial("Prototype Player Material", new Color(0.85f, 0.66f, 0.18f)), Vector3.up);
        GetComponent<PrototypeGameUI>().Initialize(player.gameObject);
        var follow = Camera.main != null ? Camera.main.GetComponent<PrototypeCameraFollow>() : null;
        if (follow != null) follow.Target = player.transform;
        PrototypeHeroDeath.RestoreCamera();
        WatchPlayerDeath();
        runSeed = Random.Range(1, 1000000);
        player.GetComponent<PrototypeScrolls>().Initialize(runSeed);
        player.GetComponent<PrototypePotions>()?.Initialize(runSeed);
        Floor = 1;
        Victory = false;
        runEnded = false;
        Score = 0;
        ElapsedSeconds = 0f;
        DeepestFloor = 1;
        PrototypeKeys.Clear();
        PrototypeRings.Initialize(runSeed);
        quests.Initialize(this, runSeed);
        player.GetComponent<PrototypeHero>()?.LearnStartingItems();
        ClearFloors();
        EnterFloor(false);
    }

    private void ClearFloors()
    {
        foreach (var state in floors.Values)
        {
            state.Root.SetActive(false);
            Destroy(state.Root);
        }
        floors.Clear();
        storedFloors.Clear();
        floorRoot = null;
    }

    private void WatchPlayerDeath()
    {
        var stats = player.GetComponent<PrototypePlayerStats>();
        if (stats != null) stats.Died += EndRun;
    }

    /// <summary>A finished run (death or victory) leaves no game in progress.</summary>
    private void EndRun()
    {
        if (!runEnded) PrototypeLeaderboard.Record(Score, DeepestFloor, ElapsedSeconds, Victory);
        runEnded = true;
        PrototypeSaveSystem.Delete();
    }

    // ---------------- Score ----------------

    private const int PointsPerNewFloor = 100;
    private const int VictoryBonus = 1000;
    // Victory time bonus: up to this many points, minus one per second of play.
    private const int MaxTimeBonus = 3600;

    public int Score { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public int DeepestFloor { get; private set; } = 1;

    /// <summary>
    /// Pixel Dungeon experience: a rat gives 1 (none once the hero is above level 5, the rat's
    /// max level); Goo gives 10.
    /// </summary>
    private void GrantKillExperience(PrototypeMobs.MobData data)
    {
        var stats = player != null ? player.GetComponent<PrototypePlayerStats>() : null;
        if (stats == null) return;
        // The deeper regions carry their own experience; the sewers keep this table:
        // Pixel Dungeon EXP and max level: rat 1 (to level 5), gnoll 2 (to 8), crab 3 (to 9), mimic 2 + 2 * (depth - 1) / 5.
        var experience = data.Experience > 0 ? (stats.Level <= data.MaxLevel ? data.Experience : 0) : data.Id switch
        {
            "goo" => 10,
            // Split swarms, wraiths and what bosses call up teach nothing (they only have points).
            _ when data.Points > 0 => 0,
            "gnoll" => stats.Level <= 8 ? 2 : 0,
            "crab" => stats.Level <= 9 ? 3 : 0,
            "mimic" => 2 + 2 * (Floor - 1) / 5,
            _ => stats.Level <= 5 ? 1 : 0
        };
        if (stats.EarnExperience(experience) > 0)
        {
            var talents = player.GetComponent<PrototypeTalents>();
            PrototypeGameUI.ShowNotice(talents != null && talents.PointsAvailable > 0
                ? $"Level up! Level {stats.Level}. Talent point ready - press O."
                : $"Level up! You are now level {stats.Level}.");
        }
    }

    private static int KillPoints(PrototypeMobs.MobData data) => data.Points > 0 ? data.Points : data.Id switch
    {
        "goo" => 500,
        "albino_rat" => 30,
        "gnoll" => 20,
        "crab" => 30,
        "mimic" => 50,
        _ => 10
    };

    private void LateUpdate()
    {
        // The run clock counts unpaused play time only (timeScale is 0 while paused).
        if (runEnded || Victory || player == null) return;
        var stats = player.GetComponent<PrototypePlayerStats>();
        if (stats != null && !stats.IsDead) ElapsedSeconds += Time.deltaTime;
    }

    private void EnterFloor(bool arrivingFromBelow)
    {
        PrototypeKeys.CurrentFloor = Floor;
        if (floorRoot != null)
        {
            floorRoot.SetActive(false);
        }
        StoreFarFloors();
        PrototypeDungeonDressing.UseRegionOf(Floor);

        if (floors.TryGetValue(Floor, out var existing))
        {
            floorRoot = existing.Root;
            MovePlayer(arrivingFromBelow ? existing.DownPosition : existing.UpPosition);
            floorRoot.SetActive(true);
            existing.Fog.RefreshNow();
            return;
        }

        if (storedFloors.TryGetValue(Floor, out var stored))
        {
            storedFloors.Remove(Floor);
            var rebuilt = BuildFloor(Floor, stored);
            MovePlayer(arrivingFromBelow ? rebuilt.DownPosition : rebuilt.UpPosition);
            rebuilt.Fog.RefreshNow();
            return;
        }

        var state = BuildFloor(Floor, null);
        AnnounceFloor();
        if (Floor > DeepestFloor)
        {
            DeepestFloor = Floor;
            Score += PointsPerNewFloor;
        }
        MovePlayer(state.UpPosition);
    }

    /// <summary>Turns floors more than one away from the current one into save data and frees them.</summary>
    private void StoreFarFloors()
    {
        var far = new List<int>();
        foreach (var number in floors.Keys) if (Mathf.Abs(number - Floor) > 1) far.Add(number);
        foreach (var number in far)
        {
            var state = floors[number];
            foreach (var thrown in state.Root.GetComponentsInChildren<PrototypeThrownItem>(true)) thrown.LandNow();
            storedFloors[number] = CaptureFloor(number, state);
            state.Root.SetActive(false);
            Destroy(state.Root);
            floors.Remove(number);
        }
    }

    /// <summary>First visit: names a new region, and points out a shop.</summary>
    private void AnnounceFloor()
    {
        if (PrototypeRegions.IsFinalFloor(Floor)) PrototypeGameUI.ShowNotice("Silence. The Amulet is here.");
        else if (PrototypeRegions.IsShopFloor(Floor)) PrototypeGameUI.ShowNotice($"You enter the {PrototypeRegions.Of(Floor).Name}. A merchant trades somewhere on this floor.");
    }

    /// <summary>
    /// Turns some doors into hidden doors (seeded, so a reload hides the same ones). Doors of the
    /// starting room always stay visible, so the ranger is never walled in at the start.
    /// </summary>
    /// <summary>
    /// Two regular floors of every region (picked from the run seed, never the same floor) get a
    /// locked treasure room. One of their gold chests holds a wand and the other a ring (`ring`
    /// says which). Shop floors never have one: the shop takes the dead-end room.
    /// </summary>
    private bool IsTreasureFloor(int floorNumber, out bool ring)
    {
        ring = false;
        if (!PrototypeRegions.IsRegularFloor(floorNumber)) return false;
        var region = PrototypeRegions.Index(floorNumber);
        var local = PrototypeRegions.FloorInRegion(floorNumber);
        var random = new System.Random(runSeed + 4040 + region * 7717);
        var lowest = region == 0 ? 1 : 2;
        var count = 5 - lowest;
        var first = lowest + random.Next(count);
        var second = lowest + random.Next(count - 1);
        if (second >= first) second++;
        var ringOnFirst = random.Next(2) == 0;
        ring = local == first ? ringOnFirst : !ringOnFirst;
        return local == first || local == second;
    }

    private void HideDoors(PrototypeLevelGenerator.Layout layout, int seed)
    {
        var random = new System.Random(seed + 6161);
        var spawnRoom = RoomContaining(layout, PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn));
        foreach (var door in floorRoot.GetComponentsInChildren<PrototypeDoor>(true))
        {
            var roll = random.NextDouble();
            // Locked treasure-room doors and the shop's doors are never hidden.
            if (layout.HasShop && (layout.ShopRoom.Contains(door.Cell) || layout.ShopRoom.Contains(door.Cell + door.Direction))) continue;
            if (door.IsLocked || spawnRoom.Contains(door.Cell) || spawnRoom.Contains(door.Cell + door.Direction)) continue;
            if (roll < hiddenDoorChance) door.Hide();
        }
    }

    /// <summary>
    /// Water on every regular floor, like Pixel Dungeon's sewers: Patch.generate(0.45, 5), or 0.60 on
    /// a "water feeling" floor (1 in 10 below floor 1), painted only on plain floor: stairs, doorways,
    /// traps and chests stay dry. Its own seeded random, so the rest of the floor is unchanged.
    /// </summary>
    private static void CreateRegularWater(int floorNumber, int seed, PrototypeLevelGenerator.Layout layout, FloorState state)
    {
        var flooded = floorNumber > 1 && new System.Random(seed + 9292).Next(10) == 0;
        var dry = new List<Vector2Int>
        {
            PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn),
            PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn)
        };
        foreach (var door in state.Root.GetComponentsInChildren<PrototypeDoor>(true)) { dry.Add(door.Cell); dry.Add(door.Cell + door.Direction); }
        foreach (var trap in state.Traps) dry.Add(PrototypeLevelGenerator.WorldToGrid(trap.transform.position));
        if (state.Chest != null) dry.Add(PrototypeLevelGenerator.WorldToGrid(state.Chest.transform.position));
        if (state.GoldChest != null) dry.Add(PrototypeLevelGenerator.WorldToGrid(state.GoldChest.transform.position));
        PrototypeSewerWater.Create(state.Root.transform, layout.WalkableCells, seed,
            flooded ? PrototypeSewerWater.FloodedFill : PrototypeSewerWater.SewerFill, 5, dry);
    }

    /// <summary>Generates a floor from the run seed, applying saved changes when restoring.</summary>
    private FloorState BuildFloor(int floorNumber, PrototypeFloorSave saved)
    {
        floorRoot = new GameObject($"Generated_Floor_{floorNumber}");
        floorRoot.transform.SetParent(transform, false);
        var seed = runSeed + floorNumber * 1000;
        var region = PrototypeRegions.Of(floorNumber);
        var regular = PrototypeRegions.IsRegularFloor(floorNumber);
        PrototypeDungeonDressing.UseRegionOf(floorNumber);
        var generator = new PrototypeLevelGenerator();
        // Boss floors follow Pixel Dungeon's SewerBossLevel: a normal layout (entrance room, tunnels,
        // boss room at the far end) rather than a bare arena. The Amulet's floor is a single room.
        var layout = PrototypeRegions.IsFinalFloor(floorNumber)
            ? generator.BuildBossArena(floorRoot.transform, seed)
            : generator.Build(floorRoot.transform, seed, false, floorNumber, runSeed, IsTreasureFloor(floorNumber, out var treasureRing),
                treasureRing, PrototypeRegions.IsShopFloor(floorNumber));

        PrototypeDungeonDressing.Apply(floorRoot.transform, seed);
        var state = new FloorState { Root = floorRoot, UpPosition = layout.PlayerSpawn, DownPosition = layout.ExitSpawn, Layout = layout,
            Number = floorNumber };
        floors.Add(floorNumber, state);
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        CreateStairs(layout.PlayerSpawn, false, walkable);
        if (floorNumber < PrototypeRegions.FinalFloor) CreateStairs(layout.ExitSpawn, true, walkable);

        // Generation is deterministic, so creation order identifies objects across save/load.
        state.GeneratedPickups = floorRoot.GetComponentsInChildren<PrototypeItemPickup>(true);
        for (var i = 0; i < state.GeneratedPickups.Length; i++) state.GeneratedPickups[i].GeneratedIndex = i;
        state.Traps = floorRoot.GetComponentsInChildren<PrototypeTrap>(true);
        foreach (var chest in floorRoot.GetComponentsInChildren<PrototypeChest>(true))
            if (chest.IsGold) state.GoldChest = chest;
            else state.Chest = chest;
        if (regular)
        {
            HideDoors(layout, seed);
            CreateRegularWater(floorNumber, seed, layout, state);
            PlaceMimic(state, seed);
            PlaceGold(state, seed);
            if (layout.HasShop) state.Shop = PrototypeShop.Create(floorRoot.transform, layout.ShopRoom, seed, floorNumber);

            var mobRandom = new System.Random(seed + 77);
            // Most enemies start asleep; a few are already wandering.
            var wanderRandom = new System.Random(seed + 78);
            foreach (var position in layout.EnemySpawns)
            {
                var data = PrototypeBestiary.ForFloor(floorNumber, mobRandom, rareVariantChance);
                var enemy = CreateEnemy(position, layout, seed + state.Enemies.Count, data);
                if (wanderRandom.NextDouble() < wanderingChance && enemy.WakesByItself) enemy.WakeUp();
                state.Enemies.Add(enemy);
            }
            PlaceStatue(state, seed);
            PlacePiranhas(state, seed);
            PlaceTomb(state, seed);
            PlaceQuestGiver(state, seed);
        }
        else if (PrototypeRegions.IsBossFloor(floorNumber)) CreateFloorBoss(state, region, seed);
        else
        {
            if (saved == null) PrototypeVictoryAmulet.Create(floorRoot.transform, layout.ExitSpawn, this);
            CreateRoomWater(layout, seed);
        }

        // Presentation only: sewer life (moss and algae, fireflies and beetles), or the region's own props.
        if (region.Props == PrototypeRegions.Decor.Sewer)
        {
            PrototypeSewerMoss.Create(floorRoot.transform, layout.WalkableCells, seed);
            PrototypeSewerCritters.Create(floorRoot.transform, layout.RoomBounds, seed);
        }
        else PrototypeRegionDecor.Create(floorRoot.transform, layout, seed, region.Props);
        // Those who never got out: remains along the walls, old blood and claw marks.
        var bloodSpots = PrototypeDungeonRemains.Create(floorRoot.transform, layout, seed);
        PrototypeDungeonStains.Create(floorRoot.transform, layout.WalkableCells, seed, bloodSpots);

        // Saved changes are applied before fog and the wake director collect their enemies.
        if (saved != null) ApplyFloorSave(state, saved);

        // Sleeping enemies wake only when the ranger comes close, hits them, sets off an alarm,
        // or (sometimes) opens a door into their room; there is no timed waking any more.
        // Pixel Dungeon blobs (gas and fire) live on this floor's grid.
        floorRoot.AddComponent<PrototypeBlobs>().Initialize(layout.WalkableCells, layout.BlockedEdges, floorNumber);
        floorRoot.AddComponent<PrototypeBlobSounds>();
        state.Fog = floorRoot.AddComponent<PrototypeFogOfWar>();
        state.Fog.Initialize(player, layout.WalkableCells, floorRoot.transform, layout.BlockedEdges, layout.RoomBounds);
        if (saved != null) state.Fog.RestoreExplored(DecodeCells(saved.VisitedCells), DecodeCells(saved.MappedCells));
        return state;
    }

    /// <summary>
    /// The floor's boss waits in the boss room (the room farthest along the generated path) and can
    /// hunt the hero through the corridors. Its death opens both stairs and drops the reward.
    /// </summary>
    private void CreateFloorBoss(FloorState state, PrototypeRegions.Region region, int seed)
    {
        var layout = state.Layout;
        var boss = (PrototypeBossEnemy)CreateEnemy(layout.ExitSpawn, layout, seed + 500, region.Boss);
        var bossFloor = state.Root.transform;
        var number = state.Number;
        boss.Defeated += () =>
        {
            var hero = player != null ? player.GetComponent<PrototypeHero>() : null;
            var mastery = hero != null && PrototypeRegions.Index(number) >= PrototypeHero.SubclassRegion && hero.UnlockSubclass();
            PrototypeGameUI.ShowNotice(mastery
                ? $"{region.Boss.Name} is defeated! Press O to choose your mastery."
                : $"{region.Boss.Name} is defeated. The way down is open!", 4f);
            var at = boss.transform.position;
            PrototypeGoldPile.Create(bossFloor, at + Vector3.right * 1.3f, bossGoldPerRegion * (PrototypeRegions.Index(number) + 1));
            PrototypeItemPickup.CreateForItem(bossFloor, new Vector3(at.x - 1.3f, 0f, at.z), new PrototypeInventoryItem("scroll_upgrade"));
        };
        state.Enemies.Add(boss);
        state.Boss = boss;
        CreateRoomWater(layout, seed);
    }

    /// <summary>
    /// Water on boss floors and the Amulet's floor (Goo heals in it); stairs and spawns stay dry. The lower
    /// fill, smoothed by majority vote, leaves scattered pools instead of PD's half-flooded floor.
    /// </summary>
    private void CreateRoomWater(PrototypeLevelGenerator.Layout layout, int seed) =>
        PrototypeSewerWater.Create(floorRoot.transform, layout.WalkableCells, seed, BossWaterFill, 5,
            new[] { PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn), PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn) });

    /// <summary>
    /// A few gold piles on free room cells. Uses its own seeded random and comes after everything
    /// else, so the rest of the floor stays the same as before gold existed.
    /// </summary>
    private void PlaceGold(FloorState state, int seed)
    {
        var random = new System.Random(seed + 9393);
        var layout = state.Layout;
        var avoid = new HashSet<Vector2Int>
        {
            PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn),
            PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn)
        };
        foreach (var trap in state.Traps) avoid.Add(PrototypeLevelGenerator.WorldToGrid(trap.transform.position));
        foreach (var thing in state.Root.GetComponentsInChildren<PrototypeInteractable>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(thing.transform.position));
        var cells = new List<Vector2Int>();
        foreach (var room in layout.RoomBounds)
        {
            if ((layout.HasShop && room.Equals(layout.ShopRoom)) || (layout.HasTreasureRoom && room.Equals(layout.TreasureRoom))) continue;
            for (var x = room.xMin; x < room.xMax; x++)
            for (var y = room.yMin; y < room.yMax; y++)
                if (!avoid.Contains(new Vector2Int(x, y))) cells.Add(new Vector2Int(x, y));
        }
        var piles = new List<PrototypeGoldPile>();
        var count = random.Next(goldPilesMin, goldPilesMax + 1);
        for (var i = 0; i < count && cells.Count > 0; i++)
        {
            var pick = random.Next(cells.Count);
            var pile = PrototypeGoldPile.Create(state.Root.transform, PrototypeLevelGenerator.GridToWorld(cells[pick], 0f), PrototypeGold.PileAmount(state.Number, random));
            pile.GeneratedIndex = i;
            piles.Add(pile);
            cells.RemoveAt(pick);
        }
        state.GeneratedGold = piles.ToArray();
    }

    public void CollectAmulet()
    {
        if (Victory) return;
        Victory = true;
        Score += VictoryBonus + Mathf.Max(0, MaxTimeBonus - Mathf.FloorToInt(ElapsedSeconds));
        EndRun();
        PrototypeVictoryScreen.Show();
    }

    // ---------------- Saving ----------------

    /// <summary>Saves the run in progress; a dead or finished run is deleted instead.</summary>
    public void SaveRun()
    {
        var stats = player != null ? player.GetComponent<PrototypePlayerStats>() : null;
        if (runEnded || Victory || stats == null || stats.IsDead)
        {
            PrototypeSaveSystem.Delete();
            return;
        }

        foreach (var thrown in GetComponentsInChildren<PrototypeThrownItem>()) thrown.LandNow();

        var data = new PrototypeSaveData
        {
            RunSeed = runSeed,
            Floor = Floor,
            PlayerX = player.transform.position.x,
            PlayerZ = player.transform.position.z,
            Health = stats.CurrentHealth,
            Strength = stats.Strength,
            Level = stats.Level,
            Experience = stats.Experience,
            MaxHealth = stats.MaxHealth,
            HungerMovingTime = player.GetComponent<PrototypeHunger>()?.MovingTime ?? 0f,
            Score = Score,
            ElapsedSeconds = ElapsedSeconds,
            DeepestFloor = DeepestFloor,
            Gold = player.GetComponent<PrototypeGold>()?.Amount ?? 0
        };
        player.GetComponent<PrototypeHero>()?.Save(data);
        var inventory = player.GetComponent<PrototypeInventory>();
        for (var i = 0; i < inventory.Capacity; i++) data.Inventory.Add(PrototypeItemSave.From(inventory.GetSlot(i)));
        data.KnownScrolls.AddRange(player.GetComponent<PrototypeScrolls>().KnownScrolls);
        var talentRanks = player.GetComponent<PrototypeTalents>();
        if (talentRanks != null) data.TalentRanks.AddRange(talentRanks.Ranks);
        var knownPotions = player.GetComponent<PrototypePotions>();
        if (knownPotions != null) data.KnownPotions.AddRange(knownPotions.KnownPotions);
        data.KnownRings.AddRange(PrototypeRings.KnownIds());
        foreach (var pair in floors) data.Floors.Add(CaptureFloor(pair.Key, pair.Value));
        data.Floors.AddRange(storedFloors.Values);
        data.Quests = quests.Save();
        PrototypeSaveSystem.Save(data);
    }

    private void OnApplicationQuit()
    {
        if (player != null) SaveRun();
    }

    private static PrototypeFloorSave CaptureFloor(int floorNumber, FloorState state)
    {
        var save = new PrototypeFloorSave { Floor = floorNumber };
        for (var i = 0; i < state.GeneratedPickups.Length; i++)
            if (state.GeneratedPickups[i] == null || !state.GeneratedPickups[i].gameObject.activeSelf)
                save.TakenGeneratedPickups.Add(i);

        foreach (var pickup in state.Root.GetComponentsInChildren<PrototypeItemPickup>(true))
        {
            if (pickup.GeneratedIndex >= 0 || !pickup.gameObject.activeSelf || pickup.Item == null) continue;
            save.LooseItems.Add(new PrototypeLooseItemSave
            {
                Item = PrototypeItemSave.From(pickup.Item),
                X = pickup.transform.position.x,
                Z = pickup.transform.position.z
            });
        }

        for (var i = 0; i < state.GeneratedGold.Length; i++)
            if (state.GeneratedGold[i] == null || state.GeneratedGold[i].IsTaken) save.TakenGold.Add(i);
        foreach (var pile in state.Root.GetComponentsInChildren<PrototypeGoldPile>(true))
            if (pile.GeneratedIndex < 0 && !pile.IsTaken)
                save.LooseGold.Add(new PrototypeGoldSave { Amount = pile.Amount, X = pile.transform.position.x, Z = pile.transform.position.z });
        if (state.Shop != null) save.ShopSold.AddRange(state.Shop.SoldIndexes());

        // Generated enemies keep their place in the list even when dead (null), so the order always matches.
        foreach (var enemy in state.Enemies)
        {
            var alive = enemy != null && enemy.IsAlive;
            save.Enemies.Add(new PrototypeEnemySave
            {
                Alive = alive,
                Health = alive ? enemy.CurrentHealth : 0,
                X = alive ? enemy.transform.position.x : 0f,
                Z = alive ? enemy.transform.position.z : 0f,
                Awake = alive && enemy.IsAwake,
                StolenGold = alive ? enemy.StolenGold : 0,
                Carried = alive ? PrototypeItemSave.From(enemy.CarriedItem) : null,
                Mob = enemy != null && enemy.TryGetComponent<PrototypeSummoned>(out var summoned) ? summoned.MobId : null
            });
        }

        var doors = state.Root != null ? state.Root.GetComponentsInChildren<PrototypeDoor>(true) : System.Array.Empty<PrototypeDoor>();
        for (var i = 0; i < doors.Length; i++)
        {
            if (doors[i].IsBurnt || doors[i].IsBurning) save.BurntDoors.Add(i);
            if (doors[i].WasHidden && !doors[i].IsHidden) save.FoundDoors.Add(i);
            if (doors[i].WasLocked && !doors[i].IsLocked) save.UnlockedDoors.Add(i);
        }

        for (var i = 0; i < state.Traps.Length; i++)
        {
            if (state.Traps[i].IsActivated) save.ActivatedTraps.Add(i);
            if (state.Traps[i].WasRevealed) save.RevealedTraps.Add(i);
        }

        save.ChestOpened = state.Chest != null && state.Chest.IsOpened;
        save.GoldChestOpened = state.GoldChest != null && state.GoldChest.IsOpened;
        save.MimicSprung = state.MimicSprung;
        save.TombOpened = state.Tomb != null && state.Tomb.IsOpened;
        save.Keys = PrototypeKeys.Save(floorNumber);
        save.VisitedCells = EncodeCells(state.Fog.VisitedCells);
        save.MappedCells = EncodeCells(state.Fog.MappedCells);

        var amulet = state.Root.GetComponentInChildren<PrototypeVictoryAmulet>(true);
        if (amulet != null && amulet.gameObject.activeSelf)
        {
            save.AmuletPresent = true;
            save.AmuletX = amulet.transform.position.x;
            save.AmuletZ = amulet.transform.position.z;
        }
        return save;
    }

    // ---------------- Restoring ----------------

    private bool RestoreRun(PrototypeSaveData data)
    {
        if (data.Floors == null || data.Floors.Count == 0) return false;

        runSeed = data.RunSeed;
        PrototypeKeys.Clear();
        var scrolls = player.GetComponent<PrototypeScrolls>();
        scrolls.Initialize(runSeed);
        scrolls.RestoreKnown(data.KnownScrolls);
        var potions = player.GetComponent<PrototypePotions>();
        potions?.Initialize(runSeed);
        if (data.KnownPotions != null) potions?.RestoreKnown(data.KnownPotions);
        quests.Initialize(this, runSeed);
        quests.Restore(data.Quests);
        PrototypeRings.Initialize(runSeed);
        PrototypeRings.RestoreKnown(data.KnownRings);
        player.GetComponent<PrototypeTalents>()?.RestoreRanks(data.TalentRanks);

        var inventory = player.GetComponent<PrototypeInventory>();
        for (var i = 0; i < inventory.Capacity; i++)
            inventory.SetSlot(i, i < data.Inventory.Count ? data.Inventory[i].ToItem() : null);
        inventory.SortWandAndRingSlots();
        player.GetComponent<PrototypePlayerStats>().RestoreLevel(data.Level, data.Experience, data.MaxHealth);
        player.GetComponent<PrototypePlayerStats>().RestoreHealth(data.Health);
        if (data.Strength > 0) player.GetComponent<PrototypePlayerStats>().RestoreStrength(data.Strength);
        player.GetComponent<PrototypeHunger>()?.RestoreMovingTime(data.HungerMovingTime);
        player.GetComponent<PrototypeGold>()?.Restore(data.Gold);
        player.GetComponent<PrototypeHero>()?.Restore(data);
        Score = data.Score;
        ElapsedSeconds = data.ElapsedSeconds;
        DeepestFloor = Mathf.Max(1, data.DeepestFloor, data.Floor);

        foreach (var floorSave in data.Floors)
        {
            storedFloors[floorSave.Floor] = floorSave;
            // Unused keys stay in the tally even while their floor is not loaded.
            PrototypeKeys.Restore(floorSave.Floor, floorSave.Keys);
        }

        // Older saves kept keys in the inventory: they move to the key tally of the current floor.
        PrototypeKeys.CurrentFloor = Mathf.Clamp(data.Floor, 1, PrototypeRegions.FinalFloor);
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var slotItem = inventory.GetSlot(i);
            if (slotItem == null || !PrototypeKeys.IsKey(slotItem.ItemId)) continue;
            for (var k = 0; k < Mathf.Max(1, slotItem.Quantity); k++) PrototypeKeys.Add(PrototypeKeys.TypeOf(slotItem.ItemId));
            inventory.SetSlot(i, null);
        }

        Floor = PrototypeKeys.CurrentFloor;
        storedFloors.TryGetValue(Floor, out var currentSave);
        storedFloors.Remove(Floor);
        // The tally may have just gained keys from an old inventory; keep them over the floor's saved count.
        if (currentSave != null) currentSave.Keys = PrototypeKeys.Save(Floor);
        var current = BuildFloor(Floor, currentSave);
        MovePlayer(new Vector3(data.PlayerX, 1f, data.PlayerZ));
        current.Fog.RefreshNow();
        return true;
    }

    private void ApplyFloorSave(FloorState state, PrototypeFloorSave saved)
    {
        foreach (var index in saved.TakenGeneratedPickups)
        {
            if (index < 0 || index >= state.GeneratedPickups.Length) continue;
            // Deactivate first so later searches this frame skip it.
            state.GeneratedPickups[index].gameObject.SetActive(false);
            Destroy(state.GeneratedPickups[index].gameObject);
        }

        // Generated enemies match saved entries in order; summoned ones (with a Mob id) are recreated.
        var generatedCount = state.Enemies.Count;
        var generatedIndex = 0;
        var summonedEnemies = new List<PrototypeEnemy>();
        foreach (var enemySave in saved.Enemies)
        {
            if (!string.IsNullOrEmpty(enemySave.Mob))
            {
                if (!enemySave.Alive) continue;
                var summoned = CreateSummoned(state, new Vector3(enemySave.X, 0f, enemySave.Z), enemySave.Mob);
                summoned.RestoreState(enemySave.Health, new Vector3(enemySave.X, 0f, enemySave.Z), enemySave.Awake);
                summoned.RestoreStolenGold(enemySave.StolenGold);
                summoned.CarriedItem = enemySave.Carried?.ToItem();
                summonedEnemies.Add(summoned);
                continue;
            }
            if (generatedIndex >= generatedCount) continue;
            var enemy = state.Enemies[generatedIndex++];
            if (enemySave.Alive)
            {
                enemy.RestoreStolenGold(enemySave.StolenGold);
                enemy.CarriedItem = enemySave.Carried?.ToItem() ?? enemy.CarriedItem;
                enemy.RestoreState(enemySave.Health, new Vector3(enemySave.X, 0f, enemySave.Z), enemySave.Awake);
                continue;
            }
            // Leave a gap instead of removing it: the next save must list the enemies in the same order.
            state.Enemies[generatedIndex - 1] = null;
            if (state.Boss == enemy) state.Boss = null;
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
        state.Enemies.AddRange(summonedEnemies);

        for (var i = 0; i < state.Traps.Length; i++)
            state.Traps[i].RestoreState(saved.ActivatedTraps.Contains(i), saved.RevealedTraps.Contains(i));

        if (saved.BurntDoors != null && saved.BurntDoors.Count > 0 && state.Root != null)
        {
            var doors = state.Root.GetComponentsInChildren<PrototypeDoor>(true);
            foreach (var index in saved.BurntDoors)
                if (index >= 0 && index < doors.Length) doors[index].RestoreBurnt();
        }

        if (saved.FoundDoors != null && saved.FoundDoors.Count > 0 && state.Root != null)
        {
            var doors = state.Root.GetComponentsInChildren<PrototypeDoor>(true);
            foreach (var index in saved.FoundDoors)
                if (index >= 0 && index < doors.Length) doors[index].Reveal(false);
        }

        if (saved.UnlockedDoors != null && saved.UnlockedDoors.Count > 0 && state.Root != null)
        {
            var doors = state.Root.GetComponentsInChildren<PrototypeDoor>(true);
            foreach (var index in saved.UnlockedDoors)
                if (index >= 0 && index < doors.Length) doors[index].Unlock(false);
        }

        if (saved.ChestOpened && state.Chest != null) state.Chest.RestoreOpened();
        if (saved.GoldChestOpened && state.GoldChest != null) state.GoldChest.RestoreOpened();
        if (saved.TombOpened && state.Tomb != null) state.Tomb.RestoreOpened();
        if (saved.MimicSprung && state.MimicChest != null)
        {
            // The mimic itself (if alive) comes back with the summoned enemies; its loot drops from it.
            state.MimicSprung = true;
            state.MimicChest.gameObject.SetActive(false);
            Destroy(state.MimicChest.gameObject);
            state.MimicChest = null;
        }
        PrototypeKeys.Restore(saved.Floor, saved.Keys);

        foreach (var loose in saved.LooseItems)
        {
            var item = loose.Item?.ToItem();
            if (item == null) continue;
            var pickup = PrototypeItemPickup.CreateForItem(state.Root.transform, new Vector3(loose.X, 0f, loose.Z), item);
            HoldDoorOpenIfInDoorway(state.Root.transform, pickup);
        }

        foreach (var index in saved.TakenGold)
            if (index >= 0 && index < state.GeneratedGold.Length) state.GeneratedGold[index].Remove();
        foreach (var pile in saved.LooseGold) PrototypeGoldPile.Create(state.Root.transform, new Vector3(pile.X, 0f, pile.Z), pile.Amount);
        if (state.Shop != null) state.Shop.RestoreSold(saved.ShopSold);

        // (Older saves could hold an Amulet on floor 5, when the dungeon ended there.)
        if (saved.AmuletPresent && PrototypeRegions.IsFinalFloor(state.Number))
            PrototypeVictoryAmulet.Create(state.Root.transform, new Vector3(saved.AmuletX, 0f, saved.AmuletZ), this);
    }

    /// <summary>An item resting in a doorway keeps that door open.</summary>
    public static void HoldDoorOpenIfInDoorway(Transform floor, PrototypeItemPickup pickup)
    {
        foreach (var door in floor.GetComponentsInChildren<PrototypeDoor>(true))
        {
            var offset = door.transform.position - pickup.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < 0.25f) door.OpenAndHold(pickup.gameObject);
        }
    }

    private static List<int> EncodeCells(IReadOnlyCollection<Vector2Int> cells)
    {
        var encoded = new List<int>(cells.Count);
        foreach (var cell in cells) encoded.Add(cell.y * 1000 + cell.x);
        return encoded;
    }

    private static IEnumerable<Vector2Int> DecodeCells(List<int> encoded)
    {
        if (encoded == null) yield break;
        foreach (var value in encoded) yield return new Vector2Int(value % 1000, value / 1000);
    }

#if UNITY_EDITOR
    /// <summary>Editor testing only (DungeonRanger > Debug > Jump To ...): go straight to a floor's entrance.</summary>
    public void DebugJumpToFloor(int floor)
    {
        if (player.GetComponent<PrototypePlayerStats>().IsDead) return;
        Floor = Mathf.Clamp(floor, 1, PrototypeRegions.FinalFloor);
        EnterFloor(false);
    }

    /// <summary>Editor testing only: stand in the current floor's boss room, or beside its shop's merchant.</summary>
    public void DebugJumpToPointOfInterest()
    {
        var state = Current;
        if (state?.Layout == null) return;
        var target = state.Shop != null ? state.Shop.transform.position : state.Boss != null ? state.Boss.transform.position : state.DownPosition;
        var targetCell = PrototypeLevelGenerator.WorldToGrid(target);
        var room = RoomContaining(state.Layout, targetCell);
        var best = targetCell;
        var bestScore = float.MaxValue;
        foreach (var cell in state.Layout.WalkableCells)
        {
            if (!room.Contains(cell)) continue;
            var score = Mathf.Abs((cell - targetCell).magnitude - 2.5f);
            if (score < bestScore) { bestScore = score; best = cell; }
        }
        MovePlayer(PrototypeLevelGenerator.GridToWorld(best, 0f));
    }
#endif

    private void MovePlayer(Vector3 position)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = new Vector3(position.x, 1f, position.z);
        controller.enabled = true;
    }

    /// <summary>A summoning trap went off: calls up some of the floor's own creatures. Returns how many appeared.</summary>
    public int SummonAround(Vector3 center, int count) => SummonNear(null, center, count).Count;

    /// <summary>
    /// Up to `count` creatures (`mobId`, or the floor's own when null) appear, awake, on free cells
    /// around `center` that can be walked to without crossing a wall or closed door (nearest first,
    /// at most two steps away).
    /// </summary>
    public List<PrototypeEnemy> SummonNear(string mobId, Vector3 center, int count)
    {
        var summoned = new List<PrototypeEnemy>();
        if (!floors.TryGetValue(Floor, out var state) || state.Layout == null || floorRoot == null) return summoned;
        var walkable = new HashSet<Vector2Int>(state.Layout.WalkableCells);
        var start = PrototypeLevelGenerator.WorldToGrid(center);
        var taken = new HashSet<Vector2Int> { start };
        if (player != null) taken.Add(PrototypeLevelGenerator.WorldToGrid(player.transform.position));
        foreach (var enemy in state.Enemies)
            if (enemy != null && enemy.IsAlive) taken.Add(PrototypeLevelGenerator.WorldToGrid(enemy.transform.position));

        // Breadth-first from the trap, two steps out, through open edges only; shuffled per ring.
        var frontier = new List<Vector2Int> { start };
        var seen = new HashSet<Vector2Int> { start };
        var cells = new List<Vector2Int>();
        for (var depth = 0; depth < 2 && cells.Count < count; depth++)
        {
            var next = new List<Vector2Int>();
            foreach (var cell in frontier)
                foreach (var step in StairDirections)
                {
                    var to = cell + step;
                    if (!walkable.Contains(to) || !seen.Add(to)) continue;
                    if (state.Layout.BlockedEdges.Contains(PrototypeLevelGenerator.EdgeKey(cell, to)) || PrototypeDoor.IsClosedEdge(cell, to)) continue;
                    next.Add(to);
                }
            for (var i = next.Count - 1; i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (next[i], next[j]) = (next[j], next[i]);
            }
            foreach (var cell in next) if (!taken.Contains(cell) && cells.Count < count) cells.Add(cell);
            frontier = next;
        }

        var summonRandom = new System.Random(Random.Range(1, int.MaxValue));
        foreach (var cell in cells)
        {
            var id = mobId ?? PrototypeBestiary.ForFloor(state.Number, summonRandom, rareVariantChance).Id;
            var enemy = CreateSummoned(state, PrototypeLevelGenerator.GridToWorld(cell, 0f), id);
            enemy.WakeUp();
            PrototypeSummonAppear.Play(enemy.gameObject, center);
            state.Enemies.Add(enemy);
            summoned.Add(enemy);
        }
        return summoned;
    }

    /// <summary>A quest's creature appears somewhere out of the hero's way on the current floor.</summary>
    public void SummonFarAway(string mobId)
    {
        var cells = FarCells(1);
        if (cells.Count == 0) return;
        Current.Enemies.Add(CreateSummoned(Current, PrototypeLevelGenerator.GridToWorld(cells[0], 0f), mobId));
    }

    /// <summary>Lays quest items around the current floor, away from the hero.</summary>
    public void PlaceFarAway(string itemId, int count)
    {
        foreach (var cell in FarCells(count))
            PrototypeItemPickup.CreateForItem(CurrentFloorRoot, PrototypeLevelGenerator.GridToWorld(cell, 0f), new PrototypeInventoryItem(itemId));
    }

    /// <summary>Puts water creatures into the floor's biggest pool; false when no pool is big enough.</summary>
    public bool SummonInWater(string mobId, int count)
    {
        if (Current?.Layout == null) return false;
        var pools = PrototypeFloorCells.Pools(Current.Layout, piranhaPoolCells);
        if (pools.Count == 0) return false;
        pools.Sort((a, b) => b.Count.CompareTo(a.Count));
        for (var i = 0; i < count; i++)
        {
            var cell = pools[0][Random.Range(0, pools[0].Count)];
            Current.Enemies.Add(CreateSummoned(Current, PrototypeLevelGenerator.GridToWorld(cell, 0f), mobId));
        }
        return true;
    }

    /// <summary>Random free room cells: the farther half of them as seen from the hero.</summary>
    private List<Vector2Int> FarCells(int count)
    {
        var chosen = new List<Vector2Int>();
        if (Current?.Layout == null) return chosen;
        var cells = PrototypeFloorCells.Free(Current.Layout, CurrentFloorRoot);
        var hero = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
        cells.Sort((a, b) => (b - hero).sqrMagnitude.CompareTo((a - hero).sqrMagnitude));
        var far = Mathf.Max(count, cells.Count / 2);
        if (cells.Count > far) cells.RemoveRange(far, cells.Count - far);
        while (chosen.Count < count && cells.Count > 0)
        {
            var pick = Random.Range(0, cells.Count);
            chosen.Add(cells[pick]);
            cells.RemoveAt(pick);
        }
        return chosen;
    }

    // Statues, piranhas, tombs and quest givers each use their own seeded random and come after
    // everything else on the floor, so the rest stays as it was.

    /// <summary>An animated statue holding a real weapon, still as stone until someone strikes it.</summary>
    private void PlaceStatue(FloorState state, int seed)
    {
        var random = new System.Random(seed + 3131);
        if (random.NextDouble() >= statueChance || state.Number < statueFromFloor) return;
        if (!TryPickCell(state, random, out var cell)) return;
        var statue = CreateEnemy(PrototypeLevelGenerator.GridToWorld(cell, 0f), state.Layout, seed + 3132, PrototypeMobs.ById("statue", state.Number));
        statue.CarriedItem = PrototypeItemGenerator.RandomWeapon(random, state.Number);
        statue.CarriedItem.IsCursed = false;
        state.Enemies.Add(statue);
    }

    /// <summary>Piranhas in one of the bigger pools.</summary>
    private void PlacePiranhas(FloorState state, int seed)
    {
        var random = new System.Random(seed + 3232);
        if (random.NextDouble() >= piranhaChance || state.Number < 2) return;
        var pools = PrototypeFloorCells.Pools(state.Layout, piranhaPoolCells);
        if (pools.Count == 0) return;
        var pool = pools[random.Next(pools.Count)];
        var count = 1 + random.Next(2);
        for (var i = 0; i < count; i++)
            state.Enemies.Add(CreateEnemy(PrototypeLevelGenerator.GridToWorld(pool[random.Next(pool.Count)], 0f), state.Layout, seed + 3233 + i,
                PrototypeMobs.ById("piranha", state.Number)));
    }

    private void PlaceTomb(FloorState state, int seed)
    {
        var random = new System.Random(seed + 3333);
        if (random.NextDouble() >= tombChance || state.Number < tombFromFloor) return;
        if (!TryPickCell(state, random, out var cell)) return;
        state.Tomb = PrototypeTomb.Create(state.Root.transform, cell, PrototypeItemGenerator.RandomItem(random, state.Number), tomb =>
        {
            PrototypeItemPickup.CreateForItem(state.Root.transform, tomb.transform.position + Vector3.back * 1.7f, tomb.Loot);
            SummonNear("wraith", tomb.transform.position, Random.Range(1, 3));
            PrototypeGameUI.ShowNotice("The dead do not like to be disturbed!");
        });
    }

    private void PlaceQuestGiver(FloorState state, int seed)
    {
        var quest = quests.GiverOn(state.Number);
        if (quest != null && TryPickCell(state, new System.Random(seed + 3434), out var cell))
            PrototypeQuestGiver.Create(state.Root.transform, cell, quest);
    }

    private static bool TryPickCell(FloorState state, System.Random random, out Vector2Int cell)
    {
        var cells = PrototypeFloorCells.Free(state.Layout, state.Root.transform);
        cell = cells.Count > 0 ? cells[random.Next(cells.Count)] : default;
        return cells.Count > 0;
    }

    private PrototypeEnemy CreateSummoned(FloorState state, Vector3 position, string mobId)
    {
        var data = PrototypeMobs.ById(mobId, state.Number);
        var enemy = CreateEnemy(position, state.Layout, Random.Range(1, int.MaxValue), data);
        enemy.gameObject.AddComponent<PrototypeSummoned>().MobId = data.Id;
        if (data.Id == "mimic" && state.MimicLoot != null)
        {
            // Pixel Dungeon's mimic drops what it was holding.
            var loot = state.MimicLoot;
            var lootFloor = state.Root.transform;
            var body = enemy.transform;
            enemy.Defeated += () => PrototypeItemPickup.CreateForItem(lootFloor, body.position, loot);
        }
        // The floor's fog only knows the enemies it found when it was set up.
        enemy.gameObject.AddComponent<PrototypeFogVisibility>();
        return enemy;
    }

    /// <summary>
    /// Sometimes one room on a floor holds a chest that is really a mimic. It sits on a free room
    /// cell (not the entrance room or the locked treasure room) and holds a random item.
    /// </summary>
    private void PlaceMimic(FloorState state, int seed)
    {
        var random = new System.Random(seed + 8181);
        if (random.NextDouble() >= mimicChance) return;
        var layout = state.Layout;
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        var avoid = new HashSet<Vector2Int>
        {
            PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn),
            PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn)
        };
        foreach (var item in floorRoot.GetComponentsInChildren<PrototypeItemPickup>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(item.transform.position));
        foreach (var trap in floorRoot.GetComponentsInChildren<PrototypeTrap>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(trap.transform.position));
        foreach (var thing in floorRoot.GetComponentsInChildren<PrototypeInteractable>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(thing.transform.position));
        foreach (var door in floorRoot.GetComponentsInChildren<PrototypeDoor>(true)) avoid.Add(PrototypeLevelGenerator.WorldToGrid(door.transform.position));
        var entrance = RoomContaining(layout, PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn));
        // Never in the same room as a real chest.
        var chestRooms = new List<RectInt>();
        foreach (var chest in floorRoot.GetComponentsInChildren<PrototypeChest>(true))
        {
            var chestCell = PrototypeLevelGenerator.WorldToGrid(chest.transform.position);
            foreach (var room in layout.RoomBounds) if (room.Contains(chestCell)) chestRooms.Add(room);
        }
        var candidates = new List<Vector2Int>();
        foreach (var room in layout.RoomBounds)
        {
            if (room.Equals(entrance) || (layout.HasTreasureRoom && room.Equals(layout.TreasureRoom)) ||
                (layout.HasShop && room.Equals(layout.ShopRoom)) || chestRooms.Contains(room)) continue;
            for (var x = room.xMin + 1; x < room.xMax - 1; x++)
            for (var y = room.yMin + 1; y < room.yMax - 1; y++)
            {
                var cell = new Vector2Int(x, y);
                if (walkable.Contains(cell) && !avoid.Contains(cell)) candidates.Add(cell);
            }
        }
        if (candidates.Count == 0) return;
        var chosen = candidates[random.Next(candidates.Count)];

        var chestObject = new GameObject("Chest_Mimic");
        chestObject.transform.SetParent(floorRoot.transform, false);
        chestObject.transform.position = PrototypeLevelGenerator.GridToWorld(chosen, 0f);
        chestObject.transform.rotation = Quaternion.LookRotation(Vector3.back);
        var placeholder = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placeholder.name = "Chest_Visual";
        placeholder.transform.SetParent(chestObject.transform, false);
        placeholder.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        placeholder.transform.localScale = new Vector3(1.8f, 1.1f, 1.3f);
        Destroy(placeholder.GetComponent<Collider>());
        state.MimicLoot = PrototypeItemGenerator.RandomItem(random, state.Number);
        state.MimicChest = chestObject.AddComponent<PrototypeMimicChest>();
        state.MimicChest.Initialize(placeholder.GetComponent<Renderer>(), state.MimicLoot, SpringMimic);
    }

    /// <summary>The ranger tried to open a mimic: it springs out, awake and hunting.</summary>
    private void SpringMimic(PrototypeMimicChest chest)
    {
        if (!floors.TryGetValue(Floor, out var state) || chest == null) return;
        var position = chest.transform.position;
        state.MimicSprung = true;
        state.MimicChest = null;
        chest.gameObject.SetActive(false);
        Destroy(chest.gameObject);

        var mimic = CreateSummoned(state, position, "mimic");
        if (player != null)
        {
            var toPlayer = player.transform.position - position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) mimic.transform.rotation = Quaternion.LookRotation(toPlayer);
        }
        mimic.WakeUp();
        if (player != null) mimic.AlertTo(player);
        mimic.GetComponentInChildren<PrototypeMimicMotion>()?.Chomp();
        state.Enemies.Add(mimic);
        PrototypeMimicReveal.Play(floorRoot.transform, position);
        PrototypeGameLog.Add("The chest was a mimic!");
        PrototypeGameUI.ShowNotice("It's a mimic!");
    }

    private PrototypeEnemy CreateEnemy(Vector3 position, PrototypeLevelGenerator.Layout layout, int seed, PrototypeMobs.MobData data,
        IReadOnlyList<Vector2Int> walkableOverride = null)
    {
        var isSlime = data.Id == PrototypeMobs.Goo.Id;
        var useModel = !isSlime && !string.IsNullOrEmpty(data.ModelName);
        // Modeled mobs get an unscaled root with a box collider; others are a scaled primitive.
        var obj = useModel ? new GameObject() : GameObject.CreatePrimitive(isSlime ? PrimitiveType.Sphere : PrimitiveType.Cube);
        obj.name = isSlime ? "Goo_Boss" : $"Enemy_{data.Name.Replace(' ', '_')}";
        obj.transform.SetParent(floorRoot.transform, false);
        // Regular mobs stand on the floor; their hit box stays above the ranger's arrow height.
        obj.transform.position = new Vector3(position.x, data.Scale.y * 0.5f, position.z);
        if (useModel) obj.AddComponent<BoxCollider>().size = data.Scale;
        else obj.transform.localScale = data.Scale;
        var enemy = PrototypeEnemyFactory.AddTo(obj, data);
        if (useModel)
            enemy.UseModel(PrototypeMobModels.Create(data.ModelName, obj.transform, data.Scale.z * ModelLengthScale, -data.Scale.y * 0.5f));
        enemy.Initialize(player, walkableOverride ?? layout.WalkableCells, seed, layout.BlockedEdges);
        enemy.SetSummoner(SummonNear);
        var killFloor = floorRoot.transform;
        enemy.Defeated += () =>
        {
            Score += KillPoints(data);
            GrantKillExperience(data);
            DropGold(enemy, data, killFloor);
            DropLoot(enemy, data, killFloor);
            quests.OnKill(data.Id, enemy.transform.position, killFloor, Floor);
            if (player != null) player.GetComponent<PrototypeHero>()?.OnKill();
            if (player != null) player.GetComponent<PrototypeTalents>()?.OnEnemyKilled(obj.transform.position, killFloor, Floor);
        };
        obj.AddComponent<PrototypeHitFlash>();
        obj.AddComponent<PrototypeThreatGlow>();
        enemy.Attacked += () => PrototypeCombatSounds.EnemyAttack(enemy.MobId);
        if (enemy.LeavesCorpse) obj.AddComponent<PrototypeMobDeath>();
        enemy.Configure(data);
        return enemy;
    }

    /// <summary>What a thief took always comes back; other enemies sometimes carry a little gold.</summary>
    private void DropGold(PrototypeEnemy enemy, PrototypeMobs.MobData data, Transform floor)
    {
        var amount = enemy.StolenGold;
        if (!enemy.IsBoss && Random.value < goldDropChance) amount += PrototypeGold.DropAmount(Floor);
        if (amount > 0) PrototypeGoldPile.Create(floor, enemy.transform.position, amount);
    }

    /// <summary>What it carried always falls; its own kind of loot sometimes does.</summary>
    private void DropLoot(PrototypeEnemy enemy, PrototypeMobs.MobData data, Transform floor)
    {
        var at = enemy.transform.position;
        at.y = 0f;
        if (enemy.CarriedItem != null) PrototypeItemPickup.CreateForItem(floor, at, enemy.CarriedItem);
        if (data.Loot == PrototypeMobs.MobLoot.None || Random.value >= data.LootChance) return;
        var random = new System.Random(Random.Range(0, int.MaxValue));
        PrototypeItemPickup.CreateForItem(floor, at + Vector3.right * 0.9f, data.Loot switch
        {
            PrototypeMobs.MobLoot.HealingPotion => new PrototypeInventoryItem(PrototypePotions.Healing),
            PrototypeMobs.MobLoot.LiquidFlame => new PrototypeInventoryItem(PrototypePotions.LiquidFlame),
            PrototypeMobs.MobLoot.RandomPotion => PrototypeItemGenerator.RandomPotion(random),
            PrototypeMobs.MobLoot.RandomScroll => PrototypeItemGenerator.RandomScroll(random),
            PrototypeMobs.MobLoot.RandomWeapon => PrototypeItemGenerator.RandomWeapon(random, Floor),
            _ => new PrototypeInventoryItem(PrototypeItemGenerator.Food)
        });
    }

    private static readonly Vector2Int[] StairDirections = { new(0, -1), new(1, 0), new(-1, 0), new(0, 1) };

    /// <summary>Opens a cell's floor into a dark pit (four walls and a bottom) for descending stairs.</summary>
    private void BuildStairPit(Vector2Int cell, float depth)
    {
        PrototypeDungeonDressing.ClearFloorAt(floorRoot.transform, cell);
        var pit = new GameObject("Stair_Pit").transform;
        pit.SetParent(floorRoot.transform, false);
        var center = PrototypeLevelGenerator.GridToWorld(cell, 0f);
        var size = PrototypeLevelGenerator.TileSize;
        var material = PrototypeBootstrap.CreateMaterial("Stair Pit", new Color(0.05f, 0.06f, 0.07f));
        void Slab(string name, Vector3 offset, Vector3 scale)
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = name;
            slab.transform.SetParent(pit, false);
            slab.transform.position = center + offset;
            slab.transform.localScale = scale;
            slab.GetComponent<Renderer>().sharedMaterial = material;
            slab.GetComponent<Collider>().enabled = false;
        }
        Slab("Pit_Bottom", new Vector3(0f, -depth, 0f), new Vector3(size, 0.1f, size));
        Slab("Pit_North", new Vector3(0f, -depth * 0.5f, size * 0.5f), new Vector3(size, depth, 0.1f));
        Slab("Pit_South", new Vector3(0f, -depth * 0.5f, -size * 0.5f), new Vector3(size, depth, 0.1f));
        Slab("Pit_East", new Vector3(size * 0.5f, -depth * 0.5f, 0f), new Vector3(0.1f, depth, size));
        Slab("Pit_West", new Vector3(-size * 0.5f, -depth * 0.5f, 0f), new Vector3(0.1f, depth, size));
    }

    private void CreateStairs(Vector3 position, bool down, HashSet<Vector2Int> walkable)
    {
        // Stairs extend into a walkable neighboring cell; the stand point stays at the given position.
        var standCell = PrototypeLevelGenerator.WorldToGrid(position);
        // Prefer a neighbor backed by a wall, so the stairs run up into (or down beside) the wall.
        var direction = StairDirections[0];
        var found = false;
        for (var pass = 0; pass < 2 && !found; pass++)
        {
            foreach (var candidate in StairDirections)
            {
                if (!walkable.Contains(standCell + candidate)) continue;
                if (pass == 0 && walkable.Contains(standCell + candidate * 2)) continue;
                direction = candidate;
                found = true;
                break;
            }
        }
        var stairs = new GameObject(down ? "Stairs_Down" : "Stairs_Up");
        stairs.transform.SetParent(floorRoot.transform, false);
        stairs.transform.position = new Vector3(position.x, 0f, position.z);
        // Local -Z points from the stand point toward the stairs' cell.
        stairs.transform.rotation = Quaternion.LookRotation(new Vector3(-direction.x, 0f, -direction.y));
        var glowColor = down ? new Color(0.2f, 0.6f, 1f) : new Color(1f, 0.82f, 0.3f);
        var tile = PrototypeLevelGenerator.TileSize;
        var prefab = PrototypeKayKit.Prefab(StairsModelPath);
        if (prefab != null)
        {
            // KayKit stone stairs in the same damp sewer stone as the floor and walls, filling the
            // neighboring cell edge to edge. The model rises toward its local -Z (its low step is at +Z).
            var model = PrototypeKayKit.Spawn(prefab, stairs.transform, PrototypeDungeonDressing.StoneMaterial).transform;
            var bounds = PrototypeKayKit.LocalBounds(StairsModelPath, prefab);
            var scale = new Vector3(
                StairsWidth / Mathf.Max(0.001f, bounds.size.x),
                StairsHeight / Mathf.Max(0.001f, bounds.size.y),
                StairsDepth / Mathf.Max(0.001f, bounds.size.z));
            model.localScale = scale;
            if (down)
            {
                // Going down: the stairs sink into a pit in the neighboring cell, top step level
                // with the floor at the stand cell's edge, descending away from it.
                model.localRotation = Quaternion.Euler(0f, 180f, 0f);
                model.localPosition = new Vector3(bounds.center.x * scale.x, -bounds.max.y * scale.y, -tile * 0.5f + bounds.min.z * scale.z);
                BuildStairPit(standCell + direction, StairsHeight + 0.2f);
            }
            else
            {
                // Going up: the top step meets the far edge of the cell (the wall), the first step
                // starts at the near edge, on the floor.
                model.localPosition = new Vector3(-bounds.center.x * scale.x, -bounds.min.y * scale.y, -tile * 1.5f + 0.05f - bounds.min.z * scale.z);
            }
        }
        else
        {
            var material = PrototypeDungeonDressing.StoneMaterial;
            for (var i = 0; i < 4; i++)
            {
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = $"Step_{i + 1}";
                step.transform.SetParent(stairs.transform, false);
                step.transform.localPosition = new Vector3(0f, 0.04f + (down ? 3 - i : i) * 0.045f, -0.75f + i * 0.5f);
                step.transform.localScale = new Vector3(2f, 0.08f, 0.5f);
                step.GetComponent<Renderer>().sharedMaterial = material;
                step.GetComponent<Collider>().enabled = false;
            }
        }
        // The stone itself does not glow; a light and a beam of light rising above the walls mark
        // the stairs, so they can be seen from other rooms. The way down is the brighter beacon.
        var beaconCenter = new Vector3(0f, 0f, -tile);
        PrototypeGlowPulse.Add(stairs, null, glowColor, 0f, down ? 5f : 3.5f, down ? 10f : 8f, beaconCenter + Vector3.up * (down ? 0.8f : 2.2f));
        PrototypeStairsBeacon.Add(stairs.transform, beaconCenter, glowColor, down ? 1f : 0.7f);
        stairs.AddComponent<PrototypeStairs>().Initialize(this, down);
    }
}
