using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class HideoutRestModels
{
    const string Folder = "Assets/Generated/Hideout";
    const string Finishes = "Assets/Art/Hideout/Finishes/";
    static Mesh cushion;

    public static void Build(string slot, int level, Transform parent)
    {
        if (level < 1 || level > 3) throw new ArgumentOutOfRangeException(nameof(level));
        var oak = MaterialAt(Finishes + "Oak");
        var weave = MaterialAt(Finishes + "Weave");
        var metal = MaterialAt(Finishes + "Brushed metal");
        var ticking = MaterialAt(Folder + "/Woven mattress ticking");
        var canvas = MaterialAt(PortSection.Folder + "/Tarpaulin bottle green");
        string name = slot == "Bed" && level == 1 ? "Floor mattress" : $"Rest {slot} {level}";
        var model = new PortSection(name, Vector3.zero, oak, weave, metal, ticking, canvas);
        switch (slot)
        {
            case "Bed": Bed(model, level, metal, weave, ticking, canvas); break;
            case "Seating": Seating(model, level, oak, weave, canvas); break;
            case "Rug": Rug(model, level, weave, ticking, canvas); break;
            case "Table": Table(model, level, oak, metal); break;
            default: throw new ArgumentException("Unknown rest facility " + slot, nameof(slot));
        }
        model.Finish(name, Folder);
        model.root.transform.SetParent(parent, false);
    }

    static Material MaterialAt(string path)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path + ".mat");
        if (!material) throw new FileNotFoundException("Missing hideout furniture material", path + ".mat");
        return material;
    }

    static void Bed(PortSection p, int level, Material metal, Material weave, Material ticking, Material canvas)
    {
        float baseY = level == 1 ? 0 : .34f;
        if (level >= 2)
        {
            foreach (int side in new[] { -1, 1 })
            {
                p.Box(metal, side * .62f, .28f, 0, .048f, .10f, 2.12f);
                foreach (int end in new[] { -1, 1 })
                {
                    float height = end == 1 ? .80f : .46f;
                    p.Shape(metal, PrimitiveType.Cylinder, new Vector3(side * .62f, height / 2, end * 1.06f),
                        new Vector3(.048f, height / 2, .048f), Quaternion.identity);
                }
            }
            p.Box(metal, 0, .78f, 1.06f, 1.24f, .045f, .045f);
            p.Box(metal, 0, .445f, -1.06f, 1.24f, .04f, .045f);
            for (int rail = -2; rail <= 2; rail++)
                p.Box(metal, rail * .2f, .55f, 1.06f, .02f, .43f, .02f);
            for (int slat = -4; slat <= 4; slat++)
                p.Box(metal, 0, .32f, slat * .23f, 1.24f, .035f, .062f);
        }

        float heightY = level == 3 ? .23f : .18f;
        float top = baseY + heightY;
        Soft(p, ticking, new Vector3(0, baseY + heightY / 2, 0), new Vector3(1.27f, heightY, 2.05f));
        p.Collider(new Vector3(0, top / 2, 0), new Vector3(1.27f, top, 2.05f));
        if (level < 3)
        {
            // Stitched tufts and a replacement fabric panel break up the bare ticking.
            foreach (float x in new[] { -.32f, .32f })
                foreach (float z in new[] { -.54f, 0, .54f })
                    Soft(p, canvas, new Vector3(x, top - .006f, z), new Vector3(.047f, .018f, .026f));
            if (level == 1)
                Soft(p, weave, new Vector3(-.37f, top - .002f, -.60f),
                    new Vector3(.26f, .019f, .32f), Quaternion.Euler(0, 6, 0));
            return;
        }

        Soft(p, canvas, new Vector3(0, top + .022f, -.32f), new Vector3(1.34f, .11f, 1.44f));
        Soft(p, weave, new Vector3(0, top + .087f, .30f), new Vector3(1.33f, .047f, .19f));
        foreach (float x in new[] { -.31f, .31f })
            Soft(p, weave, new Vector3(x, top + .07f, .74f), new Vector3(.60f, .17f, .44f),
                Quaternion.Euler(-6, x * 12, 0));
    }

    static void Seating(PortSection p, int level, Material oak, Material weave, Material canvas)
    {
        if (level == 1)
        {
            foreach (int side in new[] { -1, 1 })
            {
                p.Beam(oak, new Vector3(side * .21f, .015f, -.22f), new Vector3(side * .18f, .44f, -.17f), .046f, .046f);
                p.Beam(oak, new Vector3(side * .23f, .015f, .24f), new Vector3(side * .20f, .89f, .28f), .046f, .046f);
                p.Box(oak, side * .20f, .20f, 0, .03f, .04f, .42f);
            }
            for (int slat = -1; slat <= 1; slat++)
            {
                p.Box(oak, slat * .16f, .44f, 0, .152f, .04f, .49f);
                p.Box(oak, slat * .10f, .69f, .24f, .044f, .35f, .025f);
            }
            Soft(p, oak, new Vector3(0, .86f, .257f), new Vector3(.48f, .09f, .068f));
            p.Collider(new Vector3(0, .235f, 0), new Vector3(.48f, .47f, .49f));
            p.Collider(new Vector3(0, .68f, .24f), new Vector3(.46f, .44f, .07f));
            return;
        }

        bool sofa = level == 3;
        float width = sofa ? 1.88f : .77f;
        float depth = sofa ? .88f : .73f;
        float sideX = width / 2 - .065f;
        foreach (int side in new[] { -1, 1 })
        {
            foreach (int end in new[] { -1, 1 })
                p.Box(oak, side * sideX, .105f, end * (depth / 2 - .08f), .068f, .21f, .07f);
            if (sofa)
                Soft(p, canvas, new Vector3(side * sideX, .43f, .016f), new Vector3(.15f, .47f, depth));
            else
            {
                p.Beam(oak, new Vector3(side * sideX, .19f, -.25f), new Vector3(side * sideX, .58f, -.19f), .045f, .05f);
                Soft(p, oak, new Vector3(side * sideX, .595f, .01f), new Vector3(.09f, .054f, .63f));
            }
        }
        Soft(p, sofa ? canvas : oak, new Vector3(0, .28f, 0), new Vector3(width - .13f, .15f, depth));
        int seats = sofa ? 2 : 1;
        float seatWidth = (width - .23f) / seats;
        for (int seat = 0; seat < seats; seat++)
        {
            float x = (seat + .5f - seats / 2f) * seatWidth;
            Soft(p, weave, new Vector3(x, .42f, -.045f), new Vector3(seatWidth - .012f, .18f, depth - .13f));
            Soft(p, sofa ? canvas : weave, new Vector3(x, .69f, depth / 2 - .10f),
                new Vector3(seatWidth + .004f, .49f, .17f), Quaternion.Euler(8, 0, 0));
        }
        p.Collider(new Vector3(0, .25f, 0), new Vector3(width, .50f, depth));
        p.Collider(new Vector3(0, .69f, depth / 2 - .10f), new Vector3(width - .15f, .43f, .18f));
    }

    static void Rug(PortSection p, int level, Material weave, Material ticking, Material canvas)
    {
        float width = .62f + level * .43f;
        float depth = .38f + level * .35f;
        float end = depth / 2;
        p.Box(weave, 0, .018f, 0, width, .021f, depth);
        foreach (int sign in new[] { -1, 1 })
        {
            p.Box(canvas, 0, .031f, sign * (end - .072f), width, .007f, .034f);
            int knots = 7 + level * 3;
            for (int knot = 0; knot < knots; knot++)
            {
                float x = (knot + .5f) / knots * width - width / 2;
                float length = level == 1 ? .033f + (knot % 3) * .015f : .039f;
                p.Box(ticking, x, .015f, sign * (end + length / 2), .013f, .009f, length);
            }
        }
        if (level == 2)
        {
            p.Box(ticking, -.33f, .034f, .14f, .42f, .007f, .34f);
            for (int stitch = 0; stitch < 5; stitch++)
                foreach (int edge in new[] { -1, 1 })
                    p.Box(canvas, -.49f + stitch * .08f, .04f, .14f + edge * .15f, .012f, .006f, .042f);
        }
        if (level == 3)
        {
            foreach (int side in new[] { -1, 1 })
                p.Box(canvas, side * (width / 2 - .08f), .031f, 0, .037f, .007f, depth - .14f);
            for (int motif = -1; motif <= 1; motif++)
            {
                float x = motif * .48f;
                for (int edge = 0; edge < 4; edge++)
                {
                    var a = new Vector3(x + .23f * Mathf.Cos(edge * Mathf.PI / 2), .035f, .28f * Mathf.Sin(edge * Mathf.PI / 2));
                    var b = new Vector3(x + .23f * Mathf.Cos((edge + 1) * Mathf.PI / 2), .035f, .28f * Mathf.Sin((edge + 1) * Mathf.PI / 2));
                    p.Shape(ticking, PrimitiveType.Cube, (a + b) / 2, new Vector3(.025f, .008f, (b-a).magnitude), Quaternion.LookRotation(b-a));
                }
            }
        }
    }

    static void Table(PortSection p, int level, Material oak, Material metal)
    {
        float width = level == 1 ? .54f : level == 2 ? 1.06f : 1.28f;
        float depth = level == 1 ? .48f : .72f;
        float height = level == 1 ? .54f : .76f;
        int boards = level == 1 ? 3 : 5;
        for (int board = 0; board < boards; board++)
        {
            float z = depth * ((board + .5f) / boards - .5f);
            p.Box(oak, 0, height - .02f, z, width, .04f, depth / boards - .003f);
        }
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (width / 2 - .065f);
            foreach (int end in new[] { -1, 1 })
                p.Box(oak, x, (height - .04f) / 2, end * (depth / 2 - .065f), .054f, height - .04f, .054f);
            p.Box(oak, x, height - .082f, 0, .048f, .09f, depth - .11f);
            if (level == 2) p.Box(oak, x, .22f, 0, .042f, .07f, depth - .11f);
        }
        p.Box(oak, 0, height - .080f, depth / 2 - .065f, width - .12f, .085f, .038f);
        if (level == 1) p.Box(oak, 0, .15f, 0, width - .08f, .024f, depth - .08f);
        if (level == 2) p.Box(oak, 0, .23f, 0, width - .13f, .078f, .045f);
        if (level == 3)
        {
            p.Box(metal, .36f, .40f, .02f, .42f, .62f, .55f);
            for (int drawer = 0; drawer < 3; drawer++)
            {
                float y = .21f + drawer * .19f;
                p.Box(oak, .36f, y, -.279f, .41f, .179f, .048f);
                foreach (float x in new[] { .29f, .43f })
                    p.Box(metal, x, y + .025f, -.315f, .018f, .024f, .043f);
                p.Box(metal, .36f, y + .025f, -.335f, .158f, .018f, .018f);
            }
        }
        p.Collider(new Vector3(0, height / 2, 0), new Vector3(width, height, depth));
    }

    static void Soft(PortSection model, Material fabric, Vector3 center, Vector3 size)
        => Soft(model, fabric, center, size, Quaternion.identity);

    static void Soft(PortSection model, Material fabric, Vector3 center, Vector3 size, Quaternion rotation)
    {
        if (!cushion) cushion = CushionMesh();
        model.Shape(fabric, cushion, center, size, rotation);
    }

    // A rounded rectangular panel with a gently crowned face. Four samples
    // per corner retain the stitched silhouette without rendering a sphere per tuft.
    static Mesh CushionMesh()
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        const int ringSize = 16;
        void Ring(float y, float scale)
        {
            int first = vertices.Count;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 0 || corner == 3 ? .37f : -.37f;
                float cz = corner < 2 ? .37f : -.37f;
                for (int i = 0; i < 4; i++)
                {
                    float angle = (corner * 90 + i * 30) * Mathf.Deg2Rad;
                    vertices.Add(new Vector3(scale * (cx + .13f * Mathf.Cos(angle)), y,
                        scale * (cz + .13f * Mathf.Sin(angle))));
                }
            }
            if (first == 0) return;
            for (int i = 0; i < ringSize; i++)
            {
                int a = first + i, b = first + (i + 1) % ringSize;
                indices.AddRange(new[] { a-ringSize, a, b, a-ringSize, b, b-ringSize });
            }
        }
        Ring(-.50f, .76f);
        Ring(-.38f, .96f);
        Ring(-.17f, 1f);
        Ring(.20f, 1f);
        Ring(.38f, .96f);
        Ring(.48f, .76f);
        int topRing = vertices.Count - ringSize;
        int bottom = vertices.Count, top = bottom + 1;
        vertices.Add(Vector3.down * .50f);
        vertices.Add(Vector3.up * .50f);
        for (int i = 0; i < ringSize; i++)
        {
            int next = (i + 1) % ringSize;
            indices.AddRange(new[] { bottom, i, next, top, topRing + next, topRing + i });
        }
        var mesh = new Mesh { name = "Rounded furniture panel", hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices, 0);
        mesh.SetUVs(0, vertices.ConvertAll(p => new Vector2(p.x, p.z)));
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
