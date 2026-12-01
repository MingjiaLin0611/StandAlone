using UnityEngine;

internal sealed partial class PortTerminal
{
    void CargoDetails()
    {
        var kraft = Paint("Waxed kraft wrapping", "B99C6E", .17f);
        var apron = CargoSection("Loading apron", "Crane transfer lots", new Vector3(76, 0, 24));

        // Paper discharged from the crane waits west of its rails. Banded exports
        // queue on the road side, with an empty turning aisle between the two lots.
        MarkCargoBay(apron, -11.2f, 0, 5.4f, 18);
        foreach (float z in new[] { -5.7f, -2.5f, 1, 5.4f })
            PaperRollPallet(apron, -11.2f, z, kraft);
        MarkCargoBay(apron, 10.8f, 1.8f, 5.1f, 18.2f);
        foreach (float z in new[] { -4.8f, -1.1f, 3.4f, 7.8f })
            BandedCases(apron, 10.8f, z, z < 0 ? 2 : 1);
        MarkCargoBay(apron, -4.3f, 10.2f, 7.1f, 4.7f);
        DrumPallet(apron, -6f, 10.2f, cargo[0]);
        DrumPallet(apron, -2.7f, 10.2f, blue);
        PlaceVehicle("forklift", "Dispatch forklift", apron.root.transform, 81, 34.5f, -55);
        apron.Finish("Crane transfer lots");

        var shed = CargoSection("Bonded warehouse", "Transit shed marshalling", new Vector3(116, 0, 30));
        // The fenced eastern side feeds the rear marshalling yard. The main
        // warehouse entrance at x=116 remains clear all the way to the fleet lot.
        MarkCargoBay(shed, -8.4f, 2.6f, 10.6f, 9.1f);
        foreach (float x in new[] { -11.4f, -7.6f, -4.8f })
        {
            BandedCases(shed, x, .3f, 2);
            BandedCases(shed, x, 4.9f, x < -10 ? 1 : 2);
        }
        MarkCargoBay(shed, 9, 2.5f, 10.1f, 8.9f);
        CopyTerminalProp("Banded sawn timber", "Export timber", shed, 7, 0, 1, 0);
        CopyTerminalProp("Banded sawn timber", "Export timber", shed, 7, .96f, 1, 0);
        CopyTerminalProp("Steel pipe cradle", "Fabricator delivery", shed, 11.4f, 0, 2, 0);
        WeighStation(shed, 9.7f, -35.5f);
        CopyTerminalProp("Pallet truck", "Receiving pallet truck", shed, 5.5f, 0, -35, -62);
        shed.Finish("Transit shed marshalling");

        var stores = CargoSection("Supply depot", "Segregated stores", new Vector3(94, 0, 53));
        MarkCargoBay(stores, -21, -2, 8.7f, 10);
        DrumPallet(stores, -23.2f, -4.2f, cargo[2]);
        DrumPallet(stores, -19.4f, -4.2f, cargo[2]);
        CopyTerminalProp("Quayside cable reel", "Maintenance reel", stores, -23.1f, 0, .7f, 0);
        CopyTerminalProp("Quayside cable reel", "Maintenance reel", stores, -19.5f, 0, 1, 90);
        MarkCargoBay(stores, 23.1f, .5f, 11, 12.2f);
        for (int row = 0; row < 2; row++)
            for (int bay = 0; bay < 3; bay++)
                ProvisionsPallet(stores, 19.9f + 3.35f * bay, -2.5f + row * 5.1f, 2 + (row + bay) % 2, kraft);
        CopyTerminalProp("Pallet truck", "Stores pallet truck", stores, 16.4f, 0, 3.1f, 23);
        stores.Finish("Segregated stores");
    }

    PortSection CargoSection(string district, string name, Vector3 origin)
    {
        var section = new PortSection(name, origin, freightTimber);
        section.root.transform.SetParent(GameObject.Find(district).transform, true);
        return section;
    }

    static void CopyTerminalProp(string source, string name, PortSection destination, float x, float y, float z, float yaw)
    {
        var parent = destination.root.transform;
        var copy = Object.Instantiate(GameObject.Find(source), parent.TransformPoint(new Vector3(x, y, z)),
            Quaternion.Euler(0, yaw, 0), parent);
        copy.name = name;
    }

    void MarkCargoBay(PortSection section, float x, float z, float width, float length)
    {
        // Broken corners leave forklift approaches visible on the concrete.
        foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
            {
                float edgeX = x + side * width * .5f, edgeZ = z + end * length * .5f;
                section.Box(ochre, edgeX - side * .75f, .025f, edgeZ, 1.6f, .009f, .10f);
                section.Box(ochre, edgeX, .025f, edgeZ - end * .72f, .10f, .009f, 1.54f);
            }
    }

    void CargoSkid(PortSection section, float x, float z, float y = 0f)
    {
        foreach (float dx in new[] { -.86f, 0, .86f })
            section.Box(freightTimber, x + dx, y + .075f, z, .15f, .15f, 1.48f);
        for (int board = 0; board < 5; board++)
            section.Box(freightTimber, x, y + .18f, z + (board - 2) * .30f, 2.12f, .06f, .27f);
    }

    void BandedCases(PortSection section, float x, float z, int levels)
    {
        for (int i = 0; i < levels; i++)
        {
            float y = i * 1.42f;
            CargoSkid(section, x, z, y);
            section.Box(freightTimber, x, y + .8f, z, 1.98f, 1.18f, 1.30f);
            foreach (float dx in new[] { -.68f, .68f })
            {
                section.Box(steel, x + dx, y + 1.4f, z, .058f, .026f, 1.34f);
                foreach (float dz in new[] { -.66f, .66f })
                    section.Box(steel, x + dx, y + .8f, z + dz, .058f, 1.19f, .025f);
            }
            section.Beam(bark, new Vector3(x - .9f, y + .28f, z - .665f),
                new Vector3(x + .9f, y + 1.31f, z - .665f), .11f, .027f);
            section.Box(ivory, x + .34f, y + .53f, z - .652f, .35f, .24f, .012f);
        }
        section.Collider(new Vector3(x, levels * .71f, z), new Vector3(2.12f, levels * 1.42f, 1.48f));
    }

    void PaperRollPallet(PortSection section, float x, float z, Material wrap)
    {
        CargoSkid(section, x, z);
        foreach (float dx in new[] { -.51f, .51f })
        {
            float cx = x + dx;
            Cylinder(section, wrap, cx, .94f, z, .98f, 1.46f);
            Cylinder(section, ivory, cx, 1.669f, z, .945f, .012f);
            Cylinder(section, bark, cx, 1.677f, z, .17f, .012f);
            Cylinder(section, seal, cx, 1.686f, z, .10f, .009f);
            foreach (float y in new[] { .41f, 1.43f })
                Cylinder(section, cargo[3], cx, y, z, .992f, .046f);
            section.Box(ivory, cx, 1.02f, z - .489f, .24f, .25f, .012f);
        }
        section.Collider(new Vector3(x, .84f, z), new Vector3(2.12f, 1.68f, 1.48f));
    }

    void DrumPallet(PortSection section, float x, float z, Material enamel)
    {
        CargoSkid(section, x, z);
        foreach (float dx in new[] { -.59f, 0, .59f })
            foreach (float dz in new[] { -.32f, .32f })
            {
                float cx = x + dx, cz = z + dz;
                Cylinder(section, enamel, cx, .655f, cz, .57f, .89f);
                foreach (float y in new[] { .24f, .50f, .83f, 1.09f })
                    Cylinder(section, steel, cx, y, cz, .588f, .023f);
                Cylinder(section, zinc, cx + .12f, 1.112f, cz + .10f, .065f, .022f);
            }
        section.Collider(new Vector3(x, .55f, z), new Vector3(2.12f, 1.1f, 1.48f));
    }

    void ProvisionsPallet(PortSection section, float x, float z, int tiers, Material carton)
    {
        CargoSkid(section, x, z);
        for (int tier = 0; tier < tiers; tier++)
        {
            float y = .21f + tier * .48f;
            foreach (float dx in new[] { -.65f, 0f, .65f })
                foreach (float dz in new[] { -.34f, .34f })
                {
                    section.Box(carton, x + dx, y + .235f, z + dz, .63f, .47f, .65f);
                    section.Box(ivory, x + dx, y + .472f, z + dz, .066f, .007f, .65f);
                    section.Box(bark, x + dx, y + .32f, z + dz - .328f, .28f, .06f, .01f);
                }
        }
        float h = .21f + tiers * .48f;
        section.Collider(new Vector3(x, h * .5f, z), new Vector3(2.12f, h, 1.48f));
    }

    void WeighStation(PortSection section, float x, float z)
    {
        MarkCargoBay(section, x, z, 7.8f, 5.8f);
        section.Box(concrete, x - 1.2f, .09f, z, 2.95f, .18f, 2.35f, true);
        section.Box(steel, x - 1.2f, .204f, z, 2.82f, .05f, 2.22f);
        foreach (float dx in new[] { -2.51f, .11f })
            section.Box(ochre, x + dx, .231f, z, .09f, .006f, 2.22f);
        section.Box(zinc, x - 1.2f, .71f, z + 1.03f, .075f, .98f, .075f);
        section.Box(seal, x - 1.2f, 1.22f, z + 1.03f, .45f, .26f, .15f);
        section.Box(glass, x - 1.2f, 1.23f, z + .95f, .34f, .14f, .013f);

        float deskX = x + 1.87f;
        foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
                section.Box(steel, deskX + .90f * side, .50f, z + .37f * end, .07f, 1, .07f);
        section.Box(freightTimber, deskX, 1.03f, z, 2.08f, .10f, .90f);
        section.Collider(new Vector3(deskX, .54f, z), new Vector3(2.08f, 1.08f, .9f));
        section.Box(bark, deskX - .28f, 1.096f, z, .31f, .028f, .43f);
        section.Box(ivory, deskX - .28f, 1.114f, z, .27f, .01f, .39f);
        for (int r = 0; r < 5; r++)
            section.Box(steel, deskX - .28f, 1.122f, z + r * .05f - .1f, .21f, .004f, .009f);
        section.Box(zinc, deskX - .28f, 1.128f, z + .17f, .15f, .02f, .04f);
        section.Box(blue, deskX + .57f, 1.19f, z + .1f, .34f, .22f, .28f);

        // A small shelter keeps the scales and the tally clerk's paperwork dry.
        foreach (int side in new[] { -1, 1 })
        {
            section.Box(steel, x + side * 3.4f, 1.67f, z + 1.60f, .14f, 3.34f, .14f, true);
            section.Beam(steel, new Vector3(x + side * 3.4f, 2.59f, z + 1.60f),
                new Vector3(x + side * 3.4f, 3.15f, z - .8f), .10f, .10f);
        }
        section.Box(cladding, x, 3.32f, z, 7.25f, .15f, 4.05f);
        section.Box(blue, x, 3.31f, z - 2.03f, 7.35f, .24f, .09f);
    }
}
