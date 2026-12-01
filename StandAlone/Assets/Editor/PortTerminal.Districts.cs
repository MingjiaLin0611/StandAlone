using Nightfall;
using UnityEditor;
using UnityEngine;

internal sealed partial class PortTerminal
{
    void BuildDistricts()
    {
        EastRoads();
        PortOffices();
        LoadingApron();
        BondedWarehouse();
        FleetParking();
        SupplyDepot();
    }

    void EastRoads()
    {
        var road = new PortSection("East terminal roads", Vector3.zero, asphalt);
        road.Box(asphalt, 94, .014f, 0, 8, .028f, 122);
        foreach (int z in new[] { -56, 0, 56 })
        {
            float start = z == 0 ? 59.5f : 8.8f;
            const float end = 98;
            road.Box(asphalt, (start + end) / 2, .012f, z, end - start, .024f, 8);
            for (int x = (int)start + 4; x < 89; x += 7)
                road.Box(ochre, x, .035f, z, 3.2f, .012f, .13f);
        }
        for (int z = -47; z <= 48; z += 8)
            if (Mathf.Abs(z) > 5) road.Box(ochre, 94, .037f, z, .15f, .012f, 3.4f);
        foreach (int z in new[] { -57, 0, 55 })
        {
            const float x = 54;
            road.Box(steel, x, 1.32f, z - 4.8f, .16f, 2.64f, .16f, true);
            DistrictSign(road, 8, new Vector3(x, 2.62f, z - 4.8f), 4.5f, 90);
        }
        // A direction panel at the old service road is visible before taking the turn.
        road.Box(steel, 8.7f, 1.32f, -5.4f, .16f, 2.64f, .16f, true);
        DistrictSign(road, 5, new Vector3(8.7f, 2.62f, -5.4f), 4.5f);
        road.Finish("East terminal road markings");
    }

    void PortOffices()
    {
        var office = new PortSection("Port offices", new Vector3(78, 0, -40), wall, warehouseFloor);
        office.Box(warehouseFloor, 0, .04f, 0, 22, .08f, 16, true);
        foreach (int side in new[] { -1, 1 })
        {
            office.Box(wall, side * 10.9f, 1.82f, 0, .2f, 3.64f, 16, true);
            // Leave a four-metre entrance between the two glazed facade bays.
            float x = side * 6.5f;
            office.Box(wall, x, .54f, -7.9f, 9, 1.08f, .20f, true);
            office.Box(glass, x, 1.93f, -7.9f, 9, 1.70f, .12f, true);
            foreach (float dx in new[] { -4.46f, 0, 4.46f })
                office.Box(zinc, x + dx, 1.93f, -7.98f, .09f, 1.74f, .12f);
            office.Box(wall, x, 3.23f, -7.9f, 9, .90f, .2f, true);
            office.Box(steel, side * 2.04f, 1.48f, -7.9f, .10f, 2.96f, .23f, true);
        }
        office.Box(wall, 0, 1.82f, 7.9f, 22, 3.64f, .2f, true);
        office.Box(steel, 0, 3.67f, 0, 22.65f, .20f, 16.7f, true);
        office.Box(blue, 0, 3.22f, -8.75f, 7.8f, .16f, 2.35f);
        // Two furnished rooms open onto the same reception aisle.
        office.Box(wall, 0, 1.64f, 4.7f, .18f, 3.15f, 6.4f, true);
        office.Box(glass, 0, 1.25f, -4.1f, .11f, 2.36f, 3.8f, true);
        Furniture(office, "Kenney/desk", -7, -1, 180);
        Furniture(office, "Kenney/loungeChair", -7, -2.45f, 0);
        Furniture(office, "Kenney/desk", 7, 2, 0);
        Furniture(office, "Kenney/loungeChair", 7, 3.5f, 180);
        Furniture(office, "Kenney/bookcaseClosedDoors", -9.9f, 5.7f, 90);
        Furniture(office, "PolyHaven/PaintedWoodenCabinet", 6, 7.2f, 180);
        Furniture(office, "PolyHaven/LeatherSofa", 9.8f, -3.6f, -90);
        DistrictSign(office, 0, new Vector3(0, 3.40f, -9.92f), 5.9f);
        DistrictCrate(office, "Dispatch archive", "港务调度档案箱", "ArchiveCase", -4, .08f, 4,
            "pencil", "usb", "radio", "tape", "mouse");
        DistrictCrate(office, "Clerk supplies", "值班室用品箱", "FieldBox", 5, .08f, -3.5f,
            "pencil", "soda", "toothbrush", "gauze", "bread");
        office.Finish("Port administration building");
    }

    void LoadingApron()
    {
        var dock = new PortSection("Loading apron", new Vector3(76, 0, 19), concrete, freightTimber);
        // A bridge hoist spans two truck lanes with clearance below its trolley.
        foreach (int x in new[] { -8, 8 })
        {
            dock.Box(steel, x, .08f, 0, .22f, .16f, 17, true);
            foreach (int z in new[] { -5, 5 })
            {
                dock.Box(seal, x, .34f, z, .82f, .52f, 1.9f, true);
                dock.Box(ochre, x, 3.15f, z, .4f, 5.55f, .4f, true);
            }
            dock.Beam(ochre, new Vector3(x, .7f, -5), new Vector3(x, 5.75f, 5), .21f, .21f);
            dock.Box(ochre, x, 5.94f, 0, .56f, .52f, 12);
        }
        foreach (float z in new[] { -.8f, .8f }) dock.Box(ochre, 0, 6.4f, z, 17, .62f, .32f);
        dock.Box(steel, -2, 6.05f, 0, 1.6f, .55f, 2.22f);
        foreach (float z in new[] { -.52f, .52f }) dock.Box(steel, -2, 4.76f, z, .052f, 2.05f, .052f);
        dock.Box(ochre, -2, 3.67f, 0, 2.1f, .18f, 1.5f);
        for (int bay = 0; bay < 3; bay++)
        {
            float x = -5.9f + bay * 4.4f;
            dock.Box(ivory, x, .024f, 7.1f, 3.3f, .01f, .12f);
            foreach (float dx in new[] { -1.65f, 1.65f })
                dock.Box(ivory, x + dx, .024f, 5.3f, .12f, .01f, 3.6f);
            if (bay == 1) continue;
            dock.Box(freightTimber, x, .58f, 5.3f, 2.6f, 1.16f, 2.4f, true);
            foreach (float dx in new[] { -.85f, .85f })
                dock.Box(steel, x + dx, 1.17f, 5.3f, .09f, .03f, 2.42f);
        }
        PlaceVehicle("forklift", "Loading bay forklift", dock.root.transform, 72, 17, 30);
        DistrictSign(dock, 1, new Vector3(0, 6.42f, -1.03f), 5.8f);
        DistrictCrate(dock, "Rigging chest", "吊装工具箱", "HarborChest", -7, 0, -9.5f,
            "wrench", "gear", "hex_nut", "bearing", "tape");
        DistrictCrate(dock, "Dock spares", "装卸备件箱", "EquipmentCase", 7, 0, -8.5f,
            "bearing", "cable", "gear", "radio", "hex_nut");
        dock.Finish("Cargo bridge and transfer lanes");
    }

    void BondedWarehouse()
    {
        var store = new PortSection("Bonded warehouse", new Vector3(116, 0, 12), wall, cladding, warehouseFloor, freightTimber);
        store.Box(warehouseFloor, 0, .045f, 0, 30, .09f, 26, true);
        store.Box(wall, 0, 3, 12.88f, 30, 6, .24f, true);
        store.Box(cladding, 14.88f, 3, 0, .24f, 6, 26, true);
        foreach (int side in new[] { -1, 1 })
        {
            store.Box(cladding, -14.88f, 3, side * 8.1f, .24f, 6, 9.8f, true);
            store.Box(cladding, side * 9, 3, -12.88f, 12, 6, .24f, true);
        }
        store.Box(steel, 0, 5.04f, -12.88f, 6, 1.92f, .3f, true);
        store.Box(steel, -14.88f, 5.04f, 0, .3f, 1.92f, 6.4f, true);
        store.Box(blue, 0, 6.16f, 0, 30.8f, .32f, 26.8f, true);
        for (int z = -11; z <= 11; z += 5) store.Box(steel, 0, 5.65f, z, 29.7f, .32f, .14f);
        foreach (int x in new[] { -9, 9 })
            foreach (int z in new[] { -6, 6 }) FreightRack(store, x, z, false);
        DistrictSign(store, 2, new Vector3(0, 5.08f, -13.05f), 7.5f);
        DistrictCrate(store, "Inbound manifest", "入库单证箱", "ArchiveCase", -6, .09f, -10,
            "usb", "pencil", "mouse", "tape", "radio");
        DistrictCrate(store, "Inspection case", "查验设备箱", "EquipmentCase", 6, .09f, 10,
            "wrench", "cable", "usb", "bearing", "gear");
        store.Finish("Bonded warehouse and pallet racks");
    }

    void FleetParking()
    {
        var lot = new PortSection("Fleet parking", new Vector3(115, 0, -39), asphalt);
        lot.Box(asphalt, 0, .012f, 0, 36, .024f, 26);
        for (int bay = 0; bay <= 6; bay++)
        {
            float x = -15 + bay * 5;
            lot.Box(ivory, x, .031f, 0, .14f, .012f, 8.5f);
            if (bay == 6) continue;
            lot.Box(ivory, x + 2.5f, .031f, 4.25f, 5, .012f, .14f);
            lot.Box(ochre, x + 2.5f, .12f, 3.4f, 2.3f, .24f, .32f, true);
        }
        PlaceVehicle("yard_tractor", "Parked fleet tractor", lot.root.transform, 102.5f, -39, 180);
        PlaceVehicle("yard_tractor", "Parked service tractor", lot.root.transform, 112.5f, -39, 178);
        PlaceVehicle("forklift", "Parked forklift", lot.root.transform, 122.5f, -39, 180);
        foreach (int x in new[] { -15, 15 })
        {
            lot.Box(zinc, x, 2.75f, 8, .15f, 5.5f, .15f, true);
            lot.Box(steel, x, 5.5f, 7.4f, .82f, .18f, 1.4f);
        }
        lot.Box(steel, -13, 1.42f, -10, .16f, 2.84f, .16f, true);
        DistrictSign(lot, 3, new Vector3(-13, 2.68f, -10), 4.4f);
        DistrictCrate(lot, "Fleet tools", "车队工具箱", "FieldBox", -12, 0, -8,
            "wrench", "bearing", "hex_nut", "tape", "cable");
        DistrictCrate(lot, "Drivers provisions", "司机补给箱", "HarborChest", 11, 0, -10,
            "juice", "soda", "bread", "beans", "mess_tin");
        lot.Finish("Fleet stalls and service lights");
    }

    void SupplyDepot()
    {
        var depot = new PortSection("Supply depot", new Vector3(94, 0, 53), concrete, freightTimber);
        // The central service road separates the two stock classes.
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 10;
            depot.Box(concrete, x, .035f, 0, 10, .07f, 12, true);
            foreach (int corner in new[] { -1, 1 })
                foreach (int end in new[] { -1, 1 })
                    depot.Box(steel, x + corner * 4.7f, 2.1f, end * 5.7f, .17f, 4.2f, .17f, true);
            depot.Box(side < 0 ? cargo[0] : cargo[2], x, 4.3f, 0, 10.4f, .19f, 12.4f, true);
            FreightRack(depot, x, 1.5f, side > 0);
            DistrictSign(depot, side < 0 ? 6 : 7, new Vector3(x, 4.25f, -6.25f), 5.3f);
        }
        depot.Box(steel, -16, 1.32f, -7.9f, .16f, 2.64f, .16f, true);
        DistrictSign(depot, 4, new Vector3(-16, 2.63f, -7.9f), 4.8f);
        DistrictCrate(depot, "Maintenance stock", "维修物料箱", "TransitCrate", -10, .07f, -5,
            "wrench", "bearing", "hex_nut", "tape", "gear", "cable");
        DistrictCrate(depot, "Canteen reserve", "生活储备箱", "HarborChest", 10, .07f, -5,
            "bread", "beans", "soda", "juice", "mess_tin", "gauze");
        depot.Finish("Classified supply shelters");
    }

    void FreightRack(PortSection section, float x, float z, bool provisions)
    {
        const float w = 6.4f, d = 2.1f;
        foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
                section.Box(cargo[1], x + side * w/2, 1.94f, z + end * d/2, .14f, 3.85f, .14f);
        section.Collider(new Vector3(x, 1.94f, z), new Vector3(w + .14f, 3.85f, d + .14f));
        for (int tier = 0; tier < 2; tier++)
        {
            float y = .34f + tier * 1.68f;
            section.Box(ochre, x, y, z, w, .14f, d);
            for (int bay = 0; bay < 3; bay++)
            {
                float bx = x + (bay - 1) * 2.0f;
                if (provisions)
                {
                    section.Box(freightTimber, bx, y + .55f, z, 1.6f, .96f, 1.42f);
                    section.Box(ivory, bx, y + .61f, z - .718f, .65f, .22f, .018f);
                }
                else
                {
                    section.Box(cargo[bay], bx, y + .48f, z, 1.55f, .82f, 1.45f);
                    foreach (float delta in new[] { -.45f, .45f })
                        section.Box(steel, bx + delta, y + .90f, z, .07f, .025f, 1.47f);
                }
            }
        }
    }

    static void Furniture(PortSection room, string model, float x, float z, float yaw)
    {
        string path = "Assets/Art/Hideout/Furniture/" + model + ".glb";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) throw new System.IO.FileNotFoundException(path);
        var item = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        var renderers = item.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        var hitbox = item.AddComponent<BoxCollider>();
        hitbox.center = item.transform.InverseTransformPoint(bounds.center);
        hitbox.size = bounds.size;
        item.transform.SetParent(room.root.transform, false);
        item.transform.localPosition = new Vector3(x, .08f - bounds.min.y, z);
        item.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
    }

    void DistrictSign(PortSection section, int row, Vector3 position, float width, float yaw = 0)
    {
        var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(sign.GetComponent<Collider>());
        sign.name = "District sign";
        sign.transform.SetParent(section.root.transform, false);
        sign.transform.localPosition = position;
        sign.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        sign.transform.localScale = new Vector3(width, width / 8, 1);
        var paint = Paint("East terminal sign " + row, "FFFFFF");
        paint.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Port/East terminal signs.png");
        paint.mainTextureScale = new Vector2(1, 1f / 9);
        paint.mainTextureOffset = new Vector2(0, (8 - row) / 9f);
        var renderer = sign.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = paint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void DistrictCrate(PortSection district, string name, string label, string model,
        float x, float y, float z, params string[] items)
    {
        var crate = StorageCrate(name, model, district.root.transform.position + new Vector3(x, y, z), 1.17f);
        crate.transform.SetParent(district.root.transform, true);
        ConfigureSupply(crate, name, label, false, items);
    }
}
