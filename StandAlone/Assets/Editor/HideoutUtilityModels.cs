using System;
using Nightfall;
using UnityEditor;
using UnityEngine;

// Fixtures face local -Z. Dimensions and collider envelopes are in metres.
internal sealed class HideoutUtilityModels
{
    const string Finishes = "Assets/Art/Hideout/Finishes/";
    readonly Material oak = MaterialAt(Finishes, "Oak");
    readonly Material brushed = MaterialAt(Finishes, "Brushed metal");
    readonly Material graphite = Port("Graphite steel");
    readonly Material jade = Port("Freight jade");
    readonly Material white = Port("Chalk white");
    readonly Material blue = Port("Freight cobalt");
    readonly Material ochre = Port("Freight ochre");
    readonly Material rubber = Port("Joint seal and rubber");
    readonly Material glass = Port("Blue grey glazing");
    readonly PortSection model;

    HideoutUtilityModels(string name)
    {
        model = new PortSection(name, Vector3.zero, oak, brushed);
    }

    static Material MaterialAt(string folder, string name)
    {
        string path = folder + name + ".mat";
        return AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException("Missing " + path);
    }

    static Material Port(string name) => MaterialAt(PortSection.Folder + "/", name);

    public static void Build(string slot, int level, Transform parent)
    {
        string name = slot == "Shelving" && level == 1 ? "Salvaged cabinet" : slot + " L" + level;
        var fixture = new HideoutUtilityModels(name);
        switch (slot)
        {
            case "Shelving": fixture.Shelving(level); break;
            case "WeaponRack": fixture.DisplayRack(level); break;
            case "Freezer": fixture.Freezer(level); break;
            case "WeaponBench": fixture.MaintenanceBench(level); break;
            case "AssemblyBench": fixture.AssemblyBench(level); break;
            case "SalvageBench": fixture.SalvageBench(level); break;
            case "ChemistryBench": fixture.LabBench(level); break;
            default: throw new ArgumentException("Unknown fixture " + slot);
        }
        fixture.model.Finish(name, "Assets/Generated/Hideout");
        fixture.model.root.transform.SetParent(parent, false);
    }

    void Box(Material material, float x, float y, float z, float w, float h, float d)
        => model.Box(material, x, y, z, w, h, d);

    void Post(Material material, float x, float bottom, float z, float diameter, float height)
        => model.Shape(material, PrimitiveType.Cylinder, new Vector3(x, bottom + height / 2, z),
            new Vector3(diameter, height / 2, diameter), Quaternion.identity);

    void Envelope(float w, float h, float d)
        => model.Collider(new Vector3(0, h / 2, 0), new Vector3(w, h, d));

    void Drawer(float x, float y, float z, float w, float h, Material enamel)
    {
        Box(enamel, x, y, z, w, h, .035f);
        Box(brushed, x, y + h * .20f, z - .026f, Mathf.Min(.22f, w * .53f), .024f, .036f);
    }

    void Shelving(int level)
    {
        if (level == 1)
        {
            Locker();
            return;
        }
        float w = level == 2 ? 1.32f : 2.10f;
        float h = level == 2 ? 1.52f : 1.92f;
        int shelves = level + 1;
        Envelope(w, h, .66f);
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (w / 2 - .032f);
            foreach (float z in new[] { -.29f, .29f })
                Box(jade, x, h / 2, z, .063f, h, .063f);
            model.Beam(brushed, new Vector3(x, .18f, -.29f), new Vector3(x, h - .08f, .29f), .028f, .028f);
        }
        for (int i = 0; i < shelves; i++)
        {
            float y = Mathf.Lerp(.16f, h - .085f, i / (float)(shelves - 1));
            Box(brushed, 0, y, 0, w, .055f, .66f);
            Box(jade, 0, y - .028f, -.31f, w, .075f, .036f);
        }
        if (level == 3)
        {
            Box(jade, 0, h / 2, .29f, .06f, h, .06f);
            var bin = ShelfBin();
            foreach (float x in new[] { -.57f, .57f })
            {
                var copy = UnityEngine.Object.Instantiate(bin, model.root.transform, false);
                copy.name = x < 0 ? "Left storage bin" : "Right storage bin";
                copy.localPosition += Vector3.right * x;
            }
        }
    }

    Transform MovingPart(string name, Transform parent, Vector3 pivot, Vector3 angles,
        Action<PortSection> draw, Vector3 slide = default)
    {
        var part = new PortSection(name, Vector3.zero, oak, brushed);
        draw(part);
        part.Finish(name, "Assets/Generated/Hideout");
        var transform = part.root.transform;
        transform.SetParent(parent, false);
        transform.localPosition = pivot;
        part.root.AddComponent<ContainerLidView>().Configure(angles, slide);
        return transform;
    }

    // Bottom, back and sides. The fourth wall or top depends on the opening.
    static void CabinetShell(PortSection section, Material material, Vector3 center, Vector3 size, float t)
    {
        float innerZ = center.z - t / 2;
        section.Box(material, center.x, center.y - (size.y - t) / 2, innerZ, size.x - 2 * t, t, size.z - t);
        section.Box(material, center.x, center.y, center.z + (size.z - t) / 2, size.x, size.y, t);
        foreach (int side in new[] { -1, 1 })
            section.Box(material, center.x + side * (size.x - t) / 2, center.y, innerZ, t, size.y, size.z - t);
    }

    Transform ShelfBin()
    {
        var bin = MovingPart("Shelf storage bin", model.root.transform, new Vector3(0, .37f, .025f),
            Vector3.zero, body =>
            {
                CabinetShell(body, ochre, Vector3.zero, new Vector3(.48f, .36f, .43f), .018f);
                body.Box(ochre, 0, 0, -.206f, .48f, .36f, .018f);
                body.Box(white, 0, .01f, -.219f, .17f, .063f, .009f);
            }, Vector3.back * .31f);
        // The cover travels in the guides beneath the next shelf as the bin pulls out.
        MovingPart("Shelf sliding lid", bin, Vector3.up * .18f, Vector3.zero,
            lid => lid.Box(graphite, 0, 0, 0, .495f, .029f, .445f), Vector3.forward * .26f);
        return bin;
    }

    void Locker()
    {
        Envelope(1.38f, 1.8f, .66f);
        CabinetShell(model, graphite, Vector3.up * .9f, new Vector3(1.38f, 1.8f, .66f), .04f);
        Box(graphite, 0, 1.78f, -.02f, 1.30f, .04f, .62f);
        Box(graphite, 0, .065f, -.31f, 1.30f, .05f, .04f);
        Box(graphite, 0, .925f, -.31f, .034f, 1.67f, .04f);
        foreach (float y in new[] { .065f, .68f, 1.23f })
            Box(graphite, 0, y, .008f, 1.31f, .035f, .62f);
        var zinc = Port("Galvanized steel");
        foreach (int side in new[] { -1, 1 })
        {
            float hinge = side * .655f;
            float x = side * .335f;
            MovingPart("Salvaged cabinet " + (side < 0 ? "left door" : "right door"),
                model.root.transform, new Vector3(hinge, .92f, -.35f), Vector3.up * (-side * 95f),
                door =>
                {
                    door.Box(jade, x - hinge, 0, 0, .64f, 1.66f, .04f);
                    for (int i = 0; i < 3; i++)
                        door.Box(graphite, x - hinge, .63f - i * .06f, -.027f, .39f, .025f, .025f);
                    door.Box(zinc, x * .42f - hinge, .04f, -.048f, .035f, .17f, .06f);
                });
        }
    }

    void DisplayRack(int level)
    {
        float w = .71f + .44f * level;
        float h = 1.19f + .12f * level;
        Envelope(w, h, .70f);
        Material frame = level == 1 ? oak : graphite;
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (w / 2 - .054f);
            Box(frame, x, .058f, 0, .105f, .116f, .69f);
            model.Beam(frame, new Vector3(x, .09f, .26f), new Vector3(x, h, .15f), .085f, .085f);
            model.Beam(frame, new Vector3(x, .09f, -.26f), new Vector3(x, h * .68f, .205f), .055f, .05f);
        }
        Box(oak, 0, .19f, -.07f, w, .09f, .32f);
        Box(frame, 0, h - .105f, .16f, w, .13f, .085f);
        int bays = 2 * level + 1;
        for (int i = 0; i <= bays; i++)
        {
            float x = Mathf.Lerp(-w / 2 + .085f, w / 2 - .085f, i / (float)bays);
            Box(rubber, x, h - .07f, .082f, .035f, .085f, .14f);
            Box(frame, x, .255f, -.07f, .029f, .07f, .25f);
        }
        if (level == 3)
        {
            Box(graphite, 0, .34f, .195f, w - .16f, .30f, .22f);
            Drawer(0, .34f, .068f, w - .20f, .25f, jade);
            Box(brushed, 0, h + .005f, .16f, w, .065f, .095f);
        }
    }

    void Freezer(int level)
    {
        float w = level == 1 ? .96f : level == 2 ? .80f : 1.62f;
        float h = level == 1 ? .81f : level == 2 ? 1.62f : 1.80f;
        float d = level == 1 ? .60f : .77f;
        Envelope(w, h, d);
        Box(graphite, 0, .06f, 0, w - .08f, .12f, d - .07f);
        Material finish = level == 3 ? brushed : white;
        float cabinetTop = level == 1 ? h - .050f : h;
        float cabinetDepth = d - .036f;
        float cabinetHeight = cabinetTop - .08f;
        CabinetShell(model, finish, new Vector3(0, .08f + cabinetHeight / 2, .018f),
            new Vector3(w, cabinetHeight, cabinetDepth), .035f);
        float front = .018f - (cabinetDepth - .035f) / 2;
        if (level == 1)
        {
            Box(finish, 0, .08f + cabinetHeight / 2, front, w - .07f, cabinetHeight, .035f);
            MovingPart("Chest freezer lid", model.root.transform, new Vector3(0, h - .05f, d / 2),
                Vector3.right * 78f, lid =>
                {
                    lid.Box(rubber, 0, 0, -d / 2, w + .01f, .026f, d);
                    lid.Box(white, 0, .032f, -d / 2, w + .018f, .05f, d + .015f);
                    lid.Box(graphite, 0, -.011f, -d, .27f, .043f, .067f);
                });
        }
        else
        {
            Box(finish, 0, h - .018f, .0005f, w - .07f, .036f, cabinetDepth - .035f);
            Box(finish, 0, .166f, front, w - .07f, .172f, .035f);
            foreach (float fraction in new[] { .41f, .67f })
                Box(white, 0, h * fraction, .025f, w - .07f, .024f, cabinetDepth - .10f);
            int doors = level == 3 ? 2 : 1;
            if (doors == 2)
                Box(finish, 0, (h + .25f) / 2, front, .035f, h - .25f, .035f);
            float panel = w / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = -w / 2 + (i + .5f) * panel;
                float y = (h + .22f) / 2;
                int swing = i == 0 ? 1 : -1;
                float center = swing * (panel - .018f) / 2;
                float handle = center + swing * (panel / 2 - .10f);
                MovingPart("Freezer L" + level + (i == 0 ? " left door" : " right door"),
                    model.root.transform, new Vector3(x - center, y, -d / 2 + .01f),
                    Vector3.up * (swing * 96f), door =>
                    {
                        door.Box(rubber, center, 0, 0, panel - .018f, h - .28f, .032f);
                        door.Box(finish, center, 0, -.019f, panel - .045f, h - .31f, .039f);
                        door.Box(graphite, handle, 0, -.068f, .034f, .35f, .052f);
                    });
            }
            Box(graphite, w / 2 - .14f, .15f, -d / 2, .18f, .072f, .024f);
            Box(jade, w / 2 - .155f, .15f, -d / 2 - .017f, .085f, .036f, .012f);
        }
        for (int i = 0; i < 5; i++)
            Box(graphite, -w * .31f, .14f + i * .022f, -d / 2 + .023f, w * .25f, .008f, .058f);
    }

    void Worktop(float w, Material surface, Material legs)
    {
        const float depth = .85f;
        Box(surface, 0, .87f, 0, w, .075f, depth);
        Box(legs, 0, .79f, -.345f, w - .12f, .095f, .045f);
        foreach (float x in new[] { -w / 2 + .09f, w / 2 - .09f })
        {
            foreach (float z in new[] { -.32f, .32f })
                Box(legs, x, .416f, z, .072f, .832f, .072f);
            Box(legs, x, .19f, 0, .06f, .07f, .65f);
        }
        Box(legs, 0, .19f, .32f, w - .15f, .07f, .055f);
        model.Collider(new Vector3(0, .45f, 0), new Vector3(w, .90f, depth));
    }

    void Backboard(float w, float h, Material board)
    {
        Box(board, 0, .91f + h / 2, .367f, w - .16f, h, .05f);
        foreach (float x in new[] { -w / 2 + .06f, w / 2 - .06f })
            Box(brushed, x, .91f + h / 2, .367f, .055f, h + .06f, .063f);
        model.Collider(new Vector3(0, .91f + h / 2, .367f), new Vector3(w - .06f, h, .064f));
    }

    void Pedestal(float x, float w, Material enamel)
    {
        Box(graphite, x, .43f, .01f, w, .77f, .68f);
        for (int i = 0; i < 3; i++)
            Drawer(x, .205f + i * .24f, -.337f, w - .034f, .216f, enamel);
    }

    void MaintenanceBench(int level)
    {
        float w = 1.36f + level * .31f;
        Worktop(w, oak, graphite);
        Box(rubber, -.12f, .915f, -.044f, w * .61f, .012f, .48f);
        Box(graphite, w * .35f, .952f, -.15f, .21f, .095f, .19f);
        foreach (float x in new[] { w * .35f - .064f, w * .35f + .064f })
            Box(brushed, x, 1.01f, -.15f, .04f, .075f, .17f);
        if (level >= 2)
        {
            Backboard(w, .59f, graphite);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * .20f;
                Box(brushed, x, 1.23f, .318f, .026f, .19f + .032f * i, .026f);
                Box(ochre, x, 1.10f, .317f, .05f, .085f, .043f);
            }
        }
        if (level == 3)
        {
            Pedestal(-w * .29f, .62f, blue);
            Box(graphite, 0, 1.54f, .24f, w, .048f, .34f);
            Box(white, 0, 1.51f, .12f, w * .66f, .015f, .044f);
        }
    }

    void PartsBin(float x, float y, float z, Material enamel)
    {
        Box(enamel, x, y + .012f, z, .24f, .024f, .20f);
        Box(enamel, x, y + .044f, z - .095f, .24f, .064f, .014f);
        Box(enamel, x, y + .064f, z + .095f, .24f, .12f, .014f);
        foreach (float side in new[] { -.115f, .115f })
            Box(enamel, x + side, y + .06f, z, .014f, .12f, .19f);
    }

    void AssemblyBench(int level)
    {
        float w = 1.29f + level * .32f;
        Worktop(w, oak, jade);
        for (int i = 0; i <= level; i++)
            PartsBin((i - level / 2f) * .28f, .908f, .24f, ochre);
        if (level >= 2)
        {
            Backboard(w, .46f, jade);
            Box(brushed, 0, 1.25f, .22f, w - .11f, .032f, .30f);
            for (int i = -2; i <= 2; i++)
                PartsBin(i * .29f, 1.266f, .22f, blue);
        }
        if (level == 3)
        {
            Pedestal(w * .29f, .60f, jade);
            Box(oak, 0, 1.63f, .22f, w, .048f, .34f);
            foreach (float x in new[] { -w / 2 + .06f, w / 2 - .06f })
                Box(brushed, x, 1.46f, .367f, .055f, .36f, .063f);
        }
    }

    void SalvageBench(int level)
    {
        float w = 1.36f + .27f * level;
        Worktop(w, brushed, graphite);
        Box(rubber, -.20f, .916f, -.07f, .72f, .018f, .44f);
        for (int i = 0; i <= level; i++)
            PartsBin((i - level * .5f) * .29f, .91f, .27f, jade);
        if (level >= 2)
        {
            Backboard(w, .48f, ochre);
            Box(brushed, 0, 1.30f, .23f, w - .12f, .035f, .29f);
        }
        if (level == 3)
        {
            Pedestal(w * .30f, .57f, ochre);
            Box(jade, -w * .24f, .32f, .04f, .61f, .46f, .47f);
            Box(white, -w * .24f, .34f, -.199f, .25f, .075f, .015f);
        }
    }

    void LabBench(int level)
    {
        float w = 1.30f + .31f * level;
        Worktop(w, white, brushed);
        // Raised lip and a dark recessed insert distinguish the wash basin.
        Box(graphite, -w * .24f, .909f, .015f, .43f, .012f, .35f);
        foreach (float dx in new[] { -.22f, .22f })
            Box(brushed, -w * .24f + dx, .92f, .015f, .027f, .027f, .38f);
        foreach (float z in new[] { -.163f, .193f })
            Box(brushed, -w * .24f, .92f, z, .46f, .027f, .025f);
        Post(brushed, -w * .24f, .908f, .255f, .033f, .26f);
        Box(brushed, -w * .24f, 1.154f, .18f, .033f, .033f, .18f);
        for (int i = 0; i <= level; i++)
        {
            float x = .045f + i * .135f;
            float diameter = .09f + .014f * (i % 2);
            Post(glass, x, .908f, -.075f, diameter, .12f + .025f * i);
            Post(white, x, 1.026f + .025f * i, -.075f, diameter * .55f, .047f);
        }
        if (level >= 2)
        {
            Backboard(w, level == 3 ? .74f : .37f, white);
            Pedestal(-w * .26f, .59f, white);
        }
        if (level == 3)
        {
            Pedestal(w * .26f, .59f, white);
            Box(brushed, 0, 1.59f, .22f, w - .08f, .041f, .31f);
            foreach (float x in new[] { -.37f, -.18f, .01f, .20f })
            {
                Post(glass, x, 1.612f, .21f, .105f, .15f);
                Post(ochre, x, 1.762f, .21f, .071f, .027f);
            }
        }
    }
}
