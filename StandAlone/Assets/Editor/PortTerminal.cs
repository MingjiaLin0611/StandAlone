using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Nightfall;

// Coordinates follow the quay. The sea lies west of x = -60; the exit is
// visible from the northbound service road between the apron and sheds.
internal sealed partial class PortTerminal
{
    public static readonly Vector3 Spawn = new Vector3(-7, .09f, -38);
    public static readonly Vector3 Exit = new Vector3(2, .04f, 59);
    readonly Material concrete, asphalt, seal, steel, zinc, ivory, ochre, brick, blue, glass, turf, leaf, bark;
    readonly Material wall, cladding, warehouseFloor;
    readonly Material[] cargo;

    static Color Swatch(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return color;
    }

    static Material Paint(string name, string hex, float smoothness = .22f)
    {
        string path = PortSection.Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = Swatch(hex);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public PortTerminal()
    {
        if (!AssetDatabase.IsValidFolder(PortSection.Folder))
            AssetDatabase.CreateFolder("Assets/Generated", "Port");
        concrete = Surface("Quayside concrete", "concrete_floor_01", 2f);
        asphalt = Surface("Service road asphalt", "asphalt_04", 4f);
        asphalt.color = Swatch("899098");
        asphalt.SetFloat("_Smoothness", .55f);
        wall = Surface("Painted warehouse concrete", "concrete_wall_003", 8f);
        cladding = Surface("Painted corrugated panels", "factory_wall", 3f);
        warehouseFloor = Surface("Warehouse floor finish", "garage_floor", 2.6f);
        seal = Paint("Joint seal and rubber", "383B3A");
        steel = Paint("Graphite steel", "495458");
        zinc = Paint("Galvanized steel", "A7AAA4", .38f);
        ivory = Paint("Chalk white", "E4E1D2");
        ochre = Paint("Safety yellow", "E6B551");
        brick = Paint("Crane oxide red", "AA493A");
        blue = Paint("Roof enamel", "416B80");
        glass = Paint("Blue grey glazing", "5C8191", .66f);
        turf = TexturedPaint("Grass verge", "sparse_grass.jpg", "D6D1AE", 3);
        leaf = Paint("Coastal foliage", "647A52");
        bark = Paint("Aged timber", "817360");
        freightTimber = TexturedPaint("Freight timber", "raw_plank_wall/RawPlankWall.jpg", "BC956C", 1);
        cargo = new[] { Paint("Freight iron red", "9C5344"), Paint("Freight cobalt", "44647D"),
            Paint("Freight jade", "607F75"), Paint("Freight ochre", "BF944C") };
    }

    static Material Surface(string name, string source, float repeatMeters)
    {
        var path = "Assets/Art/Port/Surfaces/" + source + "/";
        var surface = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "Surface.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "Normal.jpg");
        if (!surface || !normal)
            throw new System.IO.FileNotFoundException("Missing port texture set: " + path);
        var material = Paint(name, "FFFFFF", 1f);
        material.mainTexture = surface;
        material.mainTextureScale = Vector2.one / repeatMeters;
        material.SetTexture("_BumpMap", normal);
        material.SetFloat("_BumpScale", .8f);
        material.SetFloat("_SmoothnessTextureChannel", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        return material;
    }

    public void Build()
    {
        GroundAndWater();
        RoadAndApron();
        Perimeter();
        var crane = QuayCrane(new Vector3(-49, 0, -8));
        var second = Object.Instantiate(crane, new Vector3(-49, 0, 45), Quaternion.identity);
        second.name = "North quay crane";
        FreightYard();
        TransitSheds();
        WarehouseCargo();
        FreightStaging();
        Gatehouse();
        Loot();
        BuildDistricts();
    }

    void GroundAndWater()
    {
        var ground = new PortSection("Ground", Vector3.zero, concrete);
        ground.Box(concrete, 38, -1.5f, 0, 196, 3, 144, true);
        ground.Finish("Quay surface");
        BuildHinterland();

        var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "Harbour water";
        sea.transform.position = new Vector3(0, -2.1f, 0);
        sea.transform.localScale = new Vector3(150, 1, 150);
        Object.DestroyImmediate(sea.GetComponent<Collider>());
        const string path = PortSection.Folder + "/Harbour surface.mat";
        var surface = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!surface)
        {
            surface = new Material(Shader.Find("Nightfall/Harbour Water"));
            AssetDatabase.CreateAsset(surface, path);
        }
        sea.GetComponent<MeshRenderer>().sharedMaterial = surface;
    }

    static float HinterlandHeight(float x, float z)
    {
        float distance = Mathf.Max(0, x - 142, Mathf.Abs(z) - 78);
        float inland = Mathf.SmoothStep(0, 1, distance / 150);
        float broad = Mathf.PerlinNoise((x + 410) * .009f, (z + 560) * .009f);
        float bank = Mathf.PerlinNoise((x + 220) * .023f, (z + 460) * .023f);
        float shelf = Mathf.SmoothStep(0, 1, distance / 30);
        float swale = Mathf.Pow(1 - Mathf.Abs(2 * bank - 1), 4);
        return -.75f + inland * (5 + 43 * broad + 9 * bank)
            + shelf * (6 * bank - 4 * swale);
    }

    void BuildHinterland()
    {
        // Vary the coastline beyond the engineered quay. The play surface and
        // its perimeter colliders stay level and independent of this backdrop.
        const int columns = 81, rows = 151;
        var vertices = new Vector3[columns * rows];
        var uv = new Vector2[vertices.Length];
        var blend = new Color[vertices.Length];
        var indices = new int[(columns - 1) * (rows - 1) * 6];
        int index = 0;
        for (int j = 0; j < rows; j++)
        {
            float z = (j - rows / 2) * 8;
            float shore = Mathf.SmoothStep(0, 1, (Mathf.Abs(z) - 72) / 72);
            float edge = -60 - shore * (22 + 51 * Mathf.PerlinNoise(z * .012f + 10, 3));
            for (int i = 0; i < columns; i++)
            {
                float x = edge + i * 8;
                int k = j * columns + i;
                float y = HinterlandHeight(x, z);
                if (i == 0) y = -3.5f;
                else if (i == 1) y = Mathf.Lerp(y, -.4f, shore);
                vertices[k] = new Vector3(x, y, z);
                uv[k] = new Vector2(x, z);
                float clearings = Mathf.PerlinNoise((x + 24) * .035f, (z + 173) * .035f);
                float rocky = Mathf.InverseLerp(14, 33, y + 10 * clearings);
                blend[k] = new Color(Mathf.SmoothStep(0, 1, clearings), rocky, 0, 1);
                if (i == columns - 1 || j == rows - 1) continue;
                indices[index++] = k;
                indices[index++] = k + columns;
                indices[index++] = k + 1;
                indices[index++] = k + 1;
                indices[index++] = k + columns;
                indices[index++] = k + columns + 1;
            }
        }
        var horizon = new GameObject("Coastal horizon");
        string path = PortSection.Folder + "/Coastal hinterland.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) mesh = new Mesh { name = "Coastal hinterland" };
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = blend;
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (AssetDatabase.Contains(mesh)) EditorUtility.SetDirty(mesh);
        else AssetDatabase.CreateAsset(mesh, path);
        horizon.AddComponent<MeshFilter>().sharedMesh = mesh;
        horizon.AddComponent<MeshRenderer>().sharedMaterial = HinterlandMaterial();
        CoastalForest();
    }
    public void Daylight(Camera camera)
    {
        camera.farClipPlane = 640;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.backgroundColor = Swatch("BACBD1");
        string path = PortSection.Folder + "/Marine daylight.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!sky)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, path);
        }
        sky.SetColor("_SkyTint", Swatch("ADC1D1"));
        sky.SetColor("_GroundColor", Swatch("ABB6B4"));
        sky.SetFloat("_AtmosphereThickness", .72f);
        sky.SetFloat("_Exposure", 1.02f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 215;
        RenderSettings.fogEndDistance = 570;
        RenderSettings.fogColor = Swatch("BDC9CB");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Swatch("CEDDE3");
        RenderSettings.ambientEquatorColor = Swatch("A8B3B4");
        RenderSettings.ambientGroundColor = Swatch("959082");
        var sun = System.Array.Find(Object.FindObjectsByType<Light>(FindObjectsSortMode.None),
            light => light.type == LightType.Directional);
        sun.transform.rotation = Quaternion.Euler(44, 32, 0);
        sun.color = Swatch("FFF2DB");
        sun.intensity = 1.25f;
        RenderSettings.sun = sun;
    }

    void RoadAndApron()
    {
        var p = new PortSection("Service road and wharf markings", Vector3.zero, asphalt);
        // Flat paint and drainage channels are visual only and never catch the controller.
        p.Box(asphalt, 2, .012f, 0, 13.6f, .024f, 144);
        p.Box(asphalt, 34.15f, .012f, 0, 50.7f, .024f, 9);
        foreach (float x in new[] { -4.4f, 8.4f })
            p.Box(ivory, x, .032f, 0, .14f, .012f, 143);
        for (int z = -68; z < 69; z += 8)
            p.Box(ochre, 2, .036f, z, .16f, .012f, 3.5f);
        var seam = Paint("Pavement joints", "847F75");
        for (int z = -64; z <= 64; z += 8)
        {
            p.Box(seam, -32.5f, .012f, z, 54, .016f, .065f);
            if (z != 0) p.Box(seam, 34.5f, .012f, z, 50, .016f, .065f);
        }
        foreach (float x in new[] { -40f, -28f, -15f })
            p.Box(seam, x, .012f, 0, .07f, .016f, 144);
        foreach (float x in new[] { -54f, -44f })
            p.Box(steel, x, .028f, 0, .17f, .055f, 143);
        foreach (float x in new[] { -58.4f, -39.3f })
            p.Box(ochre, x, .035f, 0, .16f, .015f, 142);
        for (int z = -30; z <= 54; z += 42)
        {
            for (int i = 0; i < 10; i++)
                p.Box(ivory, -3.8f + i * 1.27f, .042f, z, .62f, .015f, 2.2f);
        }
        for (int z = -56; z <= 60; z += 24)
        {
            p.Box(ivory, 5.1f, .042f, z, .24f, .012f, 2.7f);
            foreach (int side in new[] { -1, 1 })
                p.Beam(ivory, new Vector3(5.1f + side * .7f, .043f, z + .25f),
                    new Vector3(5.1f, .043f, z + 1.6f), .21f, .015f);
        }
        p.Finish("Terminal paving");
    }

    void Perimeter()
    {
        var p = new PortSection("Quay edge and perimeter", Vector3.zero, concrete, turf);
        // A low solid curb and two rails run the full length of the waterside
        // edge. Other edges have continuous parapets behind the verges.
        p.Box(concrete, -59.7f, .19f, 0, .6f, .38f, 144, true);
        p.Box(steel, -59.7f, 1.06f, 0, .075f, .09f, 144, true);
        p.Box(zinc, -59.7f, .7f, 0, .055f, .06f, 144, true);
        for (int z = -70; z <= 70; z += 5)
            p.Box(steel, -59.7f, .7f, z, .1f, .86f, .1f);
        for (int z = -62; z < 70; z += 18)
        {
            p.Box(seal, -60.2f, -1, z, .5f, 1.6f, .85f);
            p.Box(ochre, -57.3f, .24f, z, .66f, .48f, .68f, true);
            p.Box(ochre, -57.3f, .53f, z, .94f, .14f, .68f);
        }
        // The former boundary is a divided verge with three through roads to the east.
        foreach (var span in new[] { new Vector2(-72,-61), new Vector2(-51,-6),
            new Vector2(6,51), new Vector2(61,72) })
        {
            float z = (span.x + span.y) / 2, length = span.y - span.x;
            p.Box(concrete, 59.8f, .78f, z, .4f, 1.56f, length, true);
            p.Box(turf, 56.7f, .055f, z, 5.4f, .11f, length);
        }
        p.Box(concrete, 135.8f, .78f, 0, .4f, 1.56f, 144, true);
        foreach (int end in new[] { -72, 72 })
            p.Box(concrete, 38, .78f, end, 196, 1.56f, .42f, true);
        for (int z = -52; z < 70; z += 28)
        {
            p.Box(zinc, 10.7f, 3.4f, z, .18f, 6.8f, .18f, true);
            p.Beam(zinc, new Vector3(10.7f, 6.7f, z), new Vector3(8.6f, 7.45f, z), .14f, .14f);
            p.Box(steel, 8.4f, 7.4f, z, .83f, .18f, .45f);
            p.Box(ivory, 8.4f, 7.30f, z, .65f, .04f, .35f);
        }
        p.Finish("Perimeter works");
    }
    GameObject QuayCrane(Vector3 origin)
    {
        var p = new PortSection("South quay crane", origin);
        foreach (int z in new[] { -5, 5 })
        {
            foreach (int x in new[] { -5, 5 })
            {
                p.Box(steel, x, .56f, z, 1.35f, 1.12f, 3.2f, true);
                p.Beam(brick, new Vector3(x, 1, z), new Vector3(x * .82f, 13, z), .75f, .68f);
                p.Collider(new Vector3(x, 4.6f, z), new Vector3(.8f, 7.2f, .72f));
            }
            p.Box(brick, 0, 12.7f, z, 10, .8f, .7f);
            p.Beam(brick, new Vector3(-4.9f, 5, z), new Vector3(4.1f, 12.6f, z), .34f, .34f);
            p.Beam(brick, new Vector3(4.9f, 5, z), new Vector3(-4.1f, 12.6f, z), .34f, .34f);
        }
        foreach (int x in new[] { -5, 5 })
        {
            p.Box(brick, x, 5.2f, 0, .65f, .75f, 10.7f);
            p.Box(brick, x * .82f, 12.8f, 0, .82f, .85f, 11);
            p.Beam(brick, new Vector3(x, 5.2f, -5), new Vector3(x * .82f, 12.8f, 5), .35f, .35f);
        }
        foreach (float z in new[] { -2.2f, 2.2f })
        {
            // Cantilevered triangular lattice boom extends past the apron over water.
            p.Box(brick, -6, 15.1f, z, 38, .48f, .45f);
            p.Box(brick, -6, 16.7f, z, 38, .33f, .36f);
            for (int x = -25; x < 13; x += 2)
            {
                float a = (x + 25) % 4 == 0 ? 15.2f : 16.65f;
                p.Beam(brick, new Vector3(x, a, z), new Vector3(x + 2, 31.85f - a, z), .22f, .22f);
            }
            p.Beam(brick, new Vector3(-4.1f, 13, z), new Vector3(-4.1f, 23.6f, z), .6f, .6f);
            p.Beam(brick, new Vector3(5, 13, z), new Vector3(-4.1f, 23.6f, z), .54f, .54f);
            p.Beam(steel, new Vector3(-4.1f, 23.4f, z), new Vector3(-24.1f, 16.9f, z), .1f, .1f);
            p.Beam(steel, new Vector3(-4.1f, 23.4f, z), new Vector3(12.2f, 16.9f, z), .1f, .1f);
        }
        p.Box(brick, -4.1f, 23.6f, 0, .68f, .55f, 5);
        for (int x = -24; x <= 12; x += 6)
            p.Box(brick, x, 15.1f, 0, .35f, .35f, 4.5f);
        p.Box(ivory, 6, 17.65f, 0, 5.4f, 1.8f, 4.15f);
        p.Box(steel, 6, 18.62f, 0, 5.6f, .22f, 4.4f);
        p.Box(ivory, 4.4f, 13.65f, -3.5f, 2.6f, 2.05f, 2.35f);
        p.Box(glass, 4.4f, 14, -4.69f, 2.18f, .85f, .05f);
        p.Box(glass, 5.72f, 14, -3.5f, .05f, .85f, 1.94f);
        p.Box(steel, -15.5f, 14.85f, 0, 2.8f, .49f, 3.7f);
        foreach (float z in new[] { -1.4f, 1.4f })
            foreach (float x in new[] { -16.4f, -14.6f })
                p.Box(steel, x, 11.4f, z, .075f, 6.55f, .075f);
        p.Box(ochre, -15.5f, 8.04f, 0, 3.25f, .34f, 4.1f);
        p.Finish("Rail mounted quay crane");
        return p.root;
    }

    void FreightYard()
    {
        // Eight existing ISO boxes, grouped into short rows with access aisles.
        Vector3[] slots = {
            new(-15, 0, -20), new(-27, 0, -20), new(-27, 2.62f, -20),
            new(-15, 0, 6), new(-27, 0, 6), new(-15, 2.62f, 6),
            new(-15, 0, 32), new(-27, 0, 32)
        };
        var p = new PortSection("Cargo container", slots[0]);
        p.Box(cargo[0], 0, 1.31f, 0, 2.44f, 2.62f, 12.2f, true);
        foreach (int direction in new[] { -1, 1 })
        {
            for (int i = 0; i < 35; i++)
                p.Box(cargo[0], direction * 1.235f, 1.31f, -5.75f + i * .334f, .045f, 2.39f, .13f);
            for (int i = 0; i < 2; i++)
            {
                p.Box(cargo[0], direction * .6f, 1.31f, (i == 0 ? -1 : 1) * 6.118f, 1.12f, 2.35f, .035f);
                p.Box(zinc, direction * .65f, 1.31f, (i == 0 ? -1 : 1) * 6.16f, .055f, 2.34f, .045f);
            }
            p.Box(steel, direction * 1.19f, 2.58f, 0, .08f, .1f, 12.23f);
        }
        p.Box(ivory, .69f, 1.94f, -6.157f, .6f, .18f, .015f);
        p.Finish("Corrugated freight box");
        for (int i = 1; i < slots.Length; i++)
        {
            var box = Object.Instantiate(p.root, slots[i], Quaternion.identity);
            box.name = p.root.name;
            var renderer = box.GetComponent<MeshRenderer>();
            var mats = renderer.sharedMaterials;
            int paintedSurface = System.Array.IndexOf(mats, cargo[0]);
            mats[paintedSurface] = cargo[i % cargo.Length];
            renderer.sharedMaterials = mats;
        }
    }

    void TransitSheds()
    {
        var p = new PortSection("South transit shed", new Vector3(34, 0, -30), warehouseFloor, wall, cladding);
        p.Box(warehouseFloor, 0, .03f, 0, 28, .06f, 28, true);
        p.Box(wall, 13.85f, 3.15f, 0, .3f, 6.3f, 28, true);
        foreach (int end in new[] { -1, 1 })
        {
            p.Box(wall, 0, 3.15f, end * 13.85f, 28, 6.3f, .3f, true);
            for (int i = 0; i < 14; i++)
            {
                float h = 1.55f * (1 - Mathf.Abs((i + .5f) / 7f - 1));
                p.Box(cladding, -13 + i * 2, 6.3f + h * .5f, end * 13.85f, 2, h, .3f);
            }
            p.Box(wall, -13.85f, 2.1f, end * 12.75f, .3f, 4.2f, 2.5f, true);
            p.Box(wall, -13.85f, 2.1f, end * 4.5f, .3f, 4.2f, 4, true);
        }
        p.Box(cladding, -13.85f, 5.25f, 0, .3f, 2.1f, 28, true);
        for (int z = -9; z <= 9; z += 9)
        {
            int bay = 2 + z / 9;
            p.Box(blue, 13.66f, 4.65f, z, .06f, 1.25f, 1.9f);
            for (int stripe = 0; stripe < bay; stripe++)
                p.Box(ivory, 13.61f, 4.65f, z + (stripe - (bay - 1) * .5f) * .32f, .03f, .77f, .16f);
            p.Box(blue, 13.68f, .72f, z, .035f, 1.32f, 9);
            p.Box(ochre, 13.65f, 1.43f, z, .035f, .08f, 9);
            p.Box(steel, 13.47f, 3.1f, z + 3.7f, .42f, 6.2f, .32f, true);
            p.Beam(steel, new Vector3(13.46f, 4.7f, z + 3.7f),
                new Vector3(11.72f, 6.14f, z + 3.7f), .19f, .24f);
            p.Box(steel, 0, 6.15f, z, 27.6f, .22f, .2f);
            p.Box(zinc, 0, 5.9f, z, 3.5f, .24f, .6f);
            p.Box(ivory, 0, 5.76f, z, 3.25f, .05f, .52f);
            foreach (int side in new[] { -1, 1 })
                p.Box(ochre, -8, .067f, z + side * 2.4f, 10, .012f, .09f);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 a = new Vector3(0, 8, 0), b = new Vector3(side * 14.8f, 6.24f, 0);
            p.Beam(blue, a, b, .35f, 29.6f);
            for (int z = -14; z < 15; z += 2)
            {
                a.z = b.z = z;
                p.Beam(blue, a + Vector3.up * .17f, b + Vector3.up * .17f, .08f, .09f);
            }
        }
        foreach (int z in new[] { -9, 0, 9 })
        {
            p.Box(zinc, -14.05f, 4.15f, z, .28f, .46f, 5);
            for (int i = 0; i < 4; i++)
                p.Box(steel, -14.2f, 3.95f + i * .1f, z, .035f, .025f, 4.96f);
            foreach (int side in new[] { -1, 1 })
                p.Box(steel, -14, 2.08f, z + side * 2.5f, .25f, 4.16f, .14f, true);
            p.Box(blue, -15, 4.53f, z, 2.15f, .18f, 6);
            foreach (int side in new[] { -1, 1 })
                p.Box(ochre, -14.58f, .57f, z + side * 2.68f, .17f, 1.14f, .17f, true);
        }
        foreach (int z in new[] { -1, 1 })
        {
            p.Box(steel, 0, 4.4f, z * 14.04f, 24, 1.42f, .12f);
            for (int i = 0; i < 12; i++)
                p.Box(glass, -11 + i * 2, 4.4f, z * 14.12f, 1.87f, 1.25f, .07f);
        }
        p.Finish("Transit shed");
        var north = Object.Instantiate(p.root, new Vector3(34, 0, 29), Quaternion.identity);
        north.name = "North transit shed";
        Stencil("01   TRANSIT SHED", new Vector3(34, 2.8f, -44.2f), 0, 6.4f, .8f);
        Stencil("02   TRANSIT SHED", new Vector3(34, 2.8f, 14.8f), 1, 6.4f, .8f);
    }

    void Gatehouse()
    {
        var p = new PortSection("North gate checkpoint", new Vector3(2, 0, 59));
        p.Box(ivory, 9.7f, 1.6f, 0, 4.6f, 3.2f, 6.4f, true);
        p.Box(blue, 9.7f, 3.27f, 0, 5.4f, .28f, 7.2f);
        p.Box(glass, 9.7f, 1.95f, -3.24f, 3.7f, 1.05f, .12f);
        p.Box(glass, 7.35f, 1.95f, 0, .12f, 1.05f, 5.4f);
        p.Box(steel, 9.7f, 1.95f, -3.31f, .12f, 1.05f, .04f);
        foreach (float side in new[] { -5f, 5f })
        {
            p.Box(zinc, side, 2.7f, 0, .27f, 5.4f, .29f, true);
            p.Box(ochre, side, .43f, 0, .65f, .86f, .67f, true);
        }
        p.Box(steel, 0, 4.88f, 0, 10.55f, 1.55f, .35f);
        p.Box(ivory, 0, 4.15f, -.18f, 10.5f, .055f, .025f);
        p.Box(ivory, 0, .047f, -.7f, 8, .02f, .34f);
        p.Finish("Gate checkpoint");
        Stencil("出港   /   EXIT", new Vector3(2, 4.91f, 58.79f), 2, 8.5f, 1.1f);
        var entry = new PortSection("Road direction sign", new Vector3(-6, 0, -32));
        entry.Box(zinc, 0, 1.45f, .14f, .14f, 2.9f, .14f, true);
        entry.Box(steel, 0, 2.65f, 0, 3.05f, 1.02f, .14f, true);
        entry.Finish("Road direction sign");
        Stencil("↑   出港  EXIT", new Vector3(-6, 2.66f, -32.09f), 3, 3, .8f);
    }

    static void Stencil(string label, Vector3 position, int atlasRow, float width, float height)
    {
        var plaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plaque.name = label;
        Object.DestroyImmediate(plaque.GetComponent<Collider>());
        plaque.transform.position = position;
        plaque.transform.localScale = new Vector3(width, height, 1);
        var material = Paint("Terminal sign " + atlasRow, "FFFFFF");
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Port/Terminal signs.png");
        material.mainTextureScale = new Vector2(1, .25f);
        material.mainTextureOffset = new Vector2(0, (3 - atlasRow) * .25f);
        var renderer = plaque.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
    void Loot()
    {
        PlaceStorageCrates();
        PrototypeBuilder.PlaceSupplyCrates(new Vector3(-7, .45f, -35.5f), new Vector3(-4.7f, .297f, -35.5f), crate =>
        {
            if (crate.name == "WeaponCrate")
                ConfigureSupply(crate, crate.name, crate.displayName, false, "weapon_m4a1", "weapon_akmn",
                    "weapon_mcx_spear", "weapon_sidearm", "weapon_knife");
            else crate.randomizeLoot = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(crate);
        });
        PlaceFallenPatrol();
    }

    internal static void PlaceStorageCrates()
    {
        Vector3[] positions = {
            new(-10, 0, -32), new(-25, 0, -7), new(16, 0, -12),
            new(-31, 0, 13), new(17, 0, 38), new(-9, 0, 49)
        };
        string[] models = { "HarborChest", "TransitCrate", "FieldBox" };
        for (int i = 0; i < positions.Length; i++)
        {
            var crate = StorageCrate("Loot crate " + (i + 1), models[i % models.Length], positions[i], 1.1f);
            crate.group = i;
            crate.randomizeLoot = true;
            crate.displayName = "旧港物资箱 " + (i + 1).ToString("00");
        }

        ConfigureSupply(StorageCrate("Wearable supply crate", "EquipmentCase", new Vector3(-9.5f, 0, -35.5f), 1.45f), "Wearable supply crate", "穿戴装备箱", false,
            new[] {
                "chest_canvas", "bag_sling", "armor_duty",
                "chest_patrol", "bag_hiking", "chest_modular",
                "armor_patrol", "bag_expedition", "armor_heavy"
            });
        ConfigureSupply(StorageCrate("Harbor provisions", "HarborChest", new Vector3(-12f, 0, -35.5f), 1.25f), "Harbor provisions", "码头补给箱", false,
            new[] {
                "usb", "mouse", "beans", "bread", "juice", "soda", "mess_tin", "dog_tag",
                "wrench", "hex_nut", "tape", "gauze", "toothbrush", "pencil", "bearing",
                "gear", "seeds", "trowel", "cards", "ring", "pearl"
            });
        ConfigureSupply(StorageCrate("Sealed harbor archive", "ArchiveCase", new Vector3(-10.5f, 0, 49), 1.15f), "Sealed harbor archive", "港务封存箱", true,
            new[] { "medal", "sealed_chip", "archive_seal" });
    }

    void PlaceFallenPatrol()
    {
        var body = new PortSection("Fallen harbor patrol", new Vector3(-5.4f, .045f, -32.8f));
        void Oval(Material material, Vector3 center, Vector3 size)
            => body.Shape(material, PrimitiveType.Sphere, center, size, Quaternion.identity);
        void Limb(Material material, Vector3 start, Vector3 end, float diameter)
            => body.Shape(material, PrimitiveType.Sphere, (start + end) * .5f,
                new Vector3(diameter, Vector3.Distance(start, end) + diameter * .65f, diameter),
                Quaternion.FromToRotation(Vector3.up, end - start));

        // Face up, one arm across the vest and one knee turned out.
        Oval(leaf, new Vector3(0, .15f, .14f), new Vector3(.49f, .29f, .64f));
        Oval(seal, new Vector3(0, .15f, -.14f), new Vector3(.39f, .24f, .31f));
        body.Box(seal, 0, .24f, .17f, .37f, .14f, .38f);
        body.Box(bark, 0, .315f, .20f, .32f, .045f, .26f);
        foreach (float x in new[] { -.15f, .15f })
        {
            body.Beam(bark, new Vector3(x, .26f, .40f), new Vector3(x, .325f, .23f), .055f, .035f);
            body.Box(steel, x, .32f, .30f, .06f, .034f, .045f);
        }
        foreach (float x in new[] { -.11f, 0, .11f })
        {
            body.Box(leaf, x, .337f, .09f, .092f, .075f, .15f);
            body.Box(bark, x, .377f, .12f, .095f, .014f, .06f);
        }
        body.Box(bark, 0, .245f, -.105f, .36f, .045f, .07f);
        body.Box(zinc, 0, .271f, -.105f, .064f, .018f, .055f);
        Oval(seal, new Vector3(0, .17f, .52f), new Vector3(.205f, .23f, .26f));
        Oval(leaf, new Vector3(0, .18f, .632f), new Vector3(.28f, .27f, .23f));
        body.Box(bark, 0, .283f, .52f, .145f, .024f, .07f);
        foreach (float x in new[] { -.052f, .052f })
            Oval(glass, new Vector3(x, .296f, .534f), new Vector3(.085f, .035f, .054f));
        body.Box(leaf, 0, .297f, .588f, .24f, .035f, .073f);
        body.Box(seal, -.13f, .19f, .565f, .038f, .11f, .083f);

        var leftElbow = new Vector3(-.40f, .12f, .04f);
        var rightElbow = new Vector3(.40f, .12f, .14f);
        var leftHand = new Vector3(-.35f, .075f, -.22f);
        var rightHand = new Vector3(.14f, .36f, .23f);
        Limb(leaf, new Vector3(-.20f, .19f, .31f), leftElbow, .14f);
        Limb(leaf, new Vector3(.20f, .19f, .31f), rightElbow, .14f);
        Limb(leaf, leftElbow, leftHand, .12f);
        Limb(leaf, rightElbow, rightHand, .12f);
        Oval(seal, leftHand, new Vector3(.10f, .09f, .14f));
        Oval(seal, rightHand, new Vector3(.14f, .09f, .10f));

        var leftKnee = new Vector3(-.32f, .15f, -.51f);
        var rightKnee = new Vector3(.13f, .12f, -.56f);
        var leftBoot = new Vector3(-.22f, .12f, -.88f);
        var rightBoot = new Vector3(.18f, .12f, -.96f);
        Limb(leaf, new Vector3(-.12f, .15f, -.14f), leftKnee, .21f);
        Limb(leaf, new Vector3(.12f, .15f, -.14f), rightKnee, .21f);
        Limb(leaf, leftKnee, leftBoot, .16f);
        Limb(leaf, rightKnee, rightBoot, .16f);
        foreach (var knee in new[] { leftKnee, rightKnee })
            Oval(steel, knee + new Vector3(0, .068f, 0), new Vector3(.16f, .095f, .19f));
        void Boot(Vector3 ankle, float turn)
        {
            var rot = Quaternion.Euler(0, turn, -18);
            body.Shape(seal, PrimitiveType.Cube, ankle, new Vector3(.14f, .18f, .18f), rot);
            body.Shape(seal, PrimitiveType.Sphere, ankle + rot * new Vector3(0, .075f, -.07f),
                new Vector3(.16f, .24f, .14f), rot);
            body.Shape(steel, PrimitiveType.Cube, ankle + rot * new Vector3(0, .055f, -.12f),
                new Vector3(.15f, .27f, .035f), rot);
        }
        Boot(leftBoot, -20f);
        Boot(rightBoot, 15f);

        body.Collider(new Vector3(0, .18f, .11f), new Vector3(.87f, .36f, .73f));
        body.Collider(new Vector3(0, .14f, .56f), new Vector3(.28f, .28f, .36f));
        body.Collider(new Vector3(-.06f, .12f, -.62f), new Vector3(.68f, .24f, .90f));
        body.Finish("Fallen harbor patrol");
        body.root.transform.rotation = Quaternion.Euler(0, -28, 0);
        var patrol = body.root.AddComponent<LootContainer>();
        ConfigureSupply(patrol, body.root.name, "阵亡港区巡逻兵", false,
            "dog_tag", "bandage", "mess_tin", "chest_canvas");
        patrol.randomizeLoot = false;
        var config = new SerializedObject(patrol);
        config.FindProperty("humanoid").boolValue = true;
        config.ApplyModifiedPropertiesWithoutUndo();
    }

    static LootContainer StorageCrate(string name, string modelName, Vector3 basePosition, float width)
    {
        var root = new GameObject(name);
        var bounds = PlaceCargoModel(root.transform, modelName, Vector3.zero, width);
        PortContainerLids.Bind(root);
        var collider = root.AddComponent<BoxCollider>();
        collider.size = bounds.size;
        collider.center = bounds.center;
        root.transform.position = basePosition;
        return root.AddComponent<LootContainer>();
    }

    // Fit the authored model to a horizontal span and rest its base on the requested point.
    internal static Bounds PlaceCargoModel(Transform parent, string modelName, Vector3 localBase, float width, float yaw = 0f)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Port/Containers/" + modelName + ".glb");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation;
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float scale = width / Mathf.Max(bounds.size.x, bounds.size.z);
        var baseCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.SetParent(parent, false);
        model.transform.localPosition = localBase + (model.transform.localPosition - baseCenter) * scale;
        model.transform.localScale *= scale;
        Vector3 size = bounds.size * scale;
        return new Bounds(localBase + Vector3.up * (size.y * .5f), size);
    }

    static void ConfigureSupply(LootContainer supply, string objectName, string label,
        bool allowsRestrictedLoot, params string[] ids)
    {
        supply.name = objectName;
        supply.randomizeLoot = true;
        supply.displayName = label;
        supply.group = 5;
        var supplyConfig = new SerializedObject(supply);
        supplyConfig.FindProperty("allowsRestrictedLoot").boolValue = allowsRestrictedLoot;
        var contents = supplyConfig.FindProperty("itemIds");
        contents.arraySize = ids.Length;
        for (int i = 0; i < ids.Length; i++)
            contents.GetArrayElementAtIndex(i).stringValue = ids[i];
        supplyConfig.ApplyModifiedPropertiesWithoutUndo();
    }
}
