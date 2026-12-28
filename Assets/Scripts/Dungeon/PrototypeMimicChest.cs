using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A chest that is really a mimic (Pixel Dungeon's mimic idea). It looks and behaves like a
/// regular locked chest: without a key you cannot open it (so you cannot tell it apart). Trying
/// a key on it wakes the mimic, which springs out hunting; the key is not used up. The item it
/// was holding drops when the mimic dies. The spring itself is handled by the dungeon run.
/// A deliberate search (hold Space) that sees it marks it as suspicious: from then on its lid
/// twitches open like a mouth every `tellInterval` seconds.
/// </summary>
public sealed class PrototypeMimicChest : PrototypeInteractable
{
    private static readonly List<PrototypeMimicChest> Active = new();

    [SerializeField] private float tellInterval = 10f;
    [SerializeField] private float firstTellDelay = 0.8f;
    [SerializeField] private float tellSeconds = 0.7f;
    [SerializeField, Range(0f, 1f)] private float tellOpen = 0.45f;

    private Action<PrototypeMimicChest> spring;
    private bool sprung;
    private PrototypeChestModel model;
    private float nextTell;
    private float tellStarted = -1f;

    public PrototypeInventoryItem Loot { get; private set; }
    public bool IsSuspected { get; private set; }

    public override string InteractionPrompt => PrototypeKeys.Count(PrototypeKeyType.Regular) > 0
        ? "Space: Open with a key"
        : "Locked: needs a key";

    public override bool CanInteract(PrototypePlayerMovement player) => !sprung && player != null;

    public void Initialize(Renderer placeholder, PrototypeInventoryItem loot, Action<PrototypeMimicChest> onSpring)
    {
        Loot = loot;
        spring = onSpring;
        model = PrototypeChestModel.Build(transform, placeholder);
    }

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    public override void Interact(PrototypePlayerMovement player)
    {
        if (sprung || player == null) return;
        // Same as a real chest: no key, no opening (and no reveal).
        if (PrototypeKeys.Count(PrototypeKeyType.Regular) <= 0)
        {
            PrototypeGameUI.ShowNotice("This chest needs a key.");
            return;
        }
        sprung = true;
        spring?.Invoke(this);
    }

    /// <summary>A deliberate search: visible mimics in range start giving themselves away.</summary>
    public static int SearchAround(Vector2Int center, int distance, Func<Vector2Int, bool> isVisible)
    {
        var found = 0;
        foreach (var mimic in Active)
        {
            if (mimic == null || mimic.sprung || mimic.IsSuspected) continue;
            var cell = PrototypeLevelGenerator.WorldToGrid(mimic.transform.position);
            var offset = cell - center;
            if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) > distance) continue;
            if (isVisible != null && !isVisible(cell)) continue;
            mimic.IsSuspected = true;
            mimic.nextTell = Time.time + mimic.firstTellDelay;
            found++;
        }
        return found;
    }

    /// <summary>Presentation: the lid gapes open once like a mouth, then snaps shut.</summary>
    private void Update()
    {
        if (!IsSuspected || sprung || model == null || PrototypeGameUI.IsGamePaused) return;
        if (tellStarted < 0f)
        {
            if (Time.time < nextTell) return;
            tellStarted = Time.time;
        }
        var t = (Time.time - tellStarted) / tellSeconds;
        if (t >= 1f)
        {
            model.SetOpen(0f);
            tellStarted = -1f;
            nextTell = Time.time + tellInterval;
            return;
        }
        // Slow creak open, a little chatter, then a snap shut.
        var open = t < 0.6f ? Mathf.SmoothStep(0f, 1f, t / 0.6f) : 1f - Mathf.Pow((t - 0.6f) / 0.4f, 0.5f);
        var chatter = t > 0.25f && t < 0.6f ? Mathf.Sin(t * 90f) * 0.08f : 0f;
        model.SetOpen(Mathf.Clamp01(open * tellOpen + chatter));
    }
}
