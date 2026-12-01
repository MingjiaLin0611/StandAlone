using UnityEngine;

internal sealed partial class PortTerminal
{
    void QuayDetails()
    {
        var tyre = BerthRing(.31f);
        var line = BerthRing(.065f);
        var orangeArc = BerthRing(.245f, 70);
        var whiteArc = BerthRing(.245f, 20);
        try
        {
            FleetDispatch();
            FleetWorkshop(tyre);
            QuayReturns();
            MooringStations(tyre, line, orangeArc, whiteArc);
        }
        finally
        {
            Object.DestroyImmediate(tyre);
            Object.DestroyImmediate(line);
            Object.DestroyImmediate(orangeArc);
            Object.DestroyImmediate(whiteArc);
        }
    }

    void FleetDispatch()
    {
        // The office footpath crosses the access road south of the parked vehicles.
        var crossing = new PortSection("Fleet pedestrian crossing", new Vector3(94, 0, -49.5f));
        for (int i = -4; i <= 4; i++)
            crossing.Box(ivory, i * .87f, .048f, 0, .45f, .012f, 2.5f);
        foreach (int end in new[] { -1, 1 })
            crossing.Box(ivory, 0, .048f, end * 3.4f, 7.55f, .012f, .28f);
        crossing.Finish("Fleet access zebra crossing");

        // A walk-up dispatch window beside the return lane, away from the parking bays.
        var booth = new PortSection("Fleet dispatch window", new Vector3(101.6f, .024f, -28.7f), cladding);
        booth.Box(cladding, 0, .52f, 0, 3.4f, 1.04f, 2.5f);
        booth.Box(cladding, 0, 1.72f, 1.19f, 3.4f, 1.36f, .12f);
        foreach (float side in new[] { -1f, 1f })
        {
            booth.Box(cladding, side * 1.64f, 1.70f, 0, .12f, 1.36f, 2.48f);
            booth.Box(ivory, side * 1.60f, 1.68f, -1.20f, .11f, 1.38f, .12f);
            booth.Box(zinc, side * 1.13f, 2.34f, -1.43f, .065f, .06f, .75f);
        }
        booth.Box(blue, 0, 2.44f, -.23f, 3.76f, .14f, 3.25f);
        booth.Box(blue, 0, 2.30f, -1.82f, 3.76f, .17f, .09f);
        booth.Box(glass, -.74f, 1.67f, -1.17f, 1.48f, 1.17f, .035f);
        booth.Box(zinc, -.005f, 1.66f, -1.20f, .05f, 1.2f, .055f);
        booth.Box(freightTimber, 0, 1.07f, -1.28f, 3.42f, .088f, .58f);
        // Dispatch tickets, clipboard and a slotted key board behind the open half.
        booth.Box(ochre, .56f, 1.134f, -1.30f, .36f, .035f, .27f);
        booth.Box(ivory, .55f, 1.155f, -1.30f, .29f, .008f, .22f);
        booth.Box(zinc, .54f, 1.17f, -1.21f, .12f, .018f, .033f);
        booth.Box(steel, .72f, 1.69f, 1.105f, 1.48f, .85f, .07f);
        for (int key = 0; key < 6; key++)
        {
            float x = .15f + key * .22f;
            booth.Box(ivory, x, 1.93f, 1.059f, .13f, .065f, .015f);
            if (key == 2 || key == 5) continue;
            booth.Box(zinc, x, 1.72f, 1.045f, .033f, .18f, .026f);
            booth.Box(ochre, x, 1.64f, 1.035f, .075f, .09f, .025f);
        }
        booth.Collider(new Vector3(0, 1.22f, 0), new Vector3(3.4f, 2.44f, 2.5f));
        booth.Finish("Fleet dispatch kiosk and issue window");
    }

    void FleetWorkshop(Mesh tyre)
    {
        var shop = new PortSection("Fleet tyre service", new Vector3(125.5f, .024f, -28.5f), freightTimber, cladding);
        shop.Box(warehouseFloor, 0, .055f, 0, 7.8f, .11f, 3.15f, true);
        shop.Box(cladding, 0, 1.33f, 1.39f, 7.5f, 2.50f, .12f, true);
        shop.Box(blue, 0, 2.73f, -.06f, 7.9f, .14f, 3.54f);
        foreach (float end in new[] { -3.63f, 3.63f })
            shop.Box(steel, end, 1.4f, -1.43f, .11f, 2.62f, .11f, true);
        // Drawer bank, steel-topped bench and hanging spanners of graduated sizes.
        shop.Box(steel, -1.27f, .98f, .68f, 4.48f, .11f, 1.12f);
        shop.Box(blue, -2.76f, .52f, .67f, 1.13f, .82f, .95f);
        shop.Collider(new Vector3(-1.27f, .60f, .68f), new Vector3(4.48f, 1.00f, 1.12f));
        foreach (float z in new[] { .21f, 1.13f }) shop.Box(zinc, .88f, .53f, z, .083f, .81f, .083f);
        for (int drawer = 0; drawer < 4; drawer++)
        {
            float y = .23f + drawer * .185f;
            shop.Box(steel, -2.76f, y, .19f, 1.04f, .158f, .035f);
            shop.Box(zinc, -2.76f, y + .044f, .156f, .48f, .031f, .055f);
        }
        shop.Box(blue, -1.13f, 1.75f, 1.29f, 3.6f, 1.10f, .075f);
        for (int tool = 0; tool < 6; tool++)
        {
            float x = -2.64f + tool * .35f;
            float length = .31f + tool * .038f;
            shop.Box(zinc, x, 1.96f - length / 2, 1.218f, .039f, length, .029f);
            foreach (int side in new[] { -1, 1 })
                shop.Beam(zinc, new Vector3(x, 1.96f, 1.218f), new Vector3(x + side * .057f, 2.045f, 1.218f), .036f, .030f);
        }
        PlaceCargoModel(shop.root.transform, "Toolbox", new Vector3(-2.59f, 1.035f, .65f), .8f);
        // Three upright truck spares retained between two wheel rack rails.
        foreach (float z in new[] { .16f, .86f })
            shop.Box(ochre, 2.25f, .265f, z, 2.30f, .16f, .095f);
        for (int index = 0; index < 3; index++)
        {
            float x = 1.58f + index * .68f;
            shop.Shape(seal, tyre, new Vector3(x, .73f, .51f), new Vector3(.47f, .47f, .59f), Quaternion.Euler(0, 90, 0));
        }
        shop.Collider(new Vector3(2.26f, .77f, .51f), new Vector3(2.1f, 1.30f, 1.23f));
        shop.Finish("Fleet service canopy tools and wheel rack");
    }

    void QuayReturns()
    {
        var returns = new PortSection("Empty cage collection", new Vector3(-9.8f, 0, 22.4f));
        foreach (float x in new[] { -1.65f, 1.65f }) returns.Box(ochre, x, .033f, 0, .12f, .014f, 3.25f);
        returns.Box(ochre, 0, .033f, 1.56f, 3.32f, .014f, .12f);
        foreach (float x in new[] { -.76f, .76f })
        {
            returns.Box(steel, x, .22f, 0, 1.04f, .10f, .84f);
            foreach (float side in new[] { -.46f, .46f })
            {
                foreach (float z in new[] { -.34f, .34f })
                {
                    returns.Shape(seal, PrimitiveType.Cylinder, new Vector3(x + side, .096f, z),
                        new Vector3(.19f, .04f, .19f), Quaternion.Euler(0, 0, 90));
                    returns.Box(zinc, x + side, 1.01f, z, .047f, 1.62f, .047f);
                }
                for (int bar = 0; bar < 6; bar++)
                    returns.Box(zinc, x + side, .48f + bar * .262f, 0, .031f, .027f, .71f);
            }
            for (int bar = 0; bar < 5; bar++)
                returns.Box(zinc, x - .4f + bar * .20f, 1.01f, .34f, .022f, 1.52f, .022f);
            foreach (float y in new[] { .44f, 1.03f, 1.79f })
                returns.Box(zinc, x, y, .34f, .96f, .04f, .037f);
            returns.Box(blue, x, 1.34f, .31f, .43f, .23f, .04f);
            returns.Collider(new Vector3(x, .91f, 0), new Vector3(1.04f, 1.82f, .84f));
        }
        returns.Finish("Quayside return cages and collection bay");
    }

    void MooringStations(Mesh tyre, Mesh line, Mesh orangeArc, Mesh whiteArc)
    {
        var station = new PortSection("Waterfront rescue and mooring gear", new Vector3(-57.3f, 0, -44));
        var flat = Quaternion.Euler(90, 0, 0);
        var face = Quaternion.Euler(0, 90, 0);
        var rope = Paint("Manila berth rope", "A88958");
        var orange = Paint("Lifebuoy orange", "DE5629");
        // The head of the existing bollard is 0.94 m wide. The line wraps its stem.
        for (int turn = 0; turn < 2; turn++)
            station.Shape(rope, line, new Vector3(0, .20f + turn * .06f, 0), new Vector3(.50f, .51f, .48f), flat);
        for (int turn = 0; turn < 4; turn++)
            station.Shape(rope, line, new Vector3(.58f, .064f + turn * .055f, 1.38f),
                new Vector3(.43f, .57f, .44f), flat);
        station.Beam(rope, new Vector3(.48f, .21f, .13f), new Vector3(.84f, .10f, .98f), .052f, .052f);
        // A ring faces the apron and hangs from the existing railing.
        station.Box(zinc, -2.37f, 1.03f, 4f, .08f, 1.94f, .08f);
        station.Box(blue, -2.31f, 1.46f, 4f, .08f, .97f, .90f);
        var centre = new Vector3(-2.19f, 1.45f, 4f);
        for (int stripe = 0; stripe < 4; stripe++)
        {
            station.Shape(orange, orangeArc, centre, Vector3.one * .31f, face * Quaternion.Euler(0, 0, stripe * 90f));
            station.Shape(ivory, whiteArc, centre, Vector3.one * .31f, face * Quaternion.Euler(0, 0, stripe * 90f + 70f));
        }
        // Supplement the vertical rubber blocks on the quay face with a hung tyre
        // and a water-access ladder. Neither intrudes into the crane rails.
        station.Shape(seal, tyre, new Vector3(-3.04f, -.87f, -2f), new Vector3(.54f, .54f, .80f), face);
        foreach (float side in new[] { -.36f, .36f })
        {
            station.Beam(steel, new Vector3(-2.65f, .25f, -2f + side * 1.9f),
                new Vector3(-3.04f, -.53f, -2f + side), .052f, .052f);
            station.Box(zinc, -2.87f, -.84f, 6.4f + side, .063f, 3.18f, .063f);
            station.Beam(zinc, new Vector3(-2.87f, .72f, 6.4f + side), new Vector3(-2.48f, .72f, 6.4f + side), .06f, .06f);
        }
        for (int rung = 0; rung < 8; rung++)
            station.Box(zinc, -2.87f, .34f - rung * .34f, 6.4f, .065f, .058f, .78f);
        station.Finish("Berth mooring and rescue equipment");
        var northStation = Object.Instantiate(station.root, new Vector3(-57.3f, 0, 28), Quaternion.identity);
        northStation.name = station.root.name;
    }

    // Unit-radius torus on the XY plane. Open sectors meet to make the lifebuoy bands.
    static Mesh BerthRing(float tubeRadius, int arc = 360)
    {
        const int sides = 10;
        int steps = Mathf.CeilToInt(arc / 9f);
        var vertices = new Vector3[(steps + 1) * sides];
        var normals = new Vector3[vertices.Length];
        var indices = new int[steps * sides * 6];
        int corner = 0;
        for (int step = 0; step <= steps; step++)
        {
            float theta = step * arc * Mathf.Deg2Rad / steps;
            var radial = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0);
            for (int side = 0; side < sides; side++)
            {
                int vertex = step * sides + side;
                float phi = 2 * Mathf.PI * side / sides;
                normals[vertex] = radial * Mathf.Cos(phi) + Vector3.forward * Mathf.Sin(phi);
                vertices[vertex] = radial + normals[vertex] * tubeRadius;
                if (step == steps) continue;
                int next = step * sides + (side + 1) % sides;
                indices[corner++] = vertex;
                indices[corner++] = vertex + sides;
                indices[corner++] = next;
                indices[corner++] = next;
                indices[corner++] = vertex + sides;
                indices[corner++] = next + sides;
            }
        }
        return new Mesh { vertices = vertices, normals = normals, triangles = indices };
    }
}
