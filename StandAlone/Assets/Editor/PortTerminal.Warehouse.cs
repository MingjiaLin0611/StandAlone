using UnityEditor;
using UnityEngine;
using Nightfall;

internal sealed partial class PortTerminal
{
    void WarehouseCargo()
    {
        PartsRacks();
        DrumPallets();
        SlattedCrates();
        CableReels();
        PalletTrucks();
        SurveyCases();
    }

    void PartsRacks()
    {
        var rack = new PortSection("Parts rack", new Vector3(37, .06f, -37));
        foreach (float x in new[] { -.78f, .78f })
            foreach (float z in new[] { -2.85f, 0, 2.85f })
            {
                rack.Box(blue, x, 1.78f, z, .12f, 3.56f, .12f, true);
                rack.Box(ochre, x, .25f, z, .19f, .5f, .19f);
            }
        foreach (float y in new[] { .35f, 1.65f, 3.05f })
        {
            rack.Box(zinc, 0, y, 0, 1.65f, .12f, 5.85f, true);
            foreach (float x in new[] { -.8f, .8f })
                rack.Box(ochre, x, y, 0, .1f, .18f, 5.85f);
            foreach (float z in new[] { -1.95f, -.75f, 1.55f })
            {
                rack.Box(freightTimber, .12f, y + .38f, z, 1.1f, .64f, .95f, true);
                rack.Box(ivory, -.44f, y + .43f, z, .02f, .19f, .35f);
            }
        }
        rack.Finish("Warehouse parts shelving");
        ConfigureSupply(rack.root.AddComponent<LootContainer>(), "Parts rack", "维修备件架", false,
            "wrench", "bearing", "gear", "hex_nut");
        CopyCargo(rack.root, 43, .06f, -25);
        CopyCargo(rack.root, 36, .06f, 22);
        CopyCargo(rack.root, 43, .06f, 35);
    }

    void DrumPallets()
    {
        var drums = new PortSection("Drum pallet", new Vector3(29, .06f, -20));
        Pallet(drums);
        foreach (float x in new[] { -.43f, .43f })
        {
            var finish = x < 0 ? brick : blue;
            Cylinder(drums, finish, x, .71f, 0, .78f, 1.02f);
            foreach (float y in new[] { .22f, .52f, .93f, 1.22f })
                Cylinder(drums, steel, x, y, 0, .8f, .035f);
            Cylinder(drums, zinc, x + .19f, 1.24f, .1f, .1f, .035f);
            drums.Box(ivory, x, .72f, -.384f, .25f, .17f, .016f);
            drums.Collider(new Vector3(x, .72f, 0), new Vector3(.72f, 1.02f, .72f));
        }
        drums.Finish("Fuel drums on skids");
        ConfigureSupply(drums.root.AddComponent<LootContainer>(), "Drum pallet", "油料托盘", false, "tape", "wrench");
        CopyCargo(drums.root, 45, .06f, 20);
        CopyCargo(drums.root, -30.4f, 0, -17);
        CopyCargo(drums.root, 15, 0, 45);
    }

    void SlattedCrates()
    {
        var crate = new PortSection("Slatted crate", new Vector3(30, .06f, 37));
        Pallet(crate);
        crate.Box(freightTimber, 0, .79f, 0, 1.84f, 1.18f, 1.16f, true);
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 6; i++)
                crate.Box(freightTimber, -.775f + i * .31f, .79f, side * .6f, .28f, 1.17f, .05f);
            crate.Beam(freightTimber, new Vector3(-.85f, .27f, side * .64f),
                new Vector3(.85f, 1.29f, side * .64f), .13f, .065f);
            crate.Box(zinc, side * .75f, 1.39f, 0, .06f, .035f, 1.25f);
        }
        crate.Finish("Braced timber cargo");
        ConfigureSupply(crate.root.AddComponent<LootContainer>(), "Slatted crate", "转运板条箱", false,
            "beans", "juice", "mess_tin", "gauze");
        CopyCargo(crate.root, 39, .06f, -20);
        CopyCargo(crate.root, -20, 0, 12);
        CopyCargo(crate.root, 15, 0, -45);
    }

    void CableReels()
    {
        var reel = new PortSection("Quayside cable reel", new Vector3(-38, 0, 14));
        var axle = Quaternion.Euler(0, 0, 90);
        foreach (int side in new[] { -1, 1 })
        {
            reel.Box(freightTimber, 0, .12f, side * .47f, 1.85f, .24f, .23f, true);
            reel.Shape(freightTimber, PrimitiveType.Cylinder, new Vector3(side * .7f, 1, 0),
                new Vector3(1.95f, .08f, 1.95f), axle);
            reel.Shape(steel, PrimitiveType.Cylinder, new Vector3(side * .79f, 1, 0),
                new Vector3(.35f, .035f, .35f), axle);
        }
        for (int i = 0; i < 13; i++)
            reel.Shape(seal, PrimitiveType.Cylinder, new Vector3((i - 6) * .1f, 1, 0),
                new Vector3(1.55f, .048f, 1.55f), axle);
        reel.Collider(new Vector3(0, .97f, 0), new Vector3(1.58f, 1.7f, 1.6f));
        reel.Finish("Wound dock cable");
        CopyCargo(reel.root, 45, .06f, -32);
        CopyCargo(reel.root, -38, 0, 36);
    }

    void PalletTrucks()
    {
        var jack = new PortSection("Pallet truck", new Vector3(32, .06f, -25));
        var axle = Quaternion.Euler(0, 0, 90);
        foreach (float x in new[] { -.31f, .31f })
        {
            jack.Box(ochre, x, .16f, .48f, .2f, .12f, 1.35f, true);
            jack.Shape(seal, PrimitiveType.Cylinder, new Vector3(x, .085f, 1),
                new Vector3(.17f, .09f, .17f), axle);
        }
        jack.Box(ochre, 0, .29f, -.25f, .87f, .38f, .42f, true);
        jack.Shape(seal, PrimitiveType.Cylinder, new Vector3(0, .13f, -.35f),
            new Vector3(.26f, .11f, .26f), axle);
        jack.Beam(steel, new Vector3(0, .4f, -.3f), new Vector3(0, 1.16f, -.68f), .065f, .065f);
        jack.Box(seal, 0, 1.18f, -.68f, .46f, .09f, .09f);
        jack.Finish("Manual pallet truck");
        CopyCargo(jack.root, 24, .06f, 25);
    }

    void SurveyCases()
    {
        var equipment = new GameObject("Survey case");
        equipment.transform.position = new Vector3(44, .06f, -39);
        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Port/crate-wide.fbx"), equipment.transform);
        var palette = Paint("Survey case palette", "FFFFFF");
        palette.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Weapon/Textures/colormap.png");
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            renderer.sharedMaterial = palette;
            bounds.Encapsulate(renderer.bounds);
        }
        float scale = 1.8f / Mathf.Max(bounds.size.x, bounds.size.z);
        var baseCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position += (equipment.transform.position - baseCenter) * scale;
        model.transform.localScale *= scale;
        var collider = equipment.AddComponent<BoxCollider>();
        collider.size = bounds.size * scale;
        collider.center = Vector3.up * (collider.size.y * .5f);
        ConfigureSupply(equipment.AddComponent<LootContainer>(), "Survey case", "港务测绘器材箱", false, "usb", "pencil", "tape");
        CopyCargo(equipment, 29, .06f, 20);
    }

    void Pallet(PortSection section)
    {
        foreach (float x in new[] { -.79f, 0, .79f })
            section.Box(freightTimber, x, .065f, 0, .16f, .13f, 1.4f);
        for (int i = 0; i < 6; i++)
            section.Box(freightTimber, 0, .165f, -.6f + .24f * i, 2, .07f, .2f);
        section.Collider(new Vector3(0, .1f, 0), new Vector3(2, .2f, 1.4f));
    }

    static void Cylinder(PortSection section, Material material, float x, float y, float z, float diameter, float height)
    {
        section.Shape(material, PrimitiveType.Cylinder, new Vector3(x, y, z),
            new Vector3(diameter, height * .5f, diameter), Quaternion.identity);
    }

    static void CopyCargo(GameObject template, float x, float y, float z)
    {
        var copy = Object.Instantiate(template, new Vector3(x, y, z), Quaternion.identity);
        copy.name = template.name;
        if (copy.TryGetComponent<LootContainer>(out var supply))
            Object.DestroyImmediate(supply);
    }
}
