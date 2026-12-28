using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The hero's attacks:
/// J is the class attack (PrototypeSpecialAttack, given by the hero's class).
/// K performs a short facing-direction melee slash.
/// </summary>
[RequireComponent(typeof(PrototypePlayerMovement))]
public sealed class PrototypeCombat : MonoBehaviour
{
    [SerializeField] private int hitsToIdentify = 20;
    [Header("Melee")]
    [SerializeField] private int punchDamage = 1;
    [Tooltip("Reach in dungeon tiles; 1 tile = PrototypeLevelGenerator.TileSize world units.")]
    [SerializeField] private float punchReach = 1f;
    [SerializeField] private float punchCooldown = 0.35f;

    private PrototypePlayerMovement movement;
    private float nextBowTime;
    private float nextMeleeTime;
    private PrototypeHero hero;
    private readonly PrototypeSpecialAttack classlessAttack = new PrototypeArrowAttack(); // test scenes

    // What a special attack may use of its hero.
    public PrototypeHero Hero => hero;
    public PrototypeInventory Inventory => GetComponent<PrototypeInventory>();
    public Vector3 Facing => movement.FacingDirection;
    public int PunchDamage => punchDamage;

    private void Awake()
    {
        movement = GetComponent<PrototypePlayerMovement>();
        hero = GetComponent<PrototypeHero>();
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (PrototypeGameUI.IsGamePaused || Time.frameCount == PrototypeGameUI.ResumedFrame) return;

        var stats = GetComponent<PrototypePlayerStats>();
        if (stats != null && stats.IsDead) return;

        // Paralyzed or charmed heroes cannot attack.
        var statuses = GetComponent<PrototypeStatusEffects>();
        if (statuses != null && statuses.CannotAttack) return;

        if (Keyboard.current.jKey.wasPressedThisFrame && Time.time >= nextBowTime)
        {
            (hero != null ? hero.SpecialAttack : classlessAttack).Perform(this);
        }

        if (Keyboard.current.kKey.wasPressedThisFrame && Time.time >= nextMeleeTime)
            TryMeleeAttack();
    }

    private void TryMeleeAttack()
    {
        var weapon = GetComponent<PrototypeInventory>()?.GetSlot(0);
        if (weapon == null)
            PerformMeleeAttack(new PrototypeMeleeWeapons.WeaponData("punch", "Punch", punchDamage, punchReach, punchCooldown, Color.white));
        else if (weapon.EquipmentSlot == PrototypeEquipmentSlot.Weapon && PrototypeMeleeWeapons.TryGet(weapon.ItemId, out var meleeWeapon))
        {
            // Strength (Pixel Dungeon rules): too weak = slower attacks; extra Strength = bonus damage.
            var strength = GetComponent<PrototypePlayerStats>()?.EffectiveStrength ?? 10;
            var shortfall = PrototypeStrength.Shortfall(weapon, strength);
            var bonus = Random.Range(0, PrototypeStrength.Excess(weapon, strength) + 1);
            PerformMeleeAttack(new PrototypeMeleeWeapons.WeaponData(meleeWeapon.Id, meleeWeapon.Name,
                meleeWeapon.Damage + weapon.UpgradeLevel + bonus, meleeWeapon.Range,
                meleeWeapon.Cooldown * PrototypeStrength.WeaponDelayMultiplier(shortfall), meleeWeapon.Color));
        }
    }

    private float lastBowCooldown;

    /// <summary>How much of the bow's cooldown is left (1 just fired, 0 ready); for the HUD.</summary>
    public float BowCooldownFraction => lastBowCooldown > 0f ? Mathf.Clamp01((nextBowTime - Time.time) / lastBowCooldown) : 0f;

    /// <summary>Starts the J attack's cooldown (stretched while slowed) and reveals an invisible hero.</summary>
    public void BeginSpecial(float cooldown)
    {
        lastBowCooldown = cooldown * (GetComponent<PrototypeStatusEffects>()?.ActionDelayMultiplier ?? 1f);
        nextBowTime = Time.time + lastBowCooldown;
        EndInvisibility();
    }

    private void PerformMeleeAttack(PrototypeMeleeWeapons.WeaponData weapon)
    {
        PrototypeGameLog.Add(weapon.Id == "punch" ? "You throw a punch." : $"You attack with your {weapon.Name}.");
        EndInvisibility();
        PrototypeCombatSounds.Swing();
        // Slowed: attacks take twice as long (Pixel Dungeon Slow).
        nextMeleeTime = Time.time + weapon.Cooldown * (GetComponent<PrototypeStatusEffects>()?.ActionDelayMultiplier ?? 1f);
        var facing = movement.FacingDirection;
        facing.y = 0f;
        facing.Normalize();
        var depth = weapon.Range * PrototypeLevelGenerator.TileSize;

        // The Ranger model winds up and strikes; the blow lands at the strike moment.
        // The old box swing is only a fallback when the model is missing.
        var attackAnimation = GetComponent<PrototypeHeroAttackAnimation>();
        if (attackAnimation != null && attackAnimation.PlayAttack(weapon.Id, weapon.Cooldown * 0.85f, MeleeReachDistance(weapon, facing, depth)))
        {
            StartCoroutine(StrikeAfter(attackAnimation.StrikeDelay, weapon, facing));
            return;
        }
        ResolveMeleeHit(weapon, facing);
        StartCoroutine(AnimateSlash(facing, depth));
    }

    /// <summary>
    /// How far ahead the attack animation stretches the fist or weapon tip: to the far edge of the
    /// hit area, or to the nearest enemy in it, never through a wall or closed door. Looks only.
    /// </summary>
    private float MeleeReachDistance(PrototypeMeleeWeapons.WeaponData weapon, Vector3 facing, float depth)
    {
        var reach = depth;
        var side = new Vector3(facing.z, 0f, -facing.x);
        var halfWidth = PrototypeLevelGenerator.TileSize * 0.5f;
        foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive) continue;
            var collider = enemy.GetComponent<Collider>();
            var offset = (collider != null ? collider.ClosestPoint(transform.position) : enemy.transform.position) - transform.position;
            offset.y = 0f;
            var ahead = Vector3.Dot(offset, facing);
            if (ahead < 0f || ahead > depth || Mathf.Abs(Vector3.Dot(offset, side)) > halfWidth) continue;
            reach = Mathf.Min(reach, ahead + 0.3f);
        }

        foreach (var hit in Physics.RaycastAll(transform.position, facing, depth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (PrototypeSolids.IsWall(hit.collider))
                reach = Mathf.Min(reach, hit.distance - 0.2f);
        return Mathf.Max(0f, reach);
    }

    /// <summary>
    /// An unidentified equipped melee weapon identifies itself after landing enough hits on
    /// enemies (Pixel Dungeon's weapons learn the same way).
    /// </summary>
    private void CountHitTowardIdentify()
    {
        var weapon = GetComponent<PrototypeInventory>()?.GetSlot(0);
        if (weapon == null || weapon.IsIdentified) return;
        if (++weapon.Hits < hitsToIdentify) return;
        weapon.IsIdentified = true;
        var name = weapon.ItemId.Replace('_', ' ');
        PrototypeGameUI.ShowNotice($"You are now familiar with your {name}.");
        PrototypeGameLog.Add($"Your {name} is identified: {(weapon.UpgradeLevel >= 0 ? "+" : "")}{weapon.UpgradeLevel}{(weapon.IsCursed ? ", cursed" : "")}.");
    }

    /// <summary>Attacking reveals an invisible ranger (Pixel Dungeon rule).</summary>
    private void EndInvisibility() =>
        GetComponent<PrototypeStatusEffects>()?.Cure(PrototypeStatusEffectType.Invisible);

    private IEnumerator StrikeAfter(float delay, PrototypeMeleeWeapons.WeaponData weapon, Vector3 facing)
    {
        yield return new WaitForSeconds(delay);
        var stats = GetComponent<PrototypePlayerStats>();
        if (stats == null || !stats.IsDead) ResolveMeleeHit(weapon, facing);
    }

    /// <summary>Damages enemies in the tile-wide box ahead and plays the impact effects on a hit.</summary>
    private void ResolveMeleeHit(PrototypeMeleeWeapons.WeaponData weapon, Vector3 facing)
    {
        var side = new Vector3(facing.z, 0f, -facing.x);
        // The hit area is a tile-wide box in front of the player, weapon.Range tiles deep.
        var depth = weapon.Range * PrototypeLevelGenerator.TileSize;
        var halfWidth = PrototypeLevelGenerator.TileSize * 0.5f;
        var hits = 0;
        var heavy = weapon.Damage >= 3 || weapon.Id == "spear";

        foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            var collider = enemy.GetComponent<Collider>();
            var closest = collider != null ? collider.ClosestPoint(transform.position) : enemy.transform.position;
            var offset = closest - transform.position;
            offset.y = 0f;
            var distance = offset.magnitude;
            var forward = Vector3.Dot(offset, facing);
            if (forward >= 0f && forward <= depth && Mathf.Abs(Vector3.Dot(offset, side)) <= halfWidth && HasClearPath(offset, distance))
            {
                if (enemy.TryEvade()) continue;
                // Followup Strike talent buff: spent by the first enemy this swing hits.
                var followup = GetComponent<PrototypeTalents>()?.TakeFollowupBonus(enemy) ?? 0;
                var damage = weapon.Damage + followup;
                enemy.TakeDamage(hero != null ? hero.MeleeDamage(damage, enemy) : damage, true);
                hits++;
                PrototypeGameFeel.Sparks(new Vector3(closest.x, 1.1f, closest.z), new Color(1f, 0.85f, 0.45f), heavy ? 22 : 14);
            }
        }

        if (hits == 0)
        {
            PrototypeGameLog.Add("Your attack hits nothing.");
            return;
        }
        PrototypeCombatSounds.MeleeHit();
        CountHitTowardIdentify();
        // Bigger weapons and multi-hits land harder.
        PrototypeGameFeel.HitStop(heavy ? 0.09f : 0.06f + 0.015f * (hits - 1));
        PrototypeGameFeel.Shake(heavy ? 0.35f : 0.22f, 0.18f);
    }

    /// <summary>No wall or closed door between the hero and that offset.</summary>
    public bool HasClearPath(Vector3 offset, float distance)
    {
        if (distance < 0.001f) return true;
        return !PrototypeSolids.Blocks(transform.position, offset / distance, distance);
    }

    private IEnumerator AnimateSlash(Vector3 direction, float reach)
    {
        var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slash.name = "Melee_Slash";
        slash.transform.SetPositionAndRotation(
            transform.position + Vector3.up * 0.25f + direction * 0.7f,
            Quaternion.LookRotation(direction));
        slash.transform.localScale = new Vector3(0.12f, 0.12f, 0.1f);
        slash.GetComponent<Renderer>().sharedMaterial = CreateMaterial("Prototype Slash Material", new Color(1f, 0.55f, 0.1f));

        var elapsed = 0f;
        const float duration = 0.18f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            var progress = Mathf.Clamp01(elapsed / duration);
            slash.transform.position = transform.position + Vector3.up * 0.25f + direction * Mathf.Lerp(0.45f, reach * 0.5f, progress);
            slash.transform.localScale = new Vector3(Mathf.Lerp(0.12f, PrototypeLevelGenerator.TileSize * 0.9f, progress), 0.12f, Mathf.Lerp(0.1f, reach * 0.9f, progress));
            yield return null;
        }

        Destroy(slash);
    }

    private static Material CreateMaterial(string materialName, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader)
        {
            name = materialName,
            color = color
        };
        material.SetFloat("_Smoothness", 0f);
        return material;
    }
}
