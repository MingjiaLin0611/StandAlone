using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Bake repeated cladding, road paint and truss members into one static mesh per
// structure. Walkable volumes keep simple box colliders independent of the trim.
internal sealed class PortSection
{
    public const string Folder = "Assets/Generated/Port";
    public readonly GameObject root;
    readonly Dictionary<Material, List<CombineInstance>> parts = new();
    static readonly Dictionary<PrimitiveType, Mesh> primitives = new();

    readonly Material[] metricSurfaces;

    public PortSection(string name, Vector3 origin, params Material[] metricSurfaces)
    {
        this.metricSurfaces = metricSurfaces;
        root = new GameObject(name);
        root.transform.position = origin;
    }

    static Mesh Primitive(PrimitiveType type)
    {
        if (primitives.TryGetValue(type, out var mesh) && mesh) return mesh;
        var source = GameObject.CreatePrimitive(type);
        mesh = source.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(source);
        primitives[type] = mesh;
        return mesh;
    }

    public void Shape(Material material, PrimitiveType type, Vector3 center, Vector3 size, Quaternion rotation)
    {
        Shape(material, Primitive(type), center, size, rotation);
    }

    public void Shape(Material material, Mesh mesh, Vector3 center, Vector3 size, Quaternion rotation)
    {
        if (!parts.TryGetValue(material, out var batch))
            parts[material] = batch = new List<CombineInstance>();
        batch.Add(new CombineInstance
        {
            mesh = mesh,
            transform = Matrix4x4.TRS(center, rotation, size)
        });
    }

    public void Collider(Vector3 center, Vector3 size)
    {
        var collider = root.AddComponent<BoxCollider>();
        collider.center = center;
        collider.size = size;
    }

    public void Box(Material material, float x, float y, float z, float w, float h, float d, bool solid = false)
    {
        var center = new Vector3(x, y, z);
        var size = new Vector3(w, h, d);
        Shape(material, PrimitiveType.Cube, center, size, Quaternion.identity);
        if (solid) Collider(center, size);
    }

    public void Beam(Material material, Vector3 from, Vector3 to, float width, float depth)
    {
        var delta = to - from;
        Shape(material, PrimitiveType.Cube, (from + to) * .5f,
            new Vector3(width, delta.magnitude, depth), Quaternion.FromToRotation(Vector3.up, delta));
    }

    // Project after combining: adjacent wall segments share a continuous UV grid in metres.
    static void ProjectSurfaceUVs(Mesh mesh)
    {
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = vertices[i];
            var n = normals[i];
            if (Mathf.Abs(n.y) > .7f)
                uv[i] = new Vector2(p.x, p.z * Mathf.Sign(n.y));
            else if (Mathf.Abs(n.x) > .7f)
                uv[i] = new Vector2(-p.z * Mathf.Sign(n.x), p.y);
            else
                uv[i] = new Vector2(p.x * Mathf.Sign(n.z), p.y);
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
    }

    public void Finish(string assetName, string folder = Folder)
    {
        var sections = new List<CombineInstance>();
        foreach (var group in parts)
        {
            var intermediate = new Mesh { indexFormat = IndexFormat.UInt32 };
            intermediate.CombineMeshes(group.Value.ToArray());
            if (System.Array.IndexOf(metricSurfaces, group.Key) >= 0) ProjectSurfaceUVs(intermediate);
            sections.Add(new CombineInstance { mesh = intermediate, transform = Matrix4x4.identity });
        }

        var path = folder + "/" + assetName + ".asset";
        var combined = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!combined) combined = new Mesh { name = assetName };
        combined.Clear();
        combined.indexFormat = IndexFormat.UInt32;
        combined.CombineMeshes(sections.ToArray(), false, false);
        if (AssetDatabase.Contains(combined)) EditorUtility.SetDirty(combined);
        else AssetDatabase.CreateAsset(combined, path);

        root.AddComponent<MeshFilter>().sharedMesh = combined;
        root.AddComponent<MeshRenderer>().sharedMaterials = parts.Keys.ToArray();
        foreach (var section in sections) Object.DestroyImmediate(section.mesh);
    }
}
