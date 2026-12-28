using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A finished creature model: a small tree of joints (legs, arms, head...) and, on each, one mesh
/// per paint. Built once per kind of creature; every creature of that kind shares the meshes.
/// </summary>
public sealed class PrototypeCreatureRig
{
    private sealed class JointData
    {
        public string Name;
        public int Parent;
        public Vector3 Position;
        public Quaternion Turn;
        public readonly Dictionary<Material, PrototypeMeshBuilder> Shapes = new();
        public readonly List<(Mesh mesh, Material paint)> Parts = new();
    }

    public const int Root = 0;

    private readonly List<JointData> joints = new() { new JointData { Name = "Rig", Turn = Quaternion.identity } };
    private bool finished;

    public int TriangleCount { get; private set; }

    public int Joint(string name, Vector3 position, int parent = Root, Vector3 turn = default)
    {
        joints.Add(new JointData { Name = name, Parent = parent, Position = position, Turn = Quaternion.Euler(turn) });
        return joints.Count - 1;
    }

    /// <summary>Where to add shapes of this paint on this joint (in the joint's own space).</summary>
    public PrototypeMeshBuilder Shape(int joint, Material paint)
    {
        var shapes = joints[joint].Shapes;
        if (!shapes.TryGetValue(paint, out var shape)) shapes[paint] = shape = new PrototypeMeshBuilder();
        return shape;
    }

    /// <summary>False once Unity has destroyed its meshes (the editor keeps statics after Play mode).</summary>
    public bool IsUsable
    {
        get
        {
            if (!finished) return false;
            foreach (var joint in joints)
                foreach (var part in joint.Parts)
                    if (part.mesh == null || part.paint == null) return false;
            return true;
        }
    }

    public void Finish(string name)
    {
        foreach (var joint in joints)
        {
            foreach (var pair in joint.Shapes)
            {
                TriangleCount += pair.Value.TriangleCount;
                joint.Parts.Add((pair.Value.ToMesh($"{name} {joint.Name}"), pair.Key));
            }
            joint.Shapes.Clear();
        }
        finished = true;
    }

    /// <summary>Creates the joints and their renderers under `holder`; returns the rig's root.</summary>
    public Transform Instantiate(Transform holder)
    {
        var made = new Transform[joints.Count];
        for (var i = 0; i < joints.Count; i++)
        {
            var data = joints[i];
            var joint = made[i] = new GameObject(data.Name).transform;
            joint.SetParent(i == Root ? holder : made[data.Parent], false);
            joint.localPosition = data.Position;
            joint.localRotation = data.Turn;
            foreach (var part in data.Parts)
            {
                var shape = new GameObject("Shape");
                shape.transform.SetParent(joint, false);
                shape.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                shape.AddComponent<MeshRenderer>().sharedMaterial = part.paint;
            }
        }
        return made[Root];
    }
}
