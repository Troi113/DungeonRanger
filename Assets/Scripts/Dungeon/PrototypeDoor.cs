using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A generated door that opens when the ranger or an enemy enters its doorway, and closes
/// when the last of them leaves.
/// Hidden doors look like a sewer wall until found: searching (or noticing while walking past)
/// reveals them with the dust-and-sparkle reveal effect. Until then they never open, enemies do
/// not path through them, and thrown items and arrows treat them as wall.
/// Locked doors (treasure rooms) show a silver padlock and stay shut until the ranger unlocks
/// them with a silver key (Space, PrototypeDoorLock); enemies cannot pass them either.
/// Each door has a deterministic alert roll and only alerts enemies in the
/// room that owns that doorway.
/// Doors are wooden (PrototypeDoorModel) and burn: fire on either side of the doorway, or a
/// burning ranger touching it, sets it alight; after `burnSeconds` it burns through and the
/// doorway stays open for good. A ranger in the doorway of a burning door keeps burning at the
/// full Burning count until they step out of it.
/// </summary>
public sealed class PrototypeDoor : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float alertChance = 0.5f;
    [SerializeField] private float openingDuration = 0.25f;
    [SerializeField] private float openHeight = 2.6f;
    [SerializeField] private float doorSoundRange = 14f;
    [SerializeField] private float burnSeconds = 6f;

    private Transform doorPanel;
    private Collider doorPanelCollider;
    private Rect ownerRoomBounds;
    private System.Random alertRandom;
    private bool initialized;
    private Vector3 closedPanelPosition;
    private Vector3 openPanelPosition;
    private Coroutine panelAnimation;
    private GameObject heldOpenBy;
    // The ranger and enemies standing in the doorway.
    private readonly System.Collections.Generic.HashSet<Component> occupants = new();
    private Transform model;
    private Vector3 modelClosedPosition;
    private PrototypeDoorFire fire;
    // Hidden doors on the active floor (floors that are switched off unregister theirs).
    private static readonly List<PrototypeDoor> ActiveHidden = new();
    // Edges enemies cannot pass: hidden doors not yet found and locked doors.
    private static readonly HashSet<long> ClosedEdges = new();
    private GameObject padlocks;
    private Transform secretWall;
    private float burnStart;

    public bool IsBurning { get; private set; }
    public bool IsHidden { get; private set; }
    public bool IsLocked { get; private set; }
    /// <summary>True for a door that was generated locked (unlocked or not).</summary>
    public bool WasLocked { get; private set; }
    /// <summary>True for a door that was generated hidden (found or not).</summary>
    public bool WasHidden { get; private set; }
    public bool IsBurnt { get; private set; }

    public bool IsOpen { get; private set; }
    public Vector2Int Cell { get; private set; }
    public Vector2Int Direction { get; private set; }

    public void Initialize(
        Transform panel,
        Collider panelCollider,
        Rect roomBounds,
        int alertSeed,
        Vector2Int cell,
        Vector2Int direction)
    {
        doorPanel = panel;
        doorPanelCollider = panelCollider;
        ownerRoomBounds = roomBounds;
        Cell = cell;
        Direction = direction;
        closedPanelPosition = panel != null ? panel.localPosition : Vector3.zero;
        openPanelPosition = closedPanelPosition + Vector3.up * openHeight;
        alertRandom = new System.Random(alertSeed);
        initialized = true;

        // The wooden door model replaces the look of the panel cube (its collider stays).
        if (panel != null)
        {
            model = PrototypeDoorModel.Build(transform, panel, direction.x != 0, alertSeed);
            modelClosedPosition = model.localPosition;
            var panelRenderer = panel.GetComponent<Renderer>();
            if (panelRenderer != null) panelRenderer.enabled = false;
        }
    }

    /// <summary>True when the edge between two neighbouring cells is a hidden door not yet found or a locked door (enemies cannot pass).</summary>
    public static bool IsClosedEdge(Vector2Int a, Vector2Int b) => ClosedEdges.Count > 0 && ClosedEdges.Contains(PrototypeLevelGenerator.EdgeKey(a, b));

    /// <summary>Locks the door (treasure rooms): a silver padlock on each side, and only a silver key opens it.</summary>
    public void Lock()
    {
        if (!initialized || IsLocked || IsBurnt) return;
        IsLocked = WasLocked = true;
        padlocks = new GameObject("Padlocks");
        padlocks.transform.SetParent(transform, false);
        var silver = PrototypeBootstrap.CreateMaterial("Padlock Silver", PrototypeItemCatalog.KeyColor(PrototypeKeyType.Silver));
        silver.SetFloat("_Metallic", 0.8f);
        silver.SetFloat("_Smoothness", 0.7f);
        var dark = PrototypeBootstrap.CreateMaterial("Padlock Keyhole", new Color(0.08f, 0.08f, 0.1f));
        var normal = Direction.x != 0 ? Vector3.right : Vector3.forward;
        foreach (var side in new[] { 1f, -1f })
        {
            var face = normal * side * 0.32f;
            var body = Part(PrimitiveType.Cube, face + Vector3.up * 1.15f, new Vector3(0.5f, 0.45f, 0.5f), silver);
            var shackle = Part(PrimitiveType.Cylinder, face + Vector3.up * 1.48f, new Vector3(0.36f, 0.05f, 0.36f), silver);
            shackle.localRotation = Quaternion.LookRotation(normal) * Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cube, face * 1.45f + Vector3.up * 1.12f, new Vector3(0.1f, 0.18f, 0.1f), dark);
            body.localRotation = Quaternion.LookRotation(normal);
        }
        gameObject.AddComponent<PrototypeDoorLock>().Initialize(this);
        if (isActiveAndEnabled) Register();
    }

    /// <summary>Unlocked with a silver key (or restored from a save): the padlocks drop away and the door works normally.</summary>
    public void Unlock(bool announce)
    {
        if (!IsLocked) return;
        IsLocked = false;
        Unregister();
        if (padlocks != null) Destroy(padlocks);
        padlocks = null;
        if (TryGetComponent<PrototypeDoorLock>(out var doorLock)) Destroy(doorLock);
        AdmitThoseInDoorway();
        if (!announce) return;
        PrototypeGameLog.Add("You unlock the door with a silver key.");
        PrototypeGameFeel.Sparks(transform.position + Vector3.up * 1.2f, PrototypeItemCatalog.KeyColor(PrototypeKeyType.Silver), 14);
    }

    private Transform Part(PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(padlocks.transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    /// <summary>
    /// Like PrototypeTrap.SearchAround: each hidden door with a side within `distance` cells
    /// (Chebyshev) of `center`, and a side on a visible cell, is found with probability `chance`.
    /// </summary>
    public static int SearchAround(Vector2Int center, int distance, float chance, System.Func<Vector2Int, bool> isVisible)
    {
        var found = 0;
        for (var i = ActiveHidden.Count - 1; i >= 0; i--)
        {
            var door = ActiveHidden[i];
            var a = door.Cell;
            var b = door.Cell + door.Direction;
            var near = Chebyshev(a, center) <= distance || Chebyshev(b, center) <= distance;
            if (!near || !(isVisible(a) || isVisible(b)) || Random.value >= chance) continue;
            door.Reveal(true);
            found++;
        }
        return found;
    }

    private static int Chebyshev(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

    /// <summary>Turns this door into a secret door: a dressed wall piece stands in the doorway and the door itself is not drawn.</summary>
    public void Hide()
    {
        if (!initialized || IsHidden || IsBurnt) return;
        IsHidden = WasHidden = true;
        SetDoorDrawn(false);
        secretWall = new GameObject("Secret_Wall").transform;
        secretWall.SetParent(transform, false);
        var tile = PrototypeLevelGenerator.TileSize;
        var height = PrototypeLevelGenerator.WallHeight;
        var thickness = PrototypeLevelGenerator.WallThickness;
        // Named like the level's walls, so moss, thrown items and arrows treat it as one.
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Wall_Secret";
        cube.transform.SetParent(secretWall, false);
        cube.transform.position = new Vector3(transform.position.x, height * 0.5f, transform.position.z);
        cube.transform.localScale = Direction.x != 0 ? new Vector3(thickness, height, tile) : new Vector3(tile, height, thickness);
        cube.GetComponent<Renderer>().sharedMaterial = PrototypeDungeonDressing.StoneMaterial;
        PrototypeDungeonDressing.DressSecretWall(cube.transform, secretWall);
        if (isActiveAndEnabled) Register();
    }

    /// <summary>Found: the wall piece goes and the door appears (with the reveal effect unless restoring a save).</summary>
    public void Reveal(bool announce)
    {
        if (!IsHidden) return;
        IsHidden = false;
        Unregister();
        if (secretWall != null) Destroy(secretWall.gameObject);
        secretWall = null;
        SetDoorDrawn(true);
        if (!announce) return;
        PrototypeGameLog.Add("You discover a hidden door.");
        PrototypeTrapRevealEffect.Play(new Vector3(transform.position.x, 0f, transform.position.z), PrototypeLevelGenerator.TileSize * 0.45f);
    }

    private void SetDoorDrawn(bool drawn)
    {
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.transform == doorPanel) continue; // the panel cube stays invisible (the model draws the door)
            if (secretWall != null && renderer.transform.IsChildOf(secretWall)) continue;
            renderer.enabled = drawn;
        }
    }

    private void Register()
    {
        if (IsHidden && !ActiveHidden.Contains(this)) ActiveHidden.Add(this);
        ClosedEdges.Add(PrototypeLevelGenerator.EdgeKey(Cell, Cell + Direction));
    }

    private void Unregister()
    {
        ActiveHidden.Remove(this);
        // A door that is both hidden and locked stays closed until both are cleared.
        if (!IsHidden && !IsLocked) ClosedEdges.Remove(PrototypeLevelGenerator.EdgeKey(Cell, Cell + Direction));
    }

    private void OnEnable()
    {
        if (IsHidden || IsLocked) Register();
    }

    private void OnDisable()
    {
        // Leaving the floor: drop this door from the active floor's sets entirely.
        ActiveHidden.Remove(this);
        ClosedEdges.Remove(PrototypeLevelGenerator.EdgeKey(Cell, Cell + Direction));
    }

    /// <summary>Sets the door on fire (fire blobs, a burning ranger). Nothing happens if it is already burning or gone.</summary>
    public void Ignite()
    {
        if (!initialized || IsBurning || IsBurnt || IsHidden || IsLocked) return;
        IsBurning = true;
        burnStart = Time.time;
        PrototypeGameLog.Add("A door catches fire!");
        if (model != null && doorPanel != null)
        {
            var size = doorPanel.localScale;
            fire = PrototypeDoorFire.Start(model, Direction.x != 0 ? new Vector3(size.z, size.y, size.x) : size);
        }
    }

    /// <summary>A door that burned down earlier in the run (from a save): the doorway is open and empty.</summary>
    public void RestoreBurnt()
    {
        IsBurning = false;
        IsBurnt = true;
        IsOpen = true;
        if (doorPanelCollider != null) doorPanelCollider.enabled = false;
        if (model != null) Destroy(model.gameObject);
    }

    private void Update()
    {
        if (!IsBurning) return;
        var progress = (Time.time - burnStart) / burnSeconds;
        if (fire != null) fire.SetProgress(Mathf.Clamp01(progress));
        if (progress < 1f) return;
        // Burnt through: the doorway is open for good.
        IsBurning = false;
        IsBurnt = true;
        IsOpen = true;
        if (panelAnimation != null) StopCoroutine(panelAnimation);
        if (doorPanelCollider != null) doorPanelCollider.enabled = false;
        if (fire != null) fire.Collapse();
        PrototypeGameLog.Add("The door burns down.");
    }

    private void OnTriggerStay(Collider other)
    {
        if (!initialized || IsBurnt || IsHidden) return;
        var statuses = other.GetComponentInParent<PrototypeStatusEffects>();
        if (statuses == null || other.GetComponentInParent<PrototypePlayerMovement>() == null) return;
        // Standing in a burning doorway holds Burning at its full count; a burning ranger lights the door.
        if (IsBurning) statuses.Ignite();
        else if (statuses.Has(PrototypeStatusEffectType.Burning)) Ignite();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!initialized || IsBurnt || IsHidden || IsLocked) return;
        var occupant = Occupant(other, out var isPlayer);
        if (occupant == null) return;
        occupants.Add(occupant);
        // Only the ranger opening a door can alert the room behind it.
        if (!IsOpen) Open(isPlayer);
    }

    /// <summary>
    /// The ranger usually unlocks the door standing in its doorway, where the trigger's enter
    /// event already fired (and was ignored) while it was locked: let them in now.
    /// </summary>
    private void AdmitThoseInDoorway()
    {
        if (!TryGetComponent<BoxCollider>(out var trigger) || !trigger.isTrigger) return;
        var center = transform.TransformPoint(trigger.center);
        var halfSize = Vector3.Scale(trigger.size, transform.lossyScale) * 0.5f;
        foreach (var other in Physics.OverlapBox(center, halfSize, transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            OnTriggerEnter(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!initialized) return;
        var occupant = Occupant(other, out _);
        if (occupant == null) return;
        occupants.Remove(occupant);
        // Enemies that died or left the floor while in the doorway no longer hold it open.
        occupants.RemoveWhere(o => o == null || !o.gameObject.activeInHierarchy || o is PrototypeEnemy { IsAlive: false });
        if (occupants.Count == 0) Close();
    }

    /// <summary>The ranger or a living enemy the collider belongs to, or null.</summary>
    private static Component Occupant(Collider other, out bool isPlayer)
    {
        var player = other.GetComponentInParent<PrototypePlayerMovement>();
        isPlayer = player != null;
        if (isPlayer) return player;
        var enemy = other.GetComponentInParent<PrototypeEnemy>();
        return enemy != null && enemy.IsAlive ? enemy : null;
    }

    /// <summary>Opens the door and keeps it open while an item lies in the doorway.</summary>
    public void OpenAndHold(GameObject blocker)
    {
        if (IsHidden || IsLocked) return;
        heldOpenBy = blocker;
        // An item opening the door never alerts the room.
        if (!IsOpen) Open(false);
    }

    private bool PlayerWithin(float range)
    {
        var player = FindAnyObjectByType<PrototypePlayerMovement>();
        return player != null && (player.transform.position - transform.position).sqrMagnitude <= range * range;
    }

    private void Open(bool mayAlert)
    {
        IsOpen = true;
        // Sounds are not positional: only creak for the ranger, or for a door opening near them.
        if (mayAlert || PlayerWithin(doorSoundRange)) PrototypeCombatSounds.Door();
        if (doorPanelCollider != null)
        {
            doorPanelCollider.enabled = false;
        }

        if (mayAlert && alertRandom != null && alertRandom.NextDouble() < alertChance)
        {
            AlertEnemiesInOwnerRoom();
        }

        StartPanelAnimation(openPanelPosition);
    }

    private void Close()
    {
        if (!IsOpen || heldOpenBy != null || IsBurnt)
        {
            return;
        }

        IsOpen = false;
        StartPanelAnimation(closedPanelPosition);
    }

    private void StartPanelAnimation(Vector3 target)
    {
        if (panelAnimation != null)
        {
            StopCoroutine(panelAnimation);
        }

        panelAnimation = StartCoroutine(AnimatePanel(target));
    }

    private IEnumerator AnimatePanel(Vector3 target)
    {
        if (doorPanel == null)
        {
            yield break;
        }

        var start = doorPanel.localPosition;
        var elapsed = 0f;

        while (elapsed < openingDuration)
        {
            elapsed += Time.deltaTime;
            var progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, openingDuration));
            doorPanel.localPosition = Vector3.Lerp(start, target, progress);
            SyncModel();
            yield return null;
        }

        doorPanel.localPosition = target;
        SyncModel();
        if (!IsOpen && !IsBurnt && doorPanelCollider != null)
        {
            doorPanelCollider.enabled = true;
        }

        panelAnimation = null;
    }

    /// <summary>The model slides with the (invisible) panel when the door opens and closes.</summary>
    private void SyncModel()
    {
        if (model != null && !IsBurnt) model.localPosition = modelClosedPosition + (doorPanel.localPosition - closedPanelPosition);
    }

    private void AlertEnemiesInOwnerRoom()
    {
        foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            var enemyPosition = enemy.transform.position;
            if (ownerRoomBounds.Contains(new Vector2(enemyPosition.x, enemyPosition.z)))
            {
                if (enemy.WakesByItself) enemy.WakeUp();
            }
        }
    }
}
