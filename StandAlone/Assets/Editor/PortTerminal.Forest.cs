using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

internal sealed partial class PortTerminal
{
    readonly Material freightTimber;

    static Texture2D GroundTexture(string file)
    {
        string path = "Assets/Art/Port/Surfaces/" + file;
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
            ?? throw new System.IO.FileNotFoundException(path);
    }

    static Material TexturedPaint(string name, string file, string tint, float repeatMeters)
    {
        var mat = Paint(name, tint);
        mat.mainTexture = GroundTexture(file);
        mat.mainTextureScale = Vector2.one / repeatMeters;
        return mat;
    }

    static Material HinterlandMaterial()
    {
        string path = PortSection.Folder + "/Coastal grass.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Nightfall/Coastal ground");
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetTexture("_Grass", GroundTexture("sparse_grass.jpg"));
        mat.SetTexture("_Litter", GroundTexture("leafy_grass.jpg"));
        mat.SetTexture("_Rock", GroundTexture("aerial_grass_rock.jpg"));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    void CoastalForest()
    {
        var forest = new GameObject("Coastal shelterbelts").transform;
        var random = new Random(1421);
        var wood = Paint("Coastal tree bark", "665240");
        var pine = Paint("Coastal pine needles", "445E50");
        var pineTips = Paint("Sunlit pine needles", "5C7961");
        var alder = Paint("Coastal alder leaves", "708052");
        var alderTips = Paint("Sunlit alder leaves", "859665");
        var meshes = new Mesh[4];
        for (int i = 0; i < meshes.Length; i++)
            meshes[i] = TreeMesh(i);
        // One jittered candidate per cell, with clearings following the drainage swales.
        for (int zCell = -26; zCell <= 26; zCell++)
        for (int xCell = -5; xCell <= 24; xCell++)
        {
            float x = (xCell + .8f * (float)random.NextDouble()) * 10;
            float z = (zCell + .8f * (float)random.NextDouble()) * 10;
            if (x < 142 && Mathf.Abs(z) < 78) continue;
            float density = Mathf.PerlinNoise((x + 510) * .026f, (z + 402) * .026f);
            if (density < .33f || random.NextDouble() > .44f + .5f * density) continue;
            bool broadleaf = density < .56f && random.NextDouble() < .62f;
            int variant = (broadleaf ? 2 : 0) + random.Next(2);
            float scale = .65f + (float)random.NextDouble() * .67f;
            Plant(forest, variant, x, HinterlandHeight(x, z) - .45f, z, scale);
        }

        var verge = new GameObject("East verge trees").transform;
        for (int z = -62; z <= 62; z += 15)
        {
            if (Mathf.Abs(z) < 6 || Mathf.Abs(Mathf.Abs(z) - 56) < 5) continue;
            var tree = Plant(verge, 2 + random.Next(2), 56.8f, .06f, z, .7f + .12f*(float)random.NextDouble());
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = .32f;
            trunk.height = 4.5f;
            trunk.center = new Vector3(.1f, 2.2f, 0);
        }

        GameObject Plant(Transform parent, int variant, float x, float y, float z, float scale)
        {
            bool broadleaf = variant >= 2;
            var tree = new GameObject(broadleaf ? "Coastal alder" : "Maritime pine");
            var t = tree.transform;
            t.SetParent(parent, false);
            t.position = new Vector3(x, y, z);
            t.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360, 0);
            t.localScale = new Vector3(scale, scale * (.9f + .27f * (float)random.NextDouble()), scale);
            tree.AddComponent<MeshFilter>().sharedMesh = meshes[variant];
            var renderer = tree.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = broadleaf ? new[] { wood, alder, alderTips } : new[] { wood, pine, pineTips };
            GameObjectUtility.SetStaticEditorFlags(tree, StaticEditorFlags.BatchingStatic);
            return tree;
        }
    }

    // Faceted crowns are closed volumes, so both sides of the harbour see full silhouettes.
    static Mesh TreeMesh(int variant)
    {
        var verts = new List<Vector3>();
        var faces = new[] { new List<int>(), new List<int>(), new List<int>() };
        var random = new Random(799 + variant);
        float Noise() => (float)random.NextDouble();
        void RingSection(Vector3 a, float r1, Vector3 b, float r2, int sides, int mat, float phase)
        {
            Vector3 axis = (b - a).normalized;
            var right = Vector3.Cross(axis, Vector3.forward).normalized;
            var forward = Vector3.Cross(right, axis);
            for (int i = 0; i < sides; i++)
            {
                Vector3 Radial(int k)
                {
                    float angle = phase + k * 2 * Mathf.PI / sides;
                    float radius = 1 + .12f * Mathf.Cos(k * 4 * Mathf.PI / sides + phase);
                    return (right * Mathf.Cos(angle) + forward * Mathf.Sin(angle)) * radius;
                }
                var u = Radial(i);
                var v = Radial((i + 1) % sides);
                int start = verts.Count;
                verts.Add(a + r1*u); verts.Add(b + r2*u);
                verts.Add(b + r2*v); verts.Add(a + r1*v);
                faces[mat].AddRange(new[] { start, start+1, start+2, start, start+2, start+3 });
            }
        }
        bool conifer = variant < 2;
        float height = conifer ? 12 : 8;
        var lean = new Vector3(.3f + .55f * Noise(), 0, .35f * Noise());
        RingSection(Vector3.zero, .33f, Vector3.up * (height-.4f) + lean, .055f, 7, 0, .2f);
        if (conifer)
        {
            for (int k = 0; k < 6; k++)
            {
                float t = k / 6f;
                float radius = (1 - .77f*t) * (2.5f + .6f*Noise());
                var basePoint = Vector3.up * (3.1f + k*1.36f) + lean * (.3f+t*.7f);
                float phase = Noise()*6;
                var skirt = basePoint + Vector3.up * .45f;
                RingSection(basePoint + Vector3.up*.8f, .1f, skirt, radius, 9, 1, phase);
                RingSection(skirt, radius, basePoint + Vector3.up*(3.4f-t*.65f), .045f, 9, k < 3 ? 1 : 2, phase);
            }
        }
        else
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i*2.4f + .35f*Noise();
                float spread = i == 5 ? .4f : 1.8f + .8f*Noise();
                var center = new Vector3(Mathf.Cos(angle)*spread, 5.5f+.42f*i, Mathf.Sin(angle)*spread);
                var basePoint = center - Vector3.up*1.65f;
                RingSection(Vector3.up*(2.5f+i*.22f), .15f, center, .06f, 6, 0, angle);
                float radius = 1.9f+.7f*Noise();
                var shoulder = center + Vector3.up*.86f;
                RingSection(basePoint, .20f, center, radius, 8, 1, angle);
                RingSection(center, radius, shoulder, radius*.92f, 8, i%2+1, angle);
                RingSection(shoulder, radius*.92f, center+Vector3.up*2, .04f, 8, i%2+1, angle);
            }
        }
        string name = (conifer ? "Maritime pine " : "Coastal alder ") + (variant%2+1);
        var path = PortSection.Folder + "/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) mesh = new Mesh { name = name };
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.subMeshCount = faces.Length;
        for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (AssetDatabase.Contains(mesh)) EditorUtility.SetDirty(mesh);
        else AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
