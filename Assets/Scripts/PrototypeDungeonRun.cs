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
    }

    // Rat models are drawn well beyond their hit box (2x the earlier 1.4x) so they read clearly from the camera.
    internal const float ModelLengthScale = 3.5f; // 1.25x the earlier 2.8
    private const string StairsModelPath = "KayKit/Dungeon/stairs";
    // Stairs fill their cell: nearly a tile wide and deep, rising to the top of the walls.
    private const float StairsWidth = PrototypeLevelGenerator.TileSize - 0.1f;
    private const float StairsDepth = PrototypeLevelGenerator.TileSize - 0.4f;
    private const float StairsHeight = 2.5f;
    // Share of floor 5 cells seeded with water before smoothing (lower = less water).
    private const float BossWaterFill = 0.42f;
    // Goo's body radius in world units (its model is much bigger).
    private const float GooBodyRadius = 1.6f;

    [Tooltip("Chance that a generated rat is an albino rat (Pixel Dungeon uses 1 in 30).")]
    [SerializeField, Range(0f, 1f)] private float albinoRatChance = 1f / 30f;
    [SerializeField, Range(0f, 1f)] private float mimicChance = 0.35f;
    [SerializeField] private string bossIntroSubtitle = "Adorable. Unstoppable. Mostly slime.";
    // Share of regular enemies that start awake and wandering (the rest sleep).
    [SerializeField, Range(0f, 1f)] private float wanderingChance = 0.2f;
    // Share of doors (outside the starting room, floors 1-4) generated hidden.
    [SerializeField, Range(0f, 1f)] private float hiddenDoorChance = 0.15f;

    private PrototypePlayerMovement player;
    private GameObject floorRoot;
    private readonly Dictionary<int, FloorState> floors = new();
    private int runSeed;
    private PrototypeEnemy bossGoo;
    private RectInt bossRoomBounds;
    private bool bossSealed;

    /// <summary>Like Pixel Dungeon, the way back up is sealed once the ranger enters Goo's room, until Goo dies.</summary>
    public bool IsBossSealed => bossSealed && bossGoo != null && bossGoo.IsAlive;

    /// <summary>Goo while the sealed boss fight is on (drives the boss health bar), otherwise null.</summary>
    public PrototypeEnemy ActiveBoss => IsBossSealed ? bossGoo : null;

    private void Update()
    {
        if (bossSealed || Floor != 5 || bossGoo == null || !bossGoo.IsAlive || player == null) return;
        // The fight (intro, seal, boss bar, boss music) starts the moment the ranger and Goo meet:
        // in the same room (any room; Goo hunts the ranger across the floor) or close by in a corridor.
        if (!RangerMeetsGoo()) return;
        bossSealed = true;
        bossGoo.AlertTo(player);
        // Comic-book intro first (cute, then scary); the seal notice shows when play resumes.
        PrototypeBossIntro.Play(bossGoo.transform, bossGoo.DisplayName, bossIntroSubtitle,
            () => PrototypeGameUI.ShowNotice("The way back is sealed!"));
    }

    [SerializeField] private float bossMeetDistanceCells = 3f;

    private bool RangerMeetsGoo()
    {
        // Only once Goo is actually on screen: lit by the fog of war (read only) and not behind a
        // wall or closed door, so the intro's camera always has Goo to show.
        if (!bossGoo.IsVisible || !ClearSightToGoo()) return false;
        var playerCell = PrototypeLevelGenerator.WorldToGrid(player.transform.position);
        var gooCell = PrototypeLevelGenerator.WorldToGrid(bossGoo.transform.position);
        if ((playerCell - gooCell).sqrMagnitude <= bossMeetDistanceCells * bossMeetDistanceCells) return true;
        if (!floors.TryGetValue(Floor, out var state) || state.Layout == null) return false;
        foreach (var room in state.Layout.RoomBounds)
        {
            // The doorway counts as part of the room.
            var grown = new RectInt(room.xMin - 1, room.yMin - 1, room.width + 2, room.height + 2);
            if (grown.Contains(playerCell) && grown.Contains(gooCell)) return true;
        }
        return false;
    }

    private bool ClearSightToGoo()
    {
        var from = player.transform.position + Vector3.up;
        var offset = bossGoo.transform.position + Vector3.up - from;
        var distance = offset.magnitude;
        if (distance < 0.01f) return true;
        foreach (var hit in Physics.RaycastAll(from, offset / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (hit.collider.name.StartsWith("Wall_") || hit.collider.name == "Door_Panel") return false;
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

    /// <summary>The current floor's up and down stairs positions (floor 5 has no down stairs).</summary>
    public bool TryGetStairs(out Vector3 up, out Vector3 down, out bool hasDown)
    {
        up = down = Vector3.zero;
        hasDown = Floor < 5;
        if (!floors.TryGetValue(Floor, out var state)) return false;
        up = state.UpPosition;
        down = state.DownPosition;
        return true;
    }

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
        PrototypeKeys.Clear();
        Floor = 1;
        EnterFloor(false);
    }

    public void Descend()
    {
        if (Floor >= 5 || player.GetComponent<PrototypePlayerStats>().IsDead) return;
        Floor++;
        PrototypeGameLog.Add($"You descend to floor {Floor}.");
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
        bossGoo = null;
        bossSealed = false;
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
    private const int MaxTimeBonus = 900;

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
        // Pixel Dungeon EXP and max level: rat 1 (to level 5), gnoll 2 (to 8), crab 3 (to 9), mimic 2 + 2 * (depth - 1) / 5.
        var experience = data.Id switch
        {
            "goo" => 10,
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

    private static int KillPoints(PrototypeMobs.MobData data) => data.Id switch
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

        if (floors.TryGetValue(Floor, out var existing))
        {
            floorRoot = existing.Root;
            MovePlayer(arrivingFromBelow ? existing.DownPosition : existing.UpPosition);
            floorRoot.SetActive(true);
            existing.Fog.RefreshNow();
            return;
        }

        var state = BuildFloor(Floor, null);
        if (Floor > DeepestFloor)
        {
            DeepestFloor = Floor;
            Score += PointsPerNewFloor;
        }
        MovePlayer(state.UpPosition);
    }

    /// <summary>
    /// Pixel Dungeon sewer water on floors 1-4: Patch.generate(0.45, 5), or 0.60 on a "water
    /// feeling" floor (1 in 10 below floor 1), painted only on plain floor: stairs, doorways,
    /// traps and the chest stay dry. Its own seeded random, so the rest of the floor is unchanged.
    /// </summary>
    /// <summary>
    /// Turns some doors into hidden doors (seeded, so a reload hides the same ones). Doors of the
    /// starting room always stay visible, so the ranger is never walled in at the start.
    /// </summary>
    /// <summary>
    /// Two of floors 1-4 (picked from the run seed, never the same floor) get a locked treasure
    /// room. One of their gold chests holds a wand and the other a ring (`ring` says which).
    /// </summary>
    private bool IsTreasureFloor(int floorNumber, out bool ring)
    {
        ring = false;
        if (floorNumber < 1 || floorNumber > 4) return false;
        var random = new System.Random(runSeed + 4040);
        var first = 1 + random.Next(4);
        var second = 1 + random.Next(3);
        if (second >= first) second++;
        var ringOnFirst = random.Next(2) == 0;
        ring = floorNumber == first ? ringOnFirst : !ringOnFirst;
        return floorNumber == first || floorNumber == second;
    }

    private void HideDoors(PrototypeLevelGenerator.Layout layout, int seed)
    {
        var random = new System.Random(seed + 6161);
        var spawnRoom = RoomContaining(layout, PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn));
        foreach (var door in floorRoot.GetComponentsInChildren<PrototypeDoor>(true))
        {
            var roll = random.NextDouble();
            // Locked treasure-room doors are never hidden.
            if (door.IsLocked || spawnRoom.Contains(door.Cell) || spawnRoom.Contains(door.Cell + door.Direction)) continue;
            if (roll < hiddenDoorChance) door.Hide();
        }
    }

    private static void CreateSewerWater(int floorNumber, int seed, PrototypeLevelGenerator.Layout layout, FloorState state)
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
        var generator = new PrototypeLevelGenerator();
        // Floor 5 follows Pixel Dungeon's SewerBossLevel: a normal sewer layout (entrance room,
        // tunnels, boss room at the far end) rather than a bare arena.
        var layout = generator.Build(floorRoot.transform, seed, false, floorNumber, runSeed, IsTreasureFloor(floorNumber, out var treasureRing),
            treasureRing);

        PrototypeDungeonDressing.Apply(floorRoot.transform, seed);
        var state = new FloorState { Root = floorRoot, UpPosition = layout.PlayerSpawn, DownPosition = layout.ExitSpawn, Layout = layout,
            Number = floorNumber };
        floors.Add(floorNumber, state);
        var walkable = new HashSet<Vector2Int>(layout.WalkableCells);
        CreateStairs(layout.PlayerSpawn, false, walkable);
        if (floorNumber < 5) CreateStairs(layout.ExitSpawn, true, walkable);

        // Generation is deterministic, so creation order identifies objects across save/load.
        state.GeneratedPickups = floorRoot.GetComponentsInChildren<PrototypeItemPickup>(true);
        for (var i = 0; i < state.GeneratedPickups.Length; i++) state.GeneratedPickups[i].GeneratedIndex = i;
        state.Traps = floorRoot.GetComponentsInChildren<PrototypeTrap>(true);
        foreach (var chest in floorRoot.GetComponentsInChildren<PrototypeChest>(true))
            if (chest.IsGold) state.GoldChest = chest;
            else state.Chest = chest;
        if (floorNumber < 5) HideDoors(layout, seed);

        if (floorNumber < 5) CreateSewerWater(floorNumber, seed, layout, state);
        if (floorNumber < 5) PlaceMimic(state, seed);

        if (floorNumber < 5)
        {
            var mobRandom = new System.Random(seed + 77);
            // Most enemies start asleep; a few are already wandering.
            var wanderRandom = new System.Random(seed + 78);
            foreach (var position in layout.EnemySpawns)
            {
                // Pixel Dungeon's bestiary: rats, and gnolls from floor 2.
                var data = PrototypeMobs.ForFloor(floorNumber, mobRandom, albinoRatChance);
                var enemy = CreateEnemy(position, layout, seed + state.Enemies.Count, false, data);
                if (wanderRandom.NextDouble() < wanderingChance) enemy.WakeUp();
                state.Enemies.Add(enemy);
            }
        }
        else
        {
            // Goo lives in the boss room (the room farthest along the generated path) and stays there.
            var bossRoom = RoomContaining(layout, PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn));
            // Goo starts in its room but can squeeze through corridors to chase the ranger.
            var goo = CreateEnemy(layout.ExitSpawn, layout, seed + 500, true, PrototypeMobs.Goo);
            var bossFloor = floorRoot.transform;
            goo.Defeated += () =>
            {
                bossSealed = false;
                PrototypeGameUI.ShowNotice("Goo is defeated. The way back opens.");
                PrototypeVictoryAmulet.Create(bossFloor, goo.transform.position, this);
            };
            state.Enemies.Add(goo);
            bossGoo = goo;
            bossRoomBounds = bossRoom;
            // Sewer water patches (Goo heals in them); stairs and spawns stay dry. A 40% starting
            // fill smoothed by majority vote leaves scattered pools instead of PD's half-flooded floor.
            PrototypeSewerWater.Create(floorRoot.transform, layout.WalkableCells, seed, BossWaterFill, 5,
                new[] { PrototypeLevelGenerator.WorldToGrid(layout.PlayerSpawn), PrototypeLevelGenerator.WorldToGrid(layout.ExitSpawn) });
        }

        // Sewer life (presentation only): moss and algae, fireflies and beetles.
        PrototypeSewerMoss.Create(floorRoot.transform, layout.WalkableCells, seed);
        PrototypeSewerCritters.Create(floorRoot.transform, layout.RoomBounds, seed);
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
            DeepestFloor = DeepestFloor
        };
        var inventory = player.GetComponent<PrototypeInventory>();
        for (var i = 0; i < inventory.Capacity; i++) data.Inventory.Add(PrototypeItemSave.From(inventory.GetSlot(i)));
        data.KnownScrolls.AddRange(player.GetComponent<PrototypeScrolls>().KnownScrolls);
        var talentRanks = player.GetComponent<PrototypeTalents>();
        if (talentRanks != null) data.TalentRanks.AddRange(talentRanks.Ranks);
        var knownPotions = player.GetComponent<PrototypePotions>();
        if (knownPotions != null) data.KnownPotions.AddRange(knownPotions.KnownPotions);
        data.KnownRings.AddRange(PrototypeRings.KnownIds());
        foreach (var pair in floors) data.Floors.Add(CaptureFloor(pair.Key, pair.Value));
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
        Score = data.Score;
        ElapsedSeconds = data.ElapsedSeconds;
        DeepestFloor = Mathf.Max(1, data.DeepestFloor, data.Floor);

        foreach (var floorSave in data.Floors)
        {
            if (floors.ContainsKey(floorSave.Floor)) continue;
            BuildFloor(floorSave.Floor, floorSave);
            floorRoot.SetActive(false);
        }

        // Older saves kept keys in the inventory: they move to the key tally of the current floor.
        PrototypeKeys.CurrentFloor = Mathf.Clamp(data.Floor, 1, 5);
        for (var i = 0; i < inventory.Capacity; i++)
        {
            var slotItem = inventory.GetSlot(i);
            if (slotItem == null || !PrototypeKeys.IsKey(slotItem.ItemId)) continue;
            for (var k = 0; k < Mathf.Max(1, slotItem.Quantity); k++) PrototypeKeys.Add(PrototypeKeys.TypeOf(slotItem.ItemId));
            inventory.SetSlot(i, null);
        }

        Floor = Mathf.Clamp(data.Floor, 1, 5);
        if (!floors.TryGetValue(Floor, out var current))
        {
            current = BuildFloor(Floor, null);
            floorRoot.SetActive(false);
        }
        floorRoot = current.Root;
        floorRoot.SetActive(true);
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
                summonedEnemies.Add(summoned);
                continue;
            }
            if (generatedIndex >= generatedCount) continue;
            var enemy = state.Enemies[generatedIndex++];
            if (enemySave.Alive)
            {
                enemy.RestoreState(enemySave.Health, new Vector3(enemySave.X, 0f, enemySave.Z), enemySave.Awake);
                continue;
            }
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
        state.Enemies.RemoveAll(enemy => enemy == null || !enemy.gameObject.activeSelf);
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

        if (saved.AmuletPresent)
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
    /// <summary>Editor testing only (DungeonRanger > Debug > Jump To Floor 5): descend to floor 5's entrance and save.</summary>
    public void DebugJumpToFloor5()
    {
        while (Floor < 5 && !player.GetComponent<PrototypePlayerStats>().IsDead) Descend();
        SaveRun();
    }

    /// <summary>Editor testing only (DungeonRanger > Debug > Jump To Goo): descend to floor 5 and stand just outside Goo's reach in its room.</summary>
    public void DebugJumpToGoo()
    {
        while (Floor < 5 && !player.GetComponent<PrototypePlayerStats>().IsDead) Descend();
        if (bossGoo == null || !floors.TryGetValue(Floor, out var state) || state.Layout == null) return;
        var gooCell = PrototypeLevelGenerator.WorldToGrid(bossGoo.transform.position);
        var best = gooCell;
        var bestScore = float.MaxValue;
        foreach (var cell in state.Layout.WalkableCells)
        {
            if (!bossRoomBounds.Contains(cell)) continue;
            var score = Mathf.Abs((cell - gooCell).magnitude - 2.5f);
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

    /// <summary>
    /// A summoning trap went off at `center`: up to `count` creatures (rats, now and then an albino
    /// rat) appear, awake, on free cells around it that can be walked to without crossing a wall
    /// or closed door (nearest first, at most two steps away). Returns how many appeared.
    /// </summary>
    public int SummonAround(Vector3 center, int count)
    {
        if (!floors.TryGetValue(Floor, out var state) || state.Layout == null || floorRoot == null) return 0;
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
            // Pixel Dungeon's summoning trap calls up the floor's own creatures.
            var data = PrototypeMobs.ForFloor(state.Number, summonRandom, albinoRatChance);
            var enemy = CreateSummoned(state, PrototypeLevelGenerator.GridToWorld(cell, 0f), data.Id);
            enemy.WakeUp();
            PrototypeSummonAppear.Play(enemy.gameObject, center);
            state.Enemies.Add(enemy);
        }
        return cells.Count;
    }

    private PrototypeEnemy CreateSummoned(FloorState state, Vector3 position, string mobId)
    {
        var data = PrototypeMobs.ById(mobId, state.Number);
        var enemy = CreateEnemy(position, state.Layout, Random.Range(1, int.MaxValue), false, data);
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
            if (room.Equals(entrance) || (layout.HasTreasureRoom && room.Equals(layout.TreasureRoom)) || chestRooms.Contains(room)) continue;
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
        state.MimicLoot = PrototypeItemGenerator.RandomItem(random);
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

    private PrototypeEnemy CreateEnemy(Vector3 position, PrototypeLevelGenerator.Layout layout, int seed, bool boss, PrototypeMobs.MobData data,
        IReadOnlyList<Vector2Int> walkableOverride = null)
    {
        var useModel = !boss && !string.IsNullOrEmpty(data.ModelName);
        // Modeled mobs get an unscaled root with a box collider; others are a scaled primitive.
        var obj = useModel ? new GameObject() : GameObject.CreatePrimitive(boss ? PrimitiveType.Sphere : PrimitiveType.Cube);
        obj.name = boss ? "Goo_Boss" : $"Enemy_{data.Name.Replace(' ', '_')}";
        obj.transform.SetParent(floorRoot.transform, false);
        // Regular mobs stand on the floor; their hit box stays above the ranger's arrow height.
        obj.transform.position = new Vector3(position.x, data.Scale.y * 0.5f, position.z);
        if (useModel) obj.AddComponent<BoxCollider>().size = data.Scale;
        else obj.transform.localScale = data.Scale;
        var enemy = obj.AddComponent<PrototypeEnemy>();
        if (useModel)
            enemy.UseModel(PrototypeMobModels.Create(data.ModelName, obj.transform, data.Scale.z * ModelLengthScale, -data.Scale.y * 0.5f));
        enemy.Initialize(player, walkableOverride ?? layout.WalkableCells, seed, layout.BlockedEdges);
        var killFloor = floorRoot.transform;
        enemy.Defeated += () =>
        {
            Score += KillPoints(data);
            GrantKillExperience(data);
            if (player != null) player.GetComponent<PrototypeTalents>()?.OnEnemyKilled(obj.transform.position, killFloor, Floor);
        };
        obj.AddComponent<PrototypeHitFlash>();
        obj.AddComponent<PrototypeThreatGlow>();
        enemy.Attacked += () => PrototypeCombatSounds.EnemyAttack(enemy.MobId);
        if (!boss) obj.AddComponent<PrototypeMobDeath>();
        if (boss)
        {
            obj.AddComponent<PrototypeGooFx>(); // before ConfigureBoss: the charge looks it up
            enemy.ConfigureBoss(data.Health);
            obj.AddComponent<PrototypeGooFace>();
            obj.AddComponent<PrototypeSlimeTrail>();
            obj.AddComponent<PrototypeGooWaterHeal>();
            obj.AddComponent<PrototypeGooGlob>();
            // The big slime model stays; its body for hits and movement is about one tile wide,
            // low enough for arrows, so it fits corridors.
            if (obj.GetComponent<Collider>() is SphereCollider body)
            {
                body.radius = GooBodyRadius / Mathf.Max(data.Scale.x, data.Scale.z);
                body.center = new Vector3(0f, (GooBodyRadius - data.Scale.y * 0.5f) / data.Scale.y, 0f);
            }
            // Never let Goo and the ranger push each other's bodies (that could squeeze the
            // ranger through the floor).
            var playerBody = player != null ? player.GetComponent<CharacterController>() : null;
            if (playerBody != null && obj.TryGetComponent<Collider>(out var gooBody)) Physics.IgnoreCollision(playerBody, gooBody);
        }
        else enemy.Configure(data);
        return enemy;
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
