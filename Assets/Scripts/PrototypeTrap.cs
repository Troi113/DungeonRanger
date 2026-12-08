using System.Collections.Generic;
using UnityEngine;

public enum PrototypeTrapType
{
    ToxicGas,
    Fire,
    ParalyticGas,
    PoisonDart,
    Alarm,
    Lightning,
    Gripping,
    Summoning
}

/// <summary>
/// A generated trap that may be hidden and activates once when the ranger
/// steps on it.
/// </summary>
public sealed class PrototypeTrap : MonoBehaviour
{
    // Traps on the active floor by grid cell; floors that are switched off unregister their traps.
    private static readonly Dictionary<Vector2Int, PrototypeTrap> ActiveByCell = new();

    [SerializeField, Range(0f, 1f)] private float spentShade = 0.3f;
    [SerializeField, Range(0f, 2f)] private float armedGlow = 0.6f;
    [SerializeField] private float revealFadeSeconds = 1.6f;

    private Vector2Int cell;
    private PrototypeTrapType trapType;
    private bool isHidden;
    private Renderer[] visualRenderers;
    private Color trapColor;
    private PrototypeTrapPop pop;

    public bool IsActivated { get; private set; }
    public bool IsHidden => isHidden && !IsActivated;
    /// <summary>True once the trap's hiding was removed (revealed by mapping or activated).</summary>
    public bool WasRevealed => !isHidden;
    public PrototypeTrapType TrapType => trapType;

    public void Initialize(PrototypeTrapType type, bool hidden, Color color, Transform visualRoot)
    {
        trapType = type;
        isHidden = hidden;
        trapColor = color;
        visualRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
        pop = visualRoot.gameObject.AddComponent<PrototypeTrapPop>();
        pop.enabled = false;
        SetVisualState(!hidden, false);
    }

    public static bool TryGetAt(Vector2Int gridCell, out PrototypeTrap trap) => ActiveByCell.TryGetValue(gridCell, out trap);

    /// <summary>
    /// Pixel Dungeon-style search: each hidden, unsprung trap in the square of `distance` cells
    /// around `center` (Chebyshev distance) is revealed with probability `chance`, but only on
    /// cells `isVisible` accepts. Returns how many were revealed.
    /// </summary>
    public static int SearchAround(Vector2Int center, int distance, float chance, System.Func<Vector2Int, bool> isVisible)
    {
        var found = 0;
        foreach (var pair in ActiveByCell)
        {
            var trap = pair.Value;
            var offset = pair.Key - center;
            if (trap == null || !trap.IsHidden || Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) > distance) continue;
            if (isVisible != null && !isVisible(pair.Key)) continue;
            if (chance < 1f && Random.value >= chance) continue;
            trap.Reveal();
            found++;
        }
        return found;
    }

    private void OnEnable()
    {
        cell = PrototypeLevelGenerator.WorldToGrid(transform.position);
        ActiveByCell[cell] = this;
    }

    private void OnDisable()
    {
        if (ActiveByCell.TryGetValue(cell, out var registered) && registered == this) ActiveByCell.Remove(cell);
    }

    /// <summary>The trap type in words, e.g. "poison dart".</summary>
    private string TrapName => System.Text.RegularExpressions.Regex.Replace(trapType.ToString(), "(?<!^)([A-Z])", " $1").ToLowerInvariant();

    private string TrapEffect => trapType switch
    {
        PrototypeTrapType.ToxicGas => "Toxic gas spreads out.",
        PrototypeTrapType.Fire => "Flames burst up around you.",
        PrototypeTrapType.ParalyticGas => "Paralytic gas spreads out.",
        PrototypeTrapType.PoisonDart => "A dart poisons you.",
        PrototypeTrapType.Alarm => "A loud alarm wakes the whole floor and draws the monsters toward it.",
        PrototypeTrapType.Lightning => "Lightning strikes you, and the ground crackles with electricity.",
        PrototypeTrapType.Gripping => "Jaws grip your legs.",
        PrototypeTrapType.Summoning => "Creatures appear out of nowhere around you!",
        _ => ""
    };

    public void Reveal()
    {
        var wasHidden = isHidden && !IsActivated;
        isHidden = false;
        SetVisualState(true, IsActivated);
        if (!wasHidden || !isActiveAndEnabled) return;
        PrototypeGameLog.Add($"You discover a hidden {TrapName} trap.");
        PlayRevealAnimation();
    }

    /// <summary>Discovered (or set off while hidden): it gets "dusted off" and slowly fades in from clear to solid.</summary>
    private void PlayRevealAnimation()
    {
        if (!isActiveAndEnabled) return;
        PrototypeTrapRevealEffect.Play(transform.position, PrototypeLevelGenerator.TileSize * 0.35f);
        StartCoroutine(FadeIn());
    }

    /// <summary>
    /// Fades the trap from see-through to solid: each renderer briefly gets a transparent copy of
    /// its material, then its own materials come back.
    /// </summary>
    private System.Collections.IEnumerator FadeIn()
    {
        if (visualRenderers == null) yield break;
        var originals = new Material[visualRenderers.Length][];
        var fades = new Material[visualRenderers.Length][];
        for (var i = 0; i < visualRenderers.Length; i++)
        {
            var renderer = visualRenderers[i];
            if (renderer == null) continue;
            originals[i] = renderer.sharedMaterials;
            fades[i] = new Material[originals[i].Length];
            for (var m = 0; m < originals[i].Length; m++)
                if (originals[i][m] != null) fades[i][m] = TransparentCopy(originals[i][m]);
            renderer.sharedMaterials = fades[i];
        }

        for (var time = 0f; time < revealFadeSeconds; time += Time.deltaTime)
        {
            var alpha = Mathf.SmoothStep(0f, 1f, time / revealFadeSeconds);
            foreach (var set in fades)
                if (set != null)
                    foreach (var material in set)
                        if (material != null) SetAlpha(material, alpha);
            yield return null;
        }

        for (var i = 0; i < visualRenderers.Length; i++)
        {
            if (visualRenderers[i] != null && originals[i] != null) visualRenderers[i].sharedMaterials = originals[i];
            if (fades[i] != null) foreach (var material in fades[i]) if (material != null) Destroy(material);
        }
        // Re-apply in case the trap was set off while fading.
        SetVisualState(true, IsActivated);
    }

    private static Material TransparentCopy(Material source)
    {
        var material = new Material(source);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        SetAlpha(material, 0f);
        return material;
    }

    private static void SetAlpha(Material material, float alpha)
    {
        var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
        color.a = alpha;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsActivated || other.GetComponentInParent<PrototypePlayerStats>() == null)
        {
            return;
        }

        Activate(other.GetComponentInParent<PrototypePlayerStats>());
    }

    /// <summary>
    /// A thrown item landing on the trap sets it off. Effects that need the ranger to be
    /// standing on the trap do nothing; alarm and summoning still wake enemies.
    /// </summary>
    public bool ActivateByItem()
    {
        if (IsActivated) return false;
        var wasHidden = isHidden;
        isHidden = false;
        IsActivated = true;
        SetVisualState(true, true);
        if (wasHidden) PlayRevealAnimation();
        PrototypeGameLog.Add($"A thrown item sets off a {TrapName} trap.");
        PrototypeTrapSounds.Play(trapType);
        AnnounceTrap();
        Animate();
        if (trapType == PrototypeTrapType.Alarm) AlarmFloor();
        else if (trapType == PrototypeTrapType.Summoning) Summon();
        else SeedBlob();
        return true;
    }

    /// <summary>
    /// Gas and fire traps release Pixel Dungeon blobs on their cell (amounts from PD's traps):
    /// toxic gas 300 + 20 x floor, paralytic gas 80 + 5 x floor, fire on the cell and its neighbors.
    /// Returns false when this trap type does not release a blob or no blob grid exists.
    /// </summary>
    private bool SeedBlob()
    {
        var blobs = PrototypeBlobs.Active;
        if (blobs == null) return false;
        var floor = FindAnyObjectByType<PrototypeDungeonRun>()?.Floor ?? 1;
        switch (trapType)
        {
            case PrototypeTrapType.ToxicGas: blobs.Seed(PrototypeBlobs.Kind.ToxicGas, transform.position, 300 + 20 * floor); return true;
            case PrototypeTrapType.ParalyticGas: blobs.Seed(PrototypeBlobs.Kind.ParalyticGas, transform.position, 80 + 5 * floor); return true;
            case PrototypeTrapType.Fire: blobs.SeedFireArea(transform.position, 4); return true;
            case PrototypeTrapType.Lightning: blobs.SeedArea(PrototypeBlobs.Kind.Electricity, transform.position, 5); return true;
            default: return false;
        }
    }

    /// <summary>Restores a saved trap state without triggering any effect.</summary>
    public void RestoreState(bool activated, bool revealed)
    {
        IsActivated = activated;
        if (revealed || activated) isHidden = false;
        SetVisualState(!isHidden, IsActivated);
    }

    private void Activate(PrototypePlayerStats stats)
    {
        // Stepping on a hidden trap by accident reveals it with the same dust and fade-in.
        var wasHidden = isHidden;
        isHidden = false;
        IsActivated = true;
        SetVisualState(true, true);
        if (wasHidden) PlayRevealAnimation();

        var statuses = stats.GetComponent<PrototypeStatusEffects>();
        PrototypeGameLog.Add($"You step on a {TrapName} trap! {TrapEffect}");
        PrototypeTrapSounds.Play(trapType);
        AnnounceTrap();
        PrototypeScreenEffects.Trap(trapType);
        Animate();
        switch (trapType)
        {
            // Gas and fire traps release spreading blobs; the old instant effects are fallbacks.
            case PrototypeTrapType.ToxicGas:
                if (!SeedBlob()) statuses?.Apply(PrototypeStatusEffectType.Toxic, 6f);
                break;
            case PrototypeTrapType.Fire:
                if (!SeedBlob()) stats.TakeDamage(3);
                break;
            case PrototypeTrapType.ParalyticGas:
                if (!SeedBlob()) statuses?.Apply(PrototypeStatusEffectType.Paralyzed, PrototypeStatusEffects.ParalysisDuration);
                break;
            case PrototypeTrapType.PoisonDart:
                // PD poison dart: poison for 4 + floor/2 turns.
                statuses?.Poison(4f + (FindAnyObjectByType<PrototypeDungeonRun>()?.Floor ?? 1) / 2f);
                break;
            case PrototypeTrapType.Alarm:
                AlarmFloor();
                break;
            case PrototypeTrapType.Lightning:
                stats.TakeDamage(4);
                // The charge lingers on the trap and around it (and runs through water).
                SeedBlob();
                break;
            case PrototypeTrapType.Gripping:
                statuses?.Apply(PrototypeStatusEffectType.Gripped, 5f);
                break;
            case PrototypeTrapType.Summoning:
                Summon();
                break;
        }
    }

    /// <summary>Big battlefield text over the trap as it goes off ("ALARM!", "FIRE!").</summary>
    private void AnnounceTrap()
    {
        var (text, color) = trapType switch
        {
            PrototypeTrapType.Fire => ("FIRE!", new Color(1f, 0.55f, 0.2f)),
            PrototypeTrapType.ToxicGas => ("TOXIC GAS!", new Color(0.55f, 0.9f, 0.3f)),
            PrototypeTrapType.ParalyticGas => ("PARALYSIS!", new Color(0.95f, 0.9f, 0.4f)),
            PrototypeTrapType.PoisonDart => ("POISON DART!", new Color(0.7f, 0.45f, 0.95f)),
            PrototypeTrapType.Alarm => ("ALARM!", new Color(1f, 0.3f, 0.25f)),
            PrototypeTrapType.Lightning => ("LIGHTNING!", new Color(0.6f, 0.85f, 1f)),
            PrototypeTrapType.Gripping => ("GRIPPED!", new Color(0.8f, 0.8f, 0.85f)),
            PrototypeTrapType.Summoning => ("SUMMONING!", new Color(0.85f, 0.45f, 1f)),
            _ => (TrapName.ToUpperInvariant() + "!", Color.white)
        };
        PrototypeFloatingText.Announce(transform.position + Vector3.up * 2.5f, text, color, 30, 1.6f);
    }

    /// <summary>The squeeze-and-puff bounce, plus the alarm's red sound waves.</summary>
    private void Animate()
    {
        if (pop != null) pop.Play();
        if (trapType == PrototypeTrapType.Alarm) PrototypeAlarmWaves.Play(transform.position);
    }

    /// <summary>Summoning (after PD's SummoningTrap): creatures appear right around the trap, awake.</summary>
    private void Summon()
    {
        var run = FindAnyObjectByType<PrototypeDungeonRun>();
        var summoned = run != null ? run.SummonAround(transform.position, Random.value < 0.3f ? 3 : 2) : 0;
        // Off the dungeon run (test scenes), fall back to waking a sleeper.
        if (summoned == 0 && run == null) WakeOneEnemy();
    }

    private void SetVisualState(bool visible, bool activated)
    {
        if (visualRenderers == null)
        {
            return;
        }

        // Armed traps' runes glow in their bright type color; spent traps' runes go dark and unlit.
        // Stone and iron parts keep their own materials.
        var color = activated ? trapColor * spentShade : trapColor;
        color.a = 1f;
        var glow = activated ? Color.black : trapColor * armedGlow;
        foreach (var renderer in visualRenderers)
        {
            renderer.enabled = visible;
            if (!renderer.name.StartsWith("Rune_") && renderer.name != "Trap_Plate") continue;
            var material = renderer.material;
            material.color = color;
            if (!material.HasProperty("_EmissionColor")) continue;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow);
        }
    }

    /// <summary>
    /// The alarm wakes every monster on the floor and sends it to the trap. They hunt the
    /// ranger only once they see the ranger; otherwise they wander again after reaching it.
    /// </summary>
    private void AlarmFloor()
    {
        var alerted = 0;
        foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || !enemy.IsAlive) continue;
            enemy.InvestigateNoise(transform.position);
            alerted++;
        }
        if (alerted > 0) PrototypeGameLog.Add("Monsters all over the floor stir and come to look.");
    }

    private static void WakeOneEnemy()
    {
        foreach (var enemy in FindObjectsByType<PrototypeEnemy>(FindObjectsInactive.Exclude))
        {
            if (enemy != null && enemy.IsAlive && !enemy.IsAwake)
            {
                enemy.WakeUp();
                return;
            }
        }
    }
}
