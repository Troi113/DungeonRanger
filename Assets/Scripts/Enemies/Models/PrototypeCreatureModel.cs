using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation only: base of the code-built creatures, bosses and townsfolk. Subclasses shape
/// their body in Build out of smooth pieces (Ball, Tube, Lathe, Block, Sheet), on joints whose
/// names tell PrototypeCreatureMotion how they move. All face +Z. Original work.
/// </summary>
public abstract class PrototypeCreatureModel
{
    protected const int Root = PrototypeCreatureRig.Root;

    protected static readonly Color Iron = new(0.42f, 0.44f, 0.5f);
    protected static readonly Color DarkIron = new(0.19f, 0.2f, 0.25f);
    protected static readonly Color Brass = new(0.82f, 0.6f, 0.22f);
    protected static readonly Color Bone = new(0.86f, 0.83f, 0.72f);
    protected static readonly Color Black = new(0.06f, 0.05f, 0.07f);
    protected static readonly Color Leather = new(0.36f, 0.23f, 0.13f);
    protected static readonly Color Wood = new(0.38f, 0.25f, 0.13f);

    protected static readonly float[] Sides = { -1f, 1f };

    // One finished rig per creature.
    private static readonly Dictionary<string, PrototypeCreatureRig> Finished = new();

    private PrototypeCreatureRig rig;

    /// <summary>The model name in the creature's data.</summary>
    public abstract string Id { get; }
    /// <summary>Overall scale. Ordinary creatures are kept a little smaller than the hero; bosses tower over them.</summary>
    protected virtual float Size => 0.8f;
    /// <summary>World units it hovers above the floor (0 = walks).</summary>
    protected virtual float Hover => 0f;

    protected abstract void Build();

    public GameObject Create(Transform parent, float floorY)
    {
        var holder = new GameObject($"Model_{Id}");
        holder.transform.SetParent(parent, false);
        var body = Rig().Instantiate(holder.transform);
        body.localPosition = new Vector3(0f, floorY, 0f);
        body.localScale = Vector3.one * Size;
        holder.AddComponent<PrototypeCreatureMotion>().Setup(body, Hover);
        return holder;
    }

    /// <summary>Triangles in the finished model.</summary>
    public int TriangleCount => Rig().TriangleCount;

    private PrototypeCreatureRig Rig()
    {
        if (Finished.TryGetValue(Id, out var finished) && finished.IsUsable) return finished;
        rig = new PrototypeCreatureRig();
        Build();
        rig.Finish(Id);
        return Finished[Id] = rig;
    }

    // ---------------- Pieces ----------------

    protected int Joint(string name, float x, float y, float z, int parent = Root, float pitch = 0f, float yaw = 0f, float roll = 0f) =>
        rig.Joint(name, new Vector3(x, y, z), parent, new Vector3(pitch, yaw, roll));

    protected void Ball(int joint, Material paint, Vector3 at, Vector3 size, float pitch = 0f, float yaw = 0f, float roll = 0f) =>
        rig.Shape(joint, paint).Ball(at, size, Quaternion.Euler(pitch, yaw, roll));

    protected void Ball(int joint, Material paint, Vector3 at, float size) => Ball(joint, paint, at, Vector3.one * size);

    /// <summary>A small ball with fewer triangles (eyes, studs, warts).</summary>
    protected void Bead(int joint, Material paint, Vector3 at, float size) =>
        rig.Shape(joint, paint).Ball(at, Vector3.one * size, Quaternion.identity, 8, 5);

    /// <summary>Points are (x, y, z, radius).</summary>
    protected void Tube(int joint, Material paint, params Vector4[] points) => rig.Shape(joint, paint).Tube(points);

    protected void Thin(int joint, Material paint, params Vector4[] points) => rig.Shape(joint, paint).Tube(points, 6);

    /// <summary>A pointed spike (horn, claw, tooth).</summary>
    protected void Spike(int joint, Material paint, Vector3 from, Vector3 to, float radius) =>
        rig.Shape(joint, paint).Tube(new[] { P(from, radius), P(Vector3.Lerp(from, to, 0.5f), radius * 0.62f), P(to, 0.01f) }, 7);

    /// <summary>Profile points are (radius, height).</summary>
    protected void Lathe(int joint, Material paint, Vector3 at, Vector2 stretch, params Vector2[] profile) =>
        rig.Shape(joint, paint).Lathe(at, Quaternion.identity, profile, stretch);

    protected void LatheTurned(int joint, Material paint, Vector3 at, Vector3 turn, params Vector2[] profile) =>
        rig.Shape(joint, paint).Lathe(at, Quaternion.Euler(turn), profile, Vector2.one);

    protected void Block(int joint, Material paint, Vector3 at, Vector3 size, float round = 0.08f, float pitch = 0f, float yaw = 0f, float roll = 0f) =>
        rig.Shape(joint, paint).Block(at, size, Quaternion.Euler(pitch, yaw, roll), round);

    protected void Sheet(int joint, Material paint, params Vector3[] outline) => rig.Shape(joint, paint).Sheet(outline);

    protected static Vector4 P(Vector3 at, float radius) => new(at.x, at.y, at.z, radius);
    protected static Vector4 P(float x, float y, float z, float radius) => new(x, y, z, radius);
    protected static Vector3 V(float x, float y, float z) => new(x, y, z);
    protected static Vector2 V(float radius, float height) => new(radius, height);

    protected static Material Paint(Color color, float smoothness = 0.15f) => PrototypeModelPaint.Get(color, smoothness);
    protected static Material Paint(float r, float g, float b, float smoothness = 0.15f) => PrototypeModelPaint.Get(new Color(r, g, b), smoothness);
    protected static Material Glow(Color color, float strength = 1.6f) => PrototypeModelPaint.Get(color * 0.6f, color * (strength * 0.5f), 0.5f);

    // ---------------- Shared parts ----------------

    /// <summary>Two eyes on a face at `at` (between them), looking along +Z.</summary>
    protected void Eyes(int joint, Material paint, Vector3 at, float spread, float size)
    {
        foreach (var side in Sides) Bead(joint, paint, at + Vector3.right * (spread * side), size);
    }

    /// <summary>A sword along +Z from the hand at `at`.</summary>
    protected void Blade(int joint, Vector3 at, float length, Material steel, Material grip)
    {
        Thin(joint, grip, P(at + V(0f, 0f, -0.25f), 0.06f), P(at + V(0f, 0f, 0.2f), 0.06f));
        Block(joint, steel, at + V(0f, 0f, 0.24f), V(0.5f, 0.12f, 0.1f), 0.04f);
        Block(joint, steel, at + V(0f, 0f, 0.26f + length * 0.45f), V(0.2f, 0.05f, length * 0.9f), 0.024f);
        Spike(joint, steel, at + V(0f, 0f, 0.2f + length * 0.88f), at + V(0f, 0f, 0.3f + length * 1.05f), 0.08f);
    }

    /// <summary>A membrane wing on its own joint, spread to one side with three finger bones.</summary>
    protected void Wing(int parent, Vector3 shoulder, float side, float span, float height, Material bone, Material skin)
    {
        var wing = Joint(side < 0f ? "Wing_L" : "Wing_R", shoulder.x * side, shoulder.y, shoulder.z, parent);
        var wrist = V(span * 0.45f * side, height * 0.55f, -0.1f);
        Vector3[] tips = { V(span * side, height * 0.5f, -0.25f), V(span * 0.85f * side, -height * 0.3f, -0.3f), V(span * 0.45f * side, -height * 0.5f, -0.25f) };
        Thin(wing, bone, P(0f, 0f, 0f, 0.1f), P(wrist, 0.07f));
        foreach (var tip in tips) Thin(wing, bone, P(wrist, 0.06f), P(Vector3.Lerp(wrist, tip, 0.5f) + Vector3.up * 0.05f, 0.045f), P(tip, 0.015f));
        Sheet(wing, skin, wrist, tips[0], Vector3.Lerp(tips[0], tips[1], 0.5f) + (wrist - tips[1]) * 0.12f, tips[1],
            Vector3.Lerp(tips[1], tips[2], 0.5f) + (wrist - tips[2]) * 0.15f, tips[2], V(0f, -height * 0.25f, 0f), V(0f, 0f, 0f));
        Spike(wing, bone, wrist, wrist + V(0.05f * side, 0.3f, 0.08f), 0.05f);
    }
}
