using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Goo leaves slime puddles behind as it moves. A ranger standing in slime moves slower and
/// cannot tumble (PrototypePlayerMovement asks IsSlimed). Puddles shrink away after a while.
/// A puddle is drawn only while its cell is in view through the fog of war (it still slows
/// you when unseen).
/// </summary>
public sealed class PrototypeSlimeTrail : MonoBehaviour
{
    [SerializeField] private float spacing = 2.5f;
    [SerializeField] private float puddleRadius = 2.6f;
    [SerializeField] private float lifetime = 9f;
    [SerializeField] private float shrinkSeconds = 1.5f;
    [SerializeField] private float splatSeconds = 0.22f;
    [SerializeField] private float puddleHeight = 0.09f;
    [SerializeField] private int bubblesPerPuddle = 3;
    [SerializeField] private float bubbleCycle = 1.6f;

    private sealed class Puddle
    {
        public Transform Transform;
        public Renderer Renderer;
        public Vector3 Position;
        public float Age;
        public float Radius;
        public Renderer Rim;
        public Transform[] Bubbles;
        public Renderer[] BubbleRenderers;
        public float[] BubblePhase;
    }

    // Puddles on the active floor; a short list, checked once per frame by the ranger.
    private static readonly List<Puddle> Active = new();

    private readonly List<Puddle> mine = new();
    private Vector3 lastDrop;
    private PrototypeEnemy enemy;
    private PrototypeFogOfWar fog;

    /// <summary>True when the position is inside any slime puddle.</summary>
    public static bool IsSlimed(Vector3 position)
    {
        foreach (var puddle in Active)
        {
            var offset = position - puddle.Position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= puddle.Radius * puddle.Radius) return true;
        }
        return false;
    }

    private void Start()
    {
        enemy = GetComponent<PrototypeEnemy>();
        lastDrop = transform.position;
    }

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        for (var i = mine.Count - 1; i >= 0; i--)
        {
            var puddle = mine[i];
            puddle.Age += Time.deltaTime;
            var remaining = lifetime - puddle.Age;
            if (remaining <= 0f) { Remove(puddle); continue; }
            var shrink = Mathf.Clamp01(remaining / shrinkSeconds);
            puddle.Radius = puddleRadius * shrink;
            // Splats in with a little overshoot, glistens, then dries up.
            var splat = PrototypeGooFx.EaseOutBack(Mathf.Clamp01(puddle.Age / splatSeconds));
            var size = puddleRadius * 2f * shrink * splat;
            puddle.Transform.localScale = new Vector3(size, puddleHeight * shrink, size);
            var visible = InView(puddle.Position);
            puddle.Renderer.enabled = visible;
            puddle.Rim.enabled = visible;
            AnimateBubbles(puddle, visible, shrink);
        }

        if (enemy == null || !enemy.IsAlive) return;
        var moved = transform.position - lastDrop;
        moved.y = 0f;
        if (moved.magnitude < spacing) return;
        lastDrop = transform.position;
        Drop(new Vector3(transform.position.x, 0.04f, transform.position.z));
    }

    private void Drop(Vector3 position)
    {
        var disc = new GameObject("Goo_Slime");
        disc.transform.SetParent(transform.parent, true);
        disc.transform.position = position;
        disc.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        disc.transform.localScale = new Vector3(0.01f, puddleHeight, 0.01f);
        var variant = Random.Range(0, 4);
        disc.AddComponent<MeshFilter>().sharedMesh = PrototypeGooFx.PuddleMesh(variant);
        var renderer = disc.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = PrototypeGooFx.Slime;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Dark, slightly larger under-layer gives the slime a soaked edge on the stone.
        var rim = new GameObject("Goo_Slime_Rim");
        rim.transform.SetParent(disc.transform, false);
        rim.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        rim.transform.localScale = new Vector3(1.07f, 0.5f, 1.07f);
        rim.AddComponent<MeshFilter>().sharedMesh = PrototypeGooFx.PuddleMesh(variant);
        var rimRenderer = rim.AddComponent<MeshRenderer>();
        rimRenderer.sharedMaterial = PrototypeGooFx.SlimeRim;
        rimRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var puddle = new Puddle
        {
            Transform = disc.transform, Renderer = renderer, Rim = rimRenderer, Position = position, Radius = puddleRadius,
            Bubbles = new Transform[bubblesPerPuddle], BubbleRenderers = new Renderer[bubblesPerPuddle], BubblePhase = new float[bubblesPerPuddle]
        };
        for (var i = 0; i < bubblesPerPuddle; i++)
        {
            var bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "Goo_Bubble";
            Destroy(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(transform.parent, true);
            var bubbleRenderer = bubble.GetComponent<Renderer>();
            bubbleRenderer.sharedMaterial = PrototypeGooFx.Bubble;
            bubbleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puddle.Bubbles[i] = bubble.transform;
            puddle.BubbleRenderers[i] = bubbleRenderer;
            puddle.BubblePhase[i] = Random.value;
            PlaceBubble(puddle, i);
        }
        renderer.enabled = rimRenderer.enabled = InView(position);
        mine.Add(puddle);
        Active.Add(puddle);
    }

    /// <summary>Bubbles swell on the slime and pop, then rise again somewhere else.</summary>
    private void AnimateBubbles(Puddle puddle, bool visible, float shrink)
    {
        for (var i = 0; i < puddle.Bubbles.Length; i++)
        {
            var before = puddle.BubblePhase[i];
            var phase = Mathf.Repeat(before + Time.deltaTime / bubbleCycle, 1f);
            puddle.BubblePhase[i] = phase;
            if (phase < before) PlaceBubble(puddle, i);
            var swell = phase < 0.85f ? Mathf.SmoothStep(0f, 1f, phase / 0.85f) : 0f;
            var size = 0.38f * swell * shrink;
            puddle.Bubbles[i].localScale = new Vector3(size, size * 0.8f, size);
            puddle.BubbleRenderers[i].enabled = visible && size > 0.01f;
        }
    }

    private void PlaceBubble(Puddle puddle, int index)
    {
        var offset = Random.insideUnitCircle * puddleRadius * 0.6f;
        puddle.Bubbles[index].position = puddle.Position + new Vector3(offset.x, puddleHeight * 0.8f, offset.y);
    }

    /// <summary>True when the cell is visible right now (or there is no fog on this floor).</summary>
    private bool InView(Vector3 position)
    {
        // The floor's fog is added after Goo; look it up until found.
        if (fog == null) fog = GetComponentInParent<PrototypeFogOfWar>();
        return fog == null || fog.IsCellVisible(PrototypeLevelGenerator.WorldToGrid(position));
    }

    private void Remove(Puddle puddle)
    {
        mine.Remove(puddle);
        Active.Remove(puddle);
        DestroyPuddle(puddle);
    }

    private static void DestroyPuddle(Puddle puddle)
    {
        if (puddle.Transform != null) Destroy(puddle.Transform.gameObject);
        foreach (var bubble in puddle.Bubbles)
            if (bubble != null) Destroy(bubble.gameObject);
    }

    private void OnDisable()
    {
        // Leaving the floor (or Goo dying with its floor) clears this Goo's slime.
        foreach (var puddle in mine)
        {
            Active.Remove(puddle);
            DestroyPuddle(puddle);
        }
        mine.Clear();
    }
}
