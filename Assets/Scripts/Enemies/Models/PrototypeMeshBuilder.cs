using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Collects smooth, rounded shapes (ellipsoids, bent tapering tubes, turned profiles, soft-edged
/// blocks, thin sheets) into one mesh. Small pieces get fewer sides, so a creature stays at a few
/// thousand triangles, with one mesh per moving part and paint.
/// </summary>
public sealed class PrototypeMeshBuilder
{
    private const int StepsPerSegment = 3;
    private const float CreaseDot = 0.55f;

    private readonly List<Vector3> vertices = new();
    private readonly List<Vector3> normals = new();
    private readonly List<int> triangles = new();

    public int TriangleCount => triangles.Count / 3;

    public Mesh ToMesh(string name)
    {
        var mesh = new Mesh { name = name };
        if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>An ellipsoid of the given full size; big ones are rounder.</summary>
    public void Ball(Vector3 center, Vector3 size, Quaternion turn)
    {
        var widest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        if (widest < 0.25f) Ball(center, size, turn, 7, 4);
        else if (widest < 0.6f) Ball(center, size, turn, 10, 6);
        else if (widest < 1.3f) Ball(center, size, turn, 14, 8);
        else Ball(center, size, turn, 20, 12);
    }

    public void Ball(Vector3 center, Vector3 size, Quaternion turn, int sides, int rings)
    {
        var first = vertices.Count;
        var half = size * 0.5f;
        for (var r = 0; r <= rings; r++)
        {
            var polar = Mathf.PI * r / rings;
            for (var s = 0; s <= sides; s++)
            {
                var around = Mathf.PI * 2f * s / sides;
                var unit = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                Add(center + turn * Vector3.Scale(unit, half), turn * new Vector3(unit.x / half.x, unit.y / half.y, unit.z / half.z));
            }
        }
        Grid(first, rings, sides);
    }

    /// <summary>A smooth tube through the points (xyz = position, w = radius there), with rounded ends.</summary>
    public void Tube(IReadOnlyList<Vector4> points)
    {
        var widest = 0f;
        foreach (var point in points) widest = Mathf.Max(widest, point.w);
        Tube(points, widest < 0.09f ? 6 : widest < 0.2f ? 8 : widest < 0.45f ? 11 : 16);
    }

    public void Tube(IReadOnlyList<Vector4> points, int sides)
    {
        var path = Smooth(points);
        var first = vertices.Count;
        var side = Vector3.zero;
        var rows = 0;
        for (var i = 0; i < path.Count; i++)
        {
            var along = ((Vector3)path[Mathf.Min(i + 1, path.Count - 1)] - (Vector3)path[Mathf.Max(i - 1, 0)]).normalized;
            if (along.sqrMagnitude < 0.5f) along = Vector3.up;
            // Carry the same side vector along the curve, so the tube never twists.
            if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            else side = Vector3.ProjectOnPlane(side, along).normalized;
            if (i == 0) rows += Cap(path[0], -along, along, side, sides, true);
            Ring(path[i], path[i].w, along, side, sides, Vector3.zero, 0f);
            rows++;
            if (i == path.Count - 1) rows += Cap(path[i], along, along, side, sides, false);
        }
        Grid(first, rows - 1, sides);
    }

    /// <summary>A shape turned on a lathe: profile points are (radius, height); `stretch` makes it oval.</summary>
    public void Lathe(Vector3 at, Quaternion turn, IReadOnlyList<Vector2> profile, Vector2 stretch)
    {
        var widest = 0f;
        foreach (var point in profile) widest = Mathf.Max(widest, point.x);
        var sides = widest < 0.2f ? 8 : widest < 0.45f ? 14 : 20;
        for (var i = 0; i < profile.Count - 1; i++)
        {
            var here = Outward(profile, i);
            var before = i > 0 ? Outward(profile, i - 1) : here;
            var after = i < profile.Count - 2 ? Outward(profile, i + 1) : here;
            var low = Vector2.Dot(here, before) > CreaseDot ? (here + before).normalized : here;
            var high = Vector2.Dot(here, after) > CreaseDot ? (here + after).normalized : here;
            var first = vertices.Count;
            LatheRing(at, turn, profile[i], low, stretch, sides);
            LatheRing(at, turn, profile[i + 1], high, stretch, sides);
            Grid(first, 1, sides);
        }
    }

    /// <summary>A box with rounded edges and corners.</summary>
    public void Block(Vector3 center, Vector3 size, Quaternion turn, float round)
    {
        var half = size * 0.5f;
        var steps = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 0.6f ? 4 : 6;
        round = Mathf.Min(round, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
        for (var axis = 0; axis < 3; axis++)
            foreach (var sign in new[] { -1f, 1f })
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var first = vertices.Count;
                for (var i = 0; i < steps; i++)
                for (var j = 0; j < steps; j++)
                {
                    var point = Vector3.zero;
                    point[axis] = half[axis] * sign;
                    point[u] = BlockCoordinate(i, steps, half[u], round);
                    point[v] = BlockCoordinate(j, steps, half[v], round);
                    var inner = new Vector3(Mathf.Clamp(point.x, -half.x + round, half.x - round),
                        Mathf.Clamp(point.y, -half.y + round, half.y - round), Mathf.Clamp(point.z, -half.z + round, half.z - round));
                    var normal = (point - inner).normalized;
                    Add(center + turn * (inner + normal * round), turn * normal);
                }
                Grid(first, steps - 1, steps - 1);
            }
    }

    /// <summary>A thin skin (wing, fin, cloth scrap) over an outline, fanned from its first point and seen from both sides.</summary>
    public void Sheet(IReadOnlyList<Vector3> outline)
    {
        var normal = Vector3.zero;
        for (var i = 1; i < outline.Count - 1; i++) normal += Vector3.Cross(outline[i] - outline[0], outline[i + 1] - outline[0]);
        normal = normal.sqrMagnitude > 0f ? normal.normalized : Vector3.up;
        foreach (var side in new[] { 1f, -1f })
        {
            var first = vertices.Count;
            foreach (var point in outline) Add(point + normal * (0.012f * side), normal * side);
            for (var i = 1; i < outline.Count - 1; i++) Triangle(first, first + i, first + i + 1);
        }
    }

    // ---------------- Pieces ----------------

    /// <summary>Where a block face is cut: at its edges, where the rounding starts and (with 6 steps) halfway round.</summary>
    private static float BlockCoordinate(int step, int steps, float half, float round)
    {
        var fromEdge = Mathf.Min(step, steps - 1 - step);
        var inset = fromEdge == 0 ? 0f : fromEdge == 1 && steps > 4 ? round * 0.45f : round;
        return step * 2 < steps ? inset - half : half - inset;
    }

    private static Vector2 Outward(IReadOnlyList<Vector2> profile, int segment)
    {
        var along = profile[segment + 1] - profile[segment];
        return new Vector2(along.y, -along.x).normalized;
    }

    private void LatheRing(Vector3 at, Quaternion turn, Vector2 point, Vector2 outward, Vector2 stretch, int sides)
    {
        for (var s = 0; s <= sides; s++)
        {
            var around = Mathf.PI * 2f * s / sides;
            float x = Mathf.Cos(around), z = Mathf.Sin(around);
            Add(at + turn * new Vector3(x * point.x * stretch.x, point.y, z * point.x * stretch.y),
                turn * new Vector3(x * outward.x / stretch.x, outward.y, z * outward.x / stretch.y));
        }
    }

    private void Ring(Vector3 center, float radius, Vector3 along, Vector3 side, int sides, Vector3 lean, float leanAmount)
    {
        var other = Vector3.Cross(along, side);
        for (var s = 0; s <= sides; s++)
        {
            var around = Mathf.PI * 2f * s / sides;
            var outward = side * Mathf.Cos(around) + other * Mathf.Sin(around);
            Add(center + outward * radius, outward * (1f - leanAmount) + lean * leanAmount);
        }
    }

    /// <summary>A half-round end; returns how many rings it added (in path order).</summary>
    private int Cap(Vector4 end, Vector3 outward, Vector3 along, Vector3 side, int sides, bool isStart)
    {
        const int rings = 2;
        for (var i = 0; i < rings; i++)
        {
            var step = isStart ? rings - i : i + 1;
            var angle = Mathf.PI * 0.5f * step / rings;
            Ring((Vector3)end + outward * (end.w * Mathf.Sin(angle)), end.w * Mathf.Cos(angle), along, side, sides, outward, Mathf.Sin(angle));
        }
        return rings;
    }

    private static List<Vector4> Smooth(IReadOnlyList<Vector4> points)
    {
        var path = new List<Vector4>();
        for (var i = 0; i < points.Count - 1; i++)
        {
            Vector4 a = points[Mathf.Max(i - 1, 0)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Count - 1)];
            var steps = points.Count == 2 ? 1 : StepsPerSegment;
            for (var s = 0; s < steps; s++)
            {
                var t = (float)s / steps;
                var point = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                point.w = Mathf.Lerp(b.w, c.w, t);
                path.Add(point);
            }
        }
        path.Add(points[points.Count - 1]);
        return path;
    }

    private void Add(Vector3 position, Vector3 normal)
    {
        vertices.Add(position);
        normals.Add(normal.sqrMagnitude > 0f ? normal.normalized : Vector3.up);
    }

    /// <summary>Joins consecutive rows of (columns + 1) vertices.</summary>
    private void Grid(int first, int rows, int columns)
    {
        for (var r = 0; r < rows; r++)
        for (var c = 0; c < columns; c++)
        {
            var a = first + r * (columns + 1) + c;
            var b = a + columns + 1;
            Triangle(a, b, a + 1);
            Triangle(a + 1, b, b + 1);
        }
    }

    /// <summary>Adds a triangle facing the way its normals point; skips empty ones (poles, tips).</summary>
    private void Triangle(int a, int b, int c)
    {
        var face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (face.sqrMagnitude < 1e-12f) return;
        triangles.Add(a);
        if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) >= 0f) { triangles.Add(b); triangles.Add(c); }
        else { triangles.Add(c); triangles.Add(b); }
    }
}
