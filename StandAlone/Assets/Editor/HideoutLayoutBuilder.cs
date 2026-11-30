using System.IO;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;

// The service corridor runs north from the power entrance. The side rooms open
// onto it, with the workshop spanning its far end. All dimensions are in metres.
internal sealed class HideoutLayoutBuilder
{
    const string Folder = "Assets/Generated/Hideout";
    const float WallHeight = 3.1f;
    readonly Material floor, wall, damp, steel, zinc, chalk;
    readonly PortSection slab, shell;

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
        slab = new PortSection("Foundation and low walls", Vector3.zero, floor, damp);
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

    public Renderer Build()
    {
        slab.Box(floor, 0, -.15f, 0, 14.2f, .3f, 13.2f, true);
        Wall(0, -6.5f, 14.2f, .2f);
        Wall(0, 6.5f, 14.2f, .2f);
        Wall(-7, 0, .2f, 13);
        Wall(7, 0, .2f, 13);

        // Two-metre side doorways centred at z = -2.
        foreach (float x in new[] { -1.4f, 1.4f })
        {
            Wall(x, -4.75f, .2f, 3.5f);
            Wall(x, .25f, .2f, 2.5f);
            DoorHead(x, -2, .2f, 2);
        }
        Wall(-4.05f, 1.5f, 5.9f, .2f);
        Wall(4.05f, 1.5f, 5.9f, .2f);
        DoorHead(0, 1.5f, 2.2f, .2f);
        shell.Box(wall, 0, WallHeight + .08f, 0, 14.2f, .16f, 13.2f, true);

        EntranceAndServices();
        slab.Finish("Basement slab", Folder);
        shell.Finish("Basement shell", Folder);
        Facilities();
        LightBasement();
        return shell.root.GetComponent<Renderer>();
    }

    void Wall(float x, float z, float width, float depth)
    {
        const float curb = .24f;
        slab.Box(damp, x, curb * .5f, z, width, curb, depth);
        shell.Box(wall, x, (curb + WallHeight) * .5f, z, width, WallHeight - curb, depth);
        shell.Collider(new Vector3(x, WallHeight * .5f, z), new Vector3(width, WallHeight, depth));
    }

    void DoorHead(float x, float z, float width, float depth)
    {
        const float clearance = 2.35f;
        shell.Box(wall, x, (WallHeight + clearance) * .5f, z,
            width, WallHeight - clearance, depth, true);
        shell.Box(steel, x, clearance, z, width + .08f, .09f, depth + .08f);
        bool sideDoor = width < depth;
        foreach (int edge in new[] { -1, 1 })
            shell.Box(steel, x + (sideDoor ? 0 : edge * width * .5f), clearance * .5f,
                z + (sideDoor ? edge * depth * .5f : 0), sideDoor ? .25f : .08f,
                clearance, sideDoor ? .08f : .25f);
    }

    void EntranceAndServices()
    {
        // Sealed access door at the spawn and exposed supply/return pipes.
        shell.Box(steel, 0, 1.09f, -6.37f, 1.32f, 2.18f, .10f);
        shell.Box(zinc, -.43f, 1.02f, -6.27f, .17f, .04f, .08f);
        foreach (float y in new[] { 2.68f, 2.87f })
        {
            shell.Shape(steel, PrimitiveType.Cylinder, new Vector3(-1.21f, y, -2.5f),
                new Vector3(.10f, 3.93f, .10f), Quaternion.Euler(90, 0, 0));
            for (int z = -6; z <= 1; z += 2)
                shell.Shape(zinc, PrimitiveType.Cylinder, new Vector3(-1.21f, y, z),
                    new Vector3(.12f, .025f, .12f), Quaternion.Euler(90, 0, 0));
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

        var fixture = LevelOne(power, "Lighting", .85f, -4.45f);
        var bed = LevelOne(rest, "Bed", 5.85f, -.05f);
        var locker = LevelOne(storage, "Shelving", -5.85f, .63f);
        BuildLamp(fixture);
        BuildMattress(bed);
        BuildLocker(locker);

        var footprint = FootprintMesh();
        EmptySlot(rest, "Seating", 5.65f, -4.9f, 2f, 1.12f, footprint);
        EmptySlot(rest, "Rug", 4.4f, -2.7f, 2f, 1.55f, footprint);
        EmptySlot(rest, "Table", 2.6f, -5.35f, 1.32f, .84f, footprint);
        EmptySlot(storage, "WeaponRack", -6.3f, -2.7f, .8f, 2.25f, footprint);
        EmptySlot(storage, "Freezer", -3.45f, -5.65f, 1.75f, 1f, footprint);
        EmptySlot(workshop, "WeaponBench", -4.65f, 5.6f, 2.55f, 1.1f, footprint);
        EmptySlot(workshop, "AssemblyBench", 0, 5.6f, 2.55f, 1.1f, footprint);
        EmptySlot(workshop, "ChemistryBench", 4.65f, 5.6f, 2.55f, 1.1f, footprint);
    }

    static Transform Slot(Transform room, string name, float x, float z)
    {
        var slot = Group(name, room);
        slot.localPosition = new Vector3(x, 0, z);
        return slot;
    }

    static Transform LevelOne(Transform room, string name, float x, float z)
    {
        return Group("Level 1", Slot(room, name, x, z));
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

    void EmptySlot(Transform room, string name, float x, float z, float width, float depth, Mesh mesh)
    {
        var outline = Group("Footprint", Slot(room, name, x, z));
        outline.localPosition = Vector3.up * .008f;
        outline.localScale = new Vector3(width, 1, depth);
        outline.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = outline.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = chalk;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    void BuildLamp(Transform parent)
    {
        var model = new PortSection("Wall lamp", Vector3.zero);
        model.Box(steel, .43f, 2.63f, 0, .06f, .25f, .2f);
        model.Box(zinc, .21f, 2.69f, 0, .41f, .04f, .05f);
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.59f, 0),
            new Vector3(.10f, .10f, .10f), Quaternion.identity);
        model.Shape(steel, PrimitiveType.Cylinder, new Vector3(0, 2.49f, 0),
            new Vector3(.39f, .025f, .39f), Quaternion.identity);
        var bulb = Surface("Filament glass", "Chalk white", new Color(1f, .86f, .60f), .3f,
            emission: new Color(2f, 1.2f, .46f));
        model.Shape(bulb, PrimitiveType.Sphere, new Vector3(0, 2.405f, 0),
            new Vector3(.13f, .19f, .13f), Quaternion.identity);
        model.Finish("Old wall lamp", Folder);
        model.root.transform.SetParent(parent, false);
        var socket = Group("Incandescent pool", parent);
        socket.localPosition = new Vector3(0, 2.25f, 0);
        var light = socket.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, .75f, .45f);
        light.range = 7.4f;
        light.intensity = 2.3f;
        light.shadows = LightShadows.Soft;
    }

    void BuildMattress(Transform parent)
    {
        const string fabricPath = "Assets/Art/Hideout/fabric_pattern_05_col_01_1k.jpg";
        var fabric = AssetDatabase.LoadAssetAtPath<Texture2D>(fabricPath);
        if (!fabric) throw new FileNotFoundException("Missing mattress fabric", fabricPath);
        var ticking = Surface("Woven mattress ticking", "Chalk white", new Color(.70f, .66f, .59f),
            .07f, albedo: fabric, tiling: 1.6f);
        var mattress = new PortSection("Floor mattress", Vector3.zero, ticking);
        var canvas = PortMaterial("Tarpaulin bottle green");
        mattress.Box(ticking, 0, .09f, 0, 1.28f, .18f, 2.12f, true);
        mattress.Box(canvas, 0, .17f, -.36f, 1.30f, .08f, 1.32f);
        mattress.Shape(chalk, PrimitiveType.Sphere, new Vector3(0, .20f, .75f),
            new Vector3(.85f, .18f, .41f), Quaternion.Euler(0, -6, 0));
        mattress.Finish("Floor mattress", Folder);
        mattress.root.transform.SetParent(parent, false);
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
        RenderSettings.ambientLight = new Color(.36f, .38f, .40f);
        // Soft cool fill keeps the far door frames legible when the overhead
        // shell is in place. The entrance bulb provides the local warm light.
        var fill = new GameObject("Reflected basement light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(.78f, .84f, .92f);
        fill.intensity = .42f;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(52f, -32f, 0);
    }
}
