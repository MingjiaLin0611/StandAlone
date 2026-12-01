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
        rack.Box(freightTimber, 0, .80f, 0, 1.35f, .09f, .75f, true);
        foreach (float x in new[] { -.58f, .58f })
            foreach (float z in new[] { -.30f, .30f })
                rack.Box(steel, x, .38f, z, .075f, .76f, .075f, true);
        var toolbox = PlaceCargoModel(rack.root.transform, "Toolbox", Vector3.up * .845f, .92f, 90f);
        rack.Collider(toolbox.center, toolbox.size);
        rack.Finish("Repair bench");
        ConfigureSupply(rack.root.AddComponent<LootContainer>(), "Parts rack", "维修工具箱", false,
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
        var pallet = PlaceCargoModel(crate.root.transform, "MaterialPallet", Vector3.zero, 1.8f);
        crate.Collider(pallet.center, pallet.size);
        float deck = pallet.size.y;
        for (int layer = 0; layer < 4; layer++)
            for (int board = 0; board < 5; board++)
                crate.Box(freightTimber, 0, deck + .06f + layer * .12f, (board - 2) * .225f, 1.72f, .115f, .215f);
        crate.Collider(Vector3.up * (deck + .24f), new Vector3(1.72f, .48f, 1.12f));
        foreach (float x in new[] { -.54f, .54f })
        {
            crate.Box(steel, x, deck + .483f, 0, .042f, .012f, 1.124f);
            foreach (float z in new[] { -.562f, .562f })
                crate.Box(steel, x, deck + .24f, z, .042f, .48f, .012f);
        }
        crate.Finish("Banded construction boards");
        ConfigureSupply(crate.root.AddComponent<LootContainer>(), "Slatted crate", "建材托盘", false,
            "hex_nut", "cable", "bearing");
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
        PortContainerLids.Bind(equipment, "lid");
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
