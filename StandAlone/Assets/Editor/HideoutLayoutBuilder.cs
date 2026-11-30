using System;
using System.Collections.Generic;
using System.IO;
using Nightfall;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Single open hall with four perimeter zones. All dimensions are in metres.
internal sealed class HideoutLayoutBuilder
{
    const string Folder = "Assets/Generated/Hideout";
    const float WallHeight = 3.1f;
    readonly Material floor, wall, damp, steel, zinc, chalk;
    readonly Material storageFloor, restFloor, workFloor;
    readonly PortSection slab, shell;
    readonly List<Renderer> cutaway = new();

    public HideoutLayoutBuilder()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Generated", "Hideout");
        floor = Surface("Basement screed", "Quayside concrete", new Color(.74f, .73f, .68f), .28f);
        wall = Surface("Basement plaster", "Painted warehouse concrete", new Color(.82f, .80f, .72f), .14f);
        damp = Surface("Damp masonry", "Painted warehouse concrete", new Color(.46f, .50f, .46f), .24f);
        steel = PortMaterial("Graphite steel");
        zinc = PortMaterial("Galvanized steel");
        chalk = PortMaterial("Chalk white");
        storageFloor = Surface("Storage bay finish", "Warehouse floor finish", new Color(.54f, .69f, .64f), .18f);
        restFloor = Surface("Rest area floorboards", "Freight timber", new Color(.77f, .71f, .62f), .13f);
        workFloor = Surface("Workshop floor finish", "Warehouse floor finish", new Color(.68f, .73f, .79f), .20f);
        slab = new PortSection("Hall floor and perimeter curb", Vector3.zero, floor, damp, storageFloor, restFloor, workFloor);
        shell = new PortSection("Upper walls, ceiling and services", Vector3.zero, wall, damp);
    }

    static Material PortMaterial(string name)
    {
        var path = PortSection.Folder + "/" + name + ".mat";
        var source = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!source) throw new FileNotFoundException("Missing hideout source material", path);
        return source;
    }

    static Material Surface(string name, string source, Color tint, float smoothness,
        Texture2D albedo = null, float tiling = 1f, Color? emission = null)
    {
        var path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(PortMaterial(source));
            AssetDatabase.CreateAsset(material, path);
        }
        material.CopyPropertiesFromMaterial(PortMaterial(source));
        material.color = tint;
        material.SetFloat("_Smoothness", smoothness);
        if (albedo)
        {
            material.mainTexture = albedo;
            material.mainTextureScale = Vector2.one * tiling;
        }
        if (emission.HasValue)
        {
            material.SetColor("_EmissionColor", emission.Value);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        BaseShaderGUI.SetMaterialKeywords(material, LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(material);
        return material;
    }

    public Renderer[] Build()
    {
        ZoneFinishes();
        Wall(0, -6.5f, 14.2f, .2f);
        Wall(0, 6.5f, 14.2f, .2f);
        Wall(-7, 0, .2f, 13);
        Wall(7, 0, .2f, 13);

        shell.Box(wall, 0, WallHeight + .08f, 0, 14.2f, .16f, 13.2f, true);

        EntranceAndServices();
        slab.Finish("Basement slab", Folder);
        shell.Finish("Basement shell", Folder);
        Facilities();
        LightBasement();
        cutaway.Add(shell.root.GetComponent<Renderer>());
        return cutaway.ToArray();
    }

    void Wall(float x, float z, float width, float depth)
    {
        const float curb = .24f;
        slab.Box(damp, x, curb * .5f, z, width, curb, depth);
        shell.Box(wall, x, (curb + WallHeight) * .5f, z, width, WallHeight - curb, depth);
        shell.Collider(new Vector3(x, WallHeight * .5f, z), new Vector3(width, WallHeight, depth));
    }

    void ZoneFinishes()
    {
        // Adjacent flush floor finishes share a single continuous walkable collider.
        slab.Collider(new Vector3(0, -.15f, 0), new Vector3(14.2f, .3f, 13.2f));
        slab.Box(storageFloor, -4.5f, -.15f, -2.55f, 5.2f, .3f, 8.1f);
        slab.Box(restFloor, 4.5f, -.15f, -2.55f, 5.2f, .3f, 8.1f);
        slab.Box(floor, 0, -.15f, -2.55f, 3.8f, .3f, 8.1f);
        slab.Box(floor, 0, -.15f, 2.15f, 14.2f, .3f, 1.3f);
        slab.Box(workFloor, 0, -.15f, 4.7f, 14.2f, .3f, 3.8f);

        var paint = PortMaterial("Freight ochre");
        // Continuous ochre edge paint marks bays, white broken lines reserve furniture.
        slab.Box(paint, -1.98f, .002f, -2.55f, .09f, .003f, 7.85f);
        slab.Box(paint, -4.48f, .002f, 1.40f, 5.09f, .003f, .09f);
        slab.Box(paint, 0, .002f, 2.9f, 13.75f, .003f, .11f);
        // Recessed sill, with anti-slip ribs leading from the entry door.
        slab.Box(steel, 0, .002f, -5.53f, 2.65f, .003f, 1.74f);
        for (int rib = 0; rib < 12; rib++)
            slab.Box(zinc, 0, .005f, -6.30f + rib * .14f, 2.46f, .002f, .032f);

        Plate("Power", new Vector3(1.69f, 1.75f, -6.38f), 180);
        Plate("Storage", new Vector3(-6.88f, 1.94f, -1.55f), -90);
        Plate("Rest", new Vector3(6.88f, 1.84f, -.05f), 90);
        Plate("Workshop", new Vector3(0, 1.85f, 6.38f), 0);
    }

    void Plate(string zone, Vector3 position, float yaw)
    {
        string path = $"Assets/Art/Hideout/{zone} plate.png";
        var graphic = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!graphic) throw new FileNotFoundException("Missing hideout zone plate", path);
        var material = Surface(zone + " plate", "Chalk white", Color.white, .18f, albedo: graphic);
        shell.Shape(material, PrimitiveType.Quad, position,
            new Vector3(1.72f, .43f, 1f), Quaternion.Euler(0, yaw, 0));
    }

    void EntranceAndServices()
    {
        // Sealed outer access door at the spawn. A pair of pipes is clamped
        // to the west perimeter above the storage bays.
        shell.Box(steel, 0, 1.09f, -6.37f, 1.32f, 2.18f, .10f);
        shell.Box(zinc, -.43f, 1.02f, -6.27f, .17f, .04f, .08f);
        foreach (float y in new[] { 2.68f, 2.87f })
        {
            shell.Shape(steel, PrimitiveType.Cylinder, new Vector3(-6.75f, y, 0),
                new Vector3(.10f, 6.4f, .10f), Quaternion.Euler(90, 0, 0));
            for (int z = -6; z <= 6; z += 2)
            {
                shell.Box(steel, -6.83f, y, z, .16f, .051f, .05f);
                shell.Shape(zinc, PrimitiveType.Cylinder, new Vector3(-6.75f, y, z),
                    new Vector3(.12f, .025f, .12f), Quaternion.Euler(90, 0, 0));
            }
        }
    }

    static Transform Group(string name, Transform parent = null)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        return node;
    }

    void Facilities()
    {
        var facilities = Group("Facilities");
        var power = Group("Power", facilities);
        var rest = Group("Rest", facilities);
        var storage = Group("Storage", facilities);
        var workshop = Group("Workshop", facilities);

        var footprint = FootprintMesh();
        const string fabricPath = "Assets/Art/Hideout/fabric_pattern_05_col_01_1k.jpg";
        var fabric = AssetDatabase.LoadAssetAtPath<Texture2D>(fabricPath);
        if (!fabric) throw new FileNotFoundException("Missing mattress fabric", fabricPath);
        Surface("Woven mattress ticking", "Chalk white", new Color(.70f, .66f, .59f),
            .07f, albedo: fabric, tiling: 1.6f);

        void Add(Transform zone, string slot, string label, float x, float z, float width, float depth,
            float yaw, int start, Action<string, int, Transform> build, int? startingAppearance = null)
        {
            var anchor = Group(slot, zone);
            anchor.localPosition = new Vector3(x, 0, z);
            anchor.localRotation = Quaternion.Euler(0, yaw, 0);
            var models = new GameObject[4];
            models[0] = MakeFootprint(anchor, width, depth, footprint);
            for (int level = 1; level <= 3; level++)
            {
                var tier = Group("Level " + level, anchor);
                build(slot, level, tier);
                models[level] = tier.gameObject;
            }
            anchor.gameObject.AddComponent<HideoutFacilityView>()
                .Configure(label, models, start, startingAppearance ?? start);
        }

        // Keep the inaugural facility level while the lighting review uses
        // the complete LED installation. Other slots show their actual level.
        Add(power, "Lighting", "照明", .85f, -4.45f, .8f, .8f, 0, 1, BuildLighting, startingAppearance: 3);
        Add(rest, "Bed", "床", 5.85f, -.05f, 1.6f, 2.35f, 0, 1, HideoutRestModels.Build);
        Add(rest, "Seating", "坐具", 5.65f, -4.9f, 2f, 1.12f, 180f, 0, HideoutRestModels.Build);
        Add(rest, "Rug", "地毯", 4.4f, -2.7f, 2f, 1.55f, 0, 0, HideoutRestModels.Build);
        Add(rest, "Table", "桌子", 2.6f, -5.35f, 1.32f, .84f, 180f, 0, HideoutRestModels.Build);
        Add(storage, "Shelving", "货架", -6.48f, .2f, 2.2f, .75f, -90f, 1, BuildStorage);
        Add(storage, "WeaponRack", "武器架", -6.3f, -2.7f, 2.25f, .8f, -90f, 0, HideoutUtilityModels.Build);
        Add(storage, "Freezer", "冷柜", -3.45f, -5.65f, 1.75f, 1f, 180f, 0, HideoutUtilityModels.Build);
        Add(workshop, "WeaponBench", "武器台", -5.1f, 5.6f, 2.55f, 1.1f, 0, 0, HideoutUtilityModels.Build);
        Add(workshop, "AssemblyBench", "制造台", -1.7f, 5.6f, 2.55f, 1.1f, 0, 0, HideoutUtilityModels.Build);
        Add(workshop, "SalvageBench", "分解台", 1.7f, 5.6f, 2.55f, 1.1f, 0, 0, HideoutUtilityModels.Build);
        Add(workshop, "ChemistryBench", "化工台", 5.1f, 5.6f, 2.55f, 1.1f, 0, 0, HideoutUtilityModels.Build);
    }

    void BuildStorage(string slot, int level, Transform parent)
    {
        if (level == 1) BuildLocker(parent);
        else HideoutUtilityModels.Build(slot, level, parent);
    }

    Mesh FootprintMesh()
    {
        var outline = new PortSection("Footprint", Vector3.zero);
        // Shared unit outline. Breaks in the chalk keep empty bays legible
        // without confusing a reservation with a physical obstruction.
        foreach (float side in new[] { -.5f, .5f })
            for (int i = 0; i < 6; i++)
            {
                float center = (i + .5f) / 6f - .5f;
                outline.Box(chalk, side, 0, center, .014f, .002f, .115f);
                outline.Box(chalk, center, 0, side, .115f, .002f, .014f);
            }
        outline.Finish("Chalk outline", Folder);
        var mesh = outline.root.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(outline.root);
        return mesh;
    }

    GameObject MakeFootprint(Transform anchor, float width, float depth, Mesh mesh)
    {
        var outline = Group("Footprint", anchor);
        outline.localPosition = Vector3.up * .008f;
        outline.localScale = new Vector3(width, 1, depth);
        outline.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = outline.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = chalk;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return outline.gameObject;
    }

    void BuildLighting(string slot, int level, Transform parent)
    {
        var fixture = new PortSection("Ceiling fixtures", Vector3.zero);
        string meshName;
        if (level == 1)
        {
            BuildPendant(fixture, parent);
            meshName = "Entrance pendant";
        }
        else if (level == 2)
        {
            BuildCagedFixture(fixture, parent);
            meshName = "Caged utility light";
        }
        else
        {
            BuildLedRows(fixture, parent);
            meshName = "Hall LED battens";
        }
        fixture.Finish(meshName, Folder);
        fixture.root.transform.SetParent(parent, false);
        // The overhead model cuts away with the roof. Light objects remain
        // siblings so the overview has the same illumination as the floor.
        cutaway.Add(fixture.root.GetComponent<Renderer>());
    }

    void BuildPendant(PortSection model, Transform parent)
    {
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 3.08f, 0),
            new Vector3(.19f, .03f, .19f), Quaternion.identity);
        model.Shape(zinc, PrimitiveType.Cylinder, new Vector3(0, 2.86f, 0),
            new Vector3(.035f, .20f, .035f), Quaternion.identity);
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.59f, 0),
            new Vector3(.10f, .10f, .10f), Quaternion.identity);
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.49f, 0),
            new Vector3(.39f, .025f, .39f), Quaternion.identity);
        var bulb = Surface("Filament glass", "Chalk white", new Color(1f, .86f, .60f), .3f,
            emission: new Color(2f, 1.2f, .46f));
        model.Shape(bulb, PrimitiveType.Sphere, new Vector3(0, 2.405f, 0),
            new Vector3(.13f, .19f, .13f), Quaternion.identity);
        FixtureLight(parent, "Incandescent pool", new Vector3(0, 2.25f, 0), 2.3f, 7.4f, 2900f, LightType.Point);
    }

    void BuildCagedFixture(PortSection model, Transform parent)
    {
        var lens = Surface("Frosted utility lens", "Chalk white", new Color(1f, .91f, .70f), .27f,
            emission: new Color(1.7f, 1.44f, 1.1f));
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.98f, 0),
            new Vector3(.42f, .12f, .42f), Quaternion.identity);
        model.Shape(lens, PrimitiveType.Capsule, new Vector3(0, 2.70f, 0),
            new Vector3(.25f, .20f, .25f), Quaternion.identity);
        for (int bar = 0; bar < 8; bar++)
        {
            var radial = Quaternion.Euler(0, 45f * bar, 0) * Vector3.forward * .166f;
            model.Beam(zinc, radial + Vector3.up * 2.89f, radial + Vector3.up * 2.56f, .021f, .021f);
            model.Beam(zinc, radial + Vector3.up * 2.56f, radial * .38f + Vector3.up * 2.47f, .021f, .021f);
        }
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.46f, 0),
            new Vector3(.15f, .014f, .15f), Quaternion.identity);
        FixtureLight(parent, "Utility pool", new Vector3(0, 2.42f, 0), 3.3f, 9f, 3400f, LightType.Point);
    }

    void BuildLedRows(PortSection model, Transform parent)
    {
        var housing = Surface("LED powder coat", "Galvanized steel", new Color(.84f, .84f, .84f), .25f);
        var diffuser = Surface("LED polycarbonate", "Chalk white", Color.white, .18f,
            emission: new Color(2f, 2f, 2f));
        // Fixtures are fixed to the hall ceiling. Mesh and light coordinates
        // are relative to the entrance facility for the level switch.
        foreach (float worldX in new[] { -3.5f, 3.5f })
            foreach (float worldZ in new[] { -4.05f, 0f, 4.05f })
            {
                var center = parent.InverseTransformPoint(new Vector3(worldX, 3.03f, worldZ));
                model.Box(housing, center.x, center.y, center.z, 1.72f, .14f, .25f);
                model.Box(diffuser, center.x, center.y - .08f, center.z, 1.59f, .043f, .198f);
                foreach (float end in new[] { -.835f, .835f })
                    model.Box(zinc, center.x + end, center.y - .025f, center.z, .067f, .105f, .256f);
                var beam = FixtureLight(parent, "5500 K downlight", center + Vector3.down * .16f,
                    6.4f, 9.5f, 5500f, LightType.Spot);
                beam.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                beam.spotAngle = 134f;
                beam.innerSpotAngle = 100f;
            }
    }

    static Light FixtureLight(Transform parent, string name, Vector3 localPosition, float intensity,
        float range, float temperature, LightType type)
    {
        var socket = Group(name, parent);
        socket.localPosition = localPosition;
        var light = socket.gameObject.AddComponent<Light>();
        light.type = type;
        light.useColorTemperature = true;
        light.colorTemperature = temperature;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    void BuildLocker(Transform parent)
    {
        var cabinet = new PortSection("Salvaged cabinet", Vector3.zero);
        var enamel = PortMaterial("Freight jade");
        cabinet.Box(steel, 0, .9f, 0, 1.38f, 1.8f, .66f, true);
        foreach (float x in new[] { -.335f, .335f })
        {
            cabinet.Box(enamel, x, .92f, -.35f, .64f, 1.66f, .04f);
            for (int i = 0; i < 3; i++)
                cabinet.Box(steel, x, 1.55f - i * .06f, -.377f, .39f, .025f, .025f);
            cabinet.Box(zinc, x * .42f, .96f, -.398f, .035f, .17f, .06f);
        }
        cabinet.Finish("Salvaged cabinet", Folder);
        cabinet.root.transform.SetParent(parent, false);
    }

    static void LightBasement()
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.41f, .42f, .43f);
        // Reflected room light keeps distant fittings legible at each tier.
        var fill = new GameObject("Reflected basement light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(.78f, .84f, .92f);
        fill.intensity = .42f;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(52f, -32f, 0);
    }
}
