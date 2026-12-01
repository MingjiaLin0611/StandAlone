using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;

// Office coordinates are relative to the southwest-facing administration building.
internal sealed partial class PortTerminal
{
    void FitOutOffice(PortSection shell)
    {
        var fit = new OfficeFitout(this, shell);
        fit.Build();
    }

    sealed class OfficeFitout
    {
        readonly PortTerminal port;
        readonly PortSection room;
        readonly Material oak, enamel, upholstery, glazing, offWhite, lamp, monitor;
        readonly Texture2D graphics;

        public OfficeFitout(PortTerminal port, PortSection room)
        {
            this.port = port;
            this.room = room;
            oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Hideout/Finishes/Oak.mat");
            enamel = Paint("Office petrol enamel", "476768", .35f);
            upholstery = Paint("Office chair fabric", "425464", .13f);
            offWhite = Paint("Office warm white", "DFE0D5");
            glazing = OfficeGlass();
            graphics = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Port/Office operations.png");
            if (!oak || !graphics) throw new System.IO.FileNotFoundException("Office finishes or graphics");
            lamp = Paint("Office ceiling diffuser", "F6F1D7");
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(1.9f, 1.95f, 1.75f));
            monitor = Graphic("Office schedule display", 0, 512, 512, 320);
        }

        internal static Material OfficeGlass()
        {
            var material = Paint("Office interior glazing", "A6CBC9", .70f);
            var color = material.color;
            color.a = .19f;
            material.color = color;
            material.SetFloat("_Surface", 1);
            BaseShaderGUI.SetMaterialKeywords(material, LitGUI.SetMaterialKeywords);
            return material;
        }

        public void Build()
        {
            InteriorFinishes();
            // Doors on the south sides of both rooms connect to the open office aisle.
            Partition(-10.78f, -7.5f, 2.4f, false);
            Partition(-5.7f, -2.65f, 2.4f, false);
            Door(-7.5f, -5.7f, 2.4f);
            room.Box(offWhite, -2.65f, 1.76f, 5.17f, .14f, 3.40f, 5.60f, true);
            Partition(2.8f, 5.95f, 1.6f, true);
            Partition(7.75f, 10.8f, 1.6f, true);
            Door(5.95f, 7.75f, 1.6f);
            room.Box(enamel, 2.8f, .48f, 4.72f, .13f, .80f, 6.26f, true);
            room.Box(glazing, 2.8f, 2.13f, 4.72f, .06f, 2.50f, 6.26f);
            room.Collider(new Vector3(2.8f, 2.13f, 4.72f), new Vector3(.12f, 2.50f, 6.26f));
            foreach (float z in new[] { 1.6f, 3.7f, 5.8f, 7.84f })
                room.Box(enamel, 2.8f, 2.15f, z, .14f, 2.55f, .085f);
            Plaque("Meeting room sign", 0, new Vector3(6.85f, 2.75f, 1.48f));
            Plaque("Records room sign", 1, new Vector3(-6.6f, 2.75f, 2.28f));

            var chair = Chair();
            var desk = Workstation();
            foreach (float x in new[] { -8.8f, -6.95f, -5.1f })
            {
                Put(desk, x, -2.4f);
                Put(chair, x, -3.22f);
                Put(desk, x, -1.55f, 180);
                Put(chair, x, -.73f, 180);
            }
            Reception(chair);
            Conference(chair);
            Records();
            Ceiling();
            Object.DestroyImmediate(chair);
            Object.DestroyImmediate(desk);
        }

        void InteriorFinishes()
        {
            var flecks = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Port/Office floor flecks.png");
            var weave = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Hideout/Finishes/Weave.mat");
            if (!flecks || !weave) throw new System.IO.FileNotFoundException("Office floor finishes");
            var tile = Paint("Office ivory linoleum", "EAE8DD", .18f);
            tile.mainTexture = flecks;
            tile.mainTextureScale = Vector2.one / 1.2f;
            var workFloor = Paint("Office slate linoleum", "AEC1BD", .16f);
            workFloor.mainTexture = flecks;
            workFloor.mainTextureScale = tile.mainTextureScale;
            var carpet = Paint("Office boardroom carpet", "FFFFFF");
            carpet.CopyPropertiesFromMaterial(weave);
            carpet.color = Swatch("688884");
            carpet.SetFloat("_Smoothness", .12f);
            carpet.SetFloat("_BumpScale", .32f);
            var lower = Paint("Office sage wainscot", "94A9A1", .17f);
            var trim = Paint("Office skirting", "50615D", .19f);
            var finish = new PortSection("Interior floor and wall finishes", Vector3.zero, tile, workFloor, carpet, oak);
            // Split the floor by room so each surface sits on the same structural slab.
            finish.Box(tile, 0, .082f, 0, 21.62f, .004f, 15.66f);
            finish.Box(workFloor, -6.73f, .086f, -2.67f, 8.13f, .004f, 10.09f);
            finish.Box(carpet, 6.79f, .086f, 4.73f, 7.99f, .004f, 6.18f);
            finish.Box(trim, 0, .086f, -6.79f, 3.35f, .008f, 1.40f);
            for (int i = 0; i < 15; i++)
                finish.Box(port.seal, 0, .093f, -7.40f + i * .087f, 3.21f, .007f, .039f);

            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 10.777f;
                finish.Box(offWhite, x, 2.30f, 0, .036f, 2.36f, 15.68f);
                finish.Box(lower, x, .60f, 0, .042f, 1.04f, 15.68f);
                finish.Box(trim, x - side * .023f, .145f, 0, .019f, .13f, 15.68f);
                finish.Box(trim, x - side * .022f, 1.12f, 0, .016f, .040f, 15.68f);
                // Window reveals and sills face the lobby, clear of the four-metre entrance.
                finish.Box(lower, side * 6.42f, .58f, -7.78f, 8.79f, 1.00f, .05f);
                finish.Box(oak, side * 6.42f, 1.10f, -7.72f, 8.79f, .055f, .21f);
                finish.Box(trim, side * 6.42f, .146f, -7.741f, 8.79f, .13f, .02f);
            }
            finish.Box(offWhite, 0, 2.30f, 7.776f, 21.58f, 2.36f, .036f);
            finish.Box(lower, 0, .60f, 7.776f, 21.58f, 1.04f, .042f);
            finish.Box(trim, 0, .145f, 7.75f, 21.58f, .13f, .02f);
            finish.Box(trim, 0, 1.12f, 7.75f, 21.58f, .04f, .02f);
            // Timber slats warm the boardroom backdrop below its writing board.
            finish.Box(oak, 6.74f, .615f, 7.727f, 7.86f, 1.07f, .04f);
            for (int i = 0; i < 20; i++)
                finish.Box(trim, 2.95f + i * .39f, .615f, 7.704f, .013f, 1.07f, .01f);
            finish.Finish("Port office interior finishes");
            finish.root.transform.SetParent(room.root.transform, false);
        }

        void Partition(float first, float last, float z, bool glazed)
        {
            float x = (first + last) / 2, width = last - first;
            room.Box(offWhite, x, .48f, z, width, .80f, .16f, true);
            room.Box(glazed ? glazing : offWhite, x, 1.98f, z, width, 2.20f, .10f, true);
            room.Box(offWhite, x, 3.30f, z, width, .44f, .16f, true);
            if (!glazed) return;
            foreach (float px in new[] { first + .04f, x, last - .04f })
                room.Box(enamel, px, 1.98f, z, .07f, 2.24f, .15f);
            room.Box(enamel, x, .9f, z, width, .065f, .17f);
        }

        void Door(float left, float right, float z)
        {
            room.Box(offWhite, (left + right) / 2, 2.90f, z, right - left, 1.18f, .16f, true);
            room.Box(enamel, (left + right) / 2, 2.32f, z, right - left + .10f, .09f, .21f);
            foreach (float x in new[] { left, right })
                room.Box(enamel, x, 1.18f, z, .085f, 2.27f, .21f, true);
        }

        GameObject Workstation()
        {
            var p = new PortSection("Dispatch workstation", Vector3.zero, oak);
            p.Box(oak, 0, .75f, 0, 1.68f, .06f, .82f);
            foreach (float x in new[] { -.73f, .73f })
            {
                p.Box(port.zinc, x, .39f, -.30f, .048f, .68f, .048f);
                p.Box(port.zinc, x, .39f, .30f, .048f, .68f, .048f);
                p.Box(port.zinc, x, .035f, 0, .065f, .07f, .70f);
            }
            p.Box(enamel, 0, .54f, .28f, 1.45f, .25f, .035f);
            p.Collider(new Vector3(0, .39f, 0), new Vector3(1.68f, .78f, .82f));
            Computer(p, -.12f, .78f, 0);
            DocumentTrays(p, .54f, .78f, .02f);
            p.Finish("Office equipped desk");
            return p.root;
        }

        GameObject Chair()
        {
            var p = new PortSection("Office swivel chair", Vector3.zero);
            Cylinder(p, port.zinc, 0, .245f, 0, .072f, .31f);
            for (int i = 0; i < 5; i++)
            {
                var radial = Quaternion.Euler(0, 72f * i, 0) * Vector3.forward * .29f;
                p.Beam(port.steel, Vector3.up * .16f, radial + Vector3.up * .082f, .047f, .041f);
                p.Shape(port.seal, PrimitiveType.Sphere, radial + Vector3.up * .052f,
                    new Vector3(.092f, .103f, .089f), Quaternion.identity);
            }
            p.Shape(upholstery, PrimitiveType.Sphere, Vector3.up * .46f, new Vector3(.55f, .13f, .51f), Quaternion.identity);
            p.Beam(port.steel, new Vector3(0, .39f, -.15f), new Vector3(0, .75f, -.25f), .07f, .045f);
            p.Shape(upholstery, PrimitiveType.Cube, new Vector3(0, .785f, -.215f), new Vector3(.455f, .40f, .075f),
                Quaternion.Euler(-8f, 0, 0));
            foreach (float x in new[] { -.257f, .257f })
            {
                p.Box(port.steel, x, .545f, -.015f, .03f, .18f, .038f);
                p.Box(port.seal, x, .64f, -.02f, .064f, .034f, .23f);
            }
            p.Collider(new Vector3(0, .49f, 0), new Vector3(.55f, .98f, .53f));
            p.Finish("Office five star chair");
            return p.root;
        }

        void Computer(PortSection p, float x, float y, float z)
        {
            p.Box(port.steel, x, y + .012f, z + .15f, .22f, .024f, .15f);
            p.Box(port.steel, x, y + .102f, z + .17f, .042f, .18f, .035f);
            p.Box(port.seal, x, y + .317f, z + .155f, .56f, .333f, .043f);
            Quad(p.root.transform, "Dispatch screen", monitor, new Vector3(x, y + .317f, z + .132f), .522f, .296f);
            p.Box(port.seal, x, y + .015f, z - .20f, .423f, .026f, .14f);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 11; col++)
                p.Box(port.steel, x - .182f + col * .035f, y + .031f, z - .242f + row * .039f, .028f, .009f, .028f);
            p.Shape(port.seal, PrimitiveType.Sphere, new Vector3(x + .30f, y + .028f, z - .20f),
                new Vector3(.070f, .054f, .108f), Quaternion.identity);
        }

        void DocumentTrays(PortSection p, float x, float y, float z)
        {
            for (int i = 0; i < 2; i++)
            {
                float shelf = y + .021f + i * .069f;
                p.Box(enamel, x, shelf, z, .245f, .015f, .30f);
                p.Box(offWhite, x, shelf + .014f, z, .20f, .013f, .256f);
                foreach (float side in new[] { -.117f, .117f })
                    p.Box(enamel, x + side, shelf + .034f, z, .012f, .061f, .30f);
            }
        }

        void Reception(GameObject chair)
        {
            var counter = new PortSection("Reception counter", Vector3.zero, oak);
            counter.Box(oak, 0, .755f, 0, 2.92f, .05f, 1.0f);
            foreach (float x in new[] { -1.39f, 1.39f })
                counter.Box(enamel, x, .39f, 0, .08f, .78f, .98f);
            // The visitor sees the high front rail. The clerk faces the entrance.
            counter.Box(enamel, 0, .53f, .42f, 2.86f, 1.06f, .10f);
            counter.Box(oak, 0, 1.072f, .42f, 2.98f, .05f, .32f);
            counter.Collider(new Vector3(0, .54f, 0), new Vector3(2.98f, 1.08f, 1.02f));
            Computer(counter, -.4f, .78f, -.08f);
            DocumentTrays(counter, .67f, .78f, -.05f);
            var card = Graphic("Office reception plaque", 512, 768, 512, 128);
            Quad(counter.root.transform, "Visitor counter plaque", card, new Vector3(0, .70f, .475f), 1.08f, .27f, 180);
            counter.Finish("Office reception counter");
            Place(counter.root, 3.38f, -5.75f, -90);
            Put(chair, 4.46f, -5.35f, -90);
            Furniture(room, "PolyHaven/LeatherSofa", 9.88f, -4.6f, -90);
            Furniture(room, "Kenney/tableCoffee", 8.72f, -4.6f, -90);
        }

        void Conference(GameObject chair)
        {
            var table = new PortSection("Meeting table", Vector3.zero, oak);
            const float length = 3.30f, depth = 1.47f;
            table.Box(oak, 0, .755f, 0, length, .065f, depth);
            foreach (float x in new[] { -.98f, .98f })
            {
                table.Box(enamel, x, .39f, 0, .095f, .73f, 1.09f);
                table.Box(port.zinc, x, .043f, 0, .36f, .086f, 1.34f);
            }
            table.Collider(new Vector3(0, .39f, 0), new Vector3(length, .79f, depth));
            // Power hatch and blotters remain flat on the tabletop.
            table.Box(port.steel, 0, .791f, 0, .47f, .011f, .14f);
            foreach (float x in new[] { -1.02f, 0, 1.02f })
            foreach (int side in new[] { -1, 1 })
                table.Box(enamel, x, .791f, side * .49f, .50f, .009f, .31f);
            table.Finish("Office boardroom table");
            Place(table.root, 6.8f, 4.7f);
            // Keep a continuous 1.7 m aisle behind all eight chair colliders.
            foreach (float x in new[] { 5.78f, 6.8f, 7.82f })
            {
                Put(chair, x, 3.66f);
                Put(chair, x, 5.74f, 180);
            }
            Put(chair, 4.88f, 4.7f, 90);
            Put(chair, 8.72f, 4.7f, -90);
            room.Box(port.zinc, 6.8f, 1.81f, 7.702f, 3.25f, 1.67f, .074f);
            var board = Graphic("Office meeting board", 0, 0, 1024, 512);
            Quad(room.root.transform, "Meeting whiteboard", board, new Vector3(6.8f, 1.81f, 7.659f), 3.18f, 1.59f);
            room.Box(port.zinc, 6.8f, 1.01f, 7.59f, 2.9f, .035f, .18f);
            room.Box(port.blue, 6.12f, 1.042f, 7.56f, .14f, .024f, .026f);
        }

        void Records()
        {
            var copier = new PortSection("Records copier", Vector3.zero);
            copier.Box(offWhite, 0, .46f, 0, .88f, .92f, .69f);
            for (int i = 0; i < 3; i++)
            {
                copier.Box(enamel, 0, .18f + i * .205f, -.347f, .78f, .02f, .013f);
                copier.Box(port.steel, 0, .26f + i * .205f, -.36f, .20f, .028f, .022f);
            }
            copier.Box(port.steel, 0, .90f, -.20f, .77f, .18f, .26f);
            copier.Box(offWhite, 0, 1.045f, 0, .91f, .12f, .71f);
            copier.Box(enamel, 0, 1.136f, 0, .70f, .075f, .53f);
            copier.Box(port.seal, .46f, 1.06f, -.22f, .19f, .060f, .17f);
            copier.Box(port.glass, .46f, 1.096f, -.22f, .152f, .014f, .133f);
            copier.Collider(new Vector3(0, .57f, 0), new Vector3(.92f, 1.14f, .72f));
            copier.Finish("Office multifunction printer");
            Place(copier.root, -8.78f, 4.65f);
            foreach (float x in new[] { -9.6f, -8.60f, -7.60f })
            {
                room.Box(enamel, x, .77f, 7.13f, .91f, 1.38f, .74f, true);
                for (int i = 0; i < 4; i++)
                {
                    float y = .28f + i * .32f;
                    room.Box(port.zinc, x, y, 6.742f, .85f, .292f, .033f);
                    room.Box(port.seal, x, y + .058f, 6.706f, .22f, .027f, .052f);
                    room.Box(offWhite, x - .22f, y - .05f, 6.718f, .17f, .062f, .01f);
                }
            }
            Furniture(room, "PolyHaven/PaintedWoodenCabinet", -4.64f, 7.26f, 0);
            // The top of the filing cabinets supports the active folders and paper reams.
            foreach (float left in new[] { -9.94f, -8.94f })
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = left + .078f * i;
                    float h = .31f + .008f * (i % 3);
                    room.Box(i % 3 == 0 ? port.blue : enamel, x, 1.46f + h / 2, 7.08f, .065f, h, .27f);
                    room.Box(offWhite, x, 1.65f, 6.94f, .044f, .095f, .010f);
                    room.Box(port.seal, x, 1.51f, 6.94f, .024f, .021f, .010f);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float y = 1.484f + i * .047f;
                room.Box(offWhite, -7.60f, y, 7.08f, .33f, .046f, .248f);
                room.Box(port.blue, -7.60f, y, 6.953f, .076f, .045f, .01f);
            }
        }

        void Ceiling()
        {
            room.Box(offWhite, 0, 3.52f, 0, 21.72f, .07f, 15.72f);
            for (int x=-10; x <= 10; x += 2) room.Box(port.zinc, x, 3.474f, 0, .014f, .015f, 15.64f);
            for (int z=-7; z <= 7; z += 2) room.Box(port.zinc, 0, 3.474f, z, 21.68f, .015f, .014f);
            foreach (float x in new[] { -7f, -2f, 2f, 7f })
            foreach (float z in new[] { -4.6f, 0f, 4.6f })
            {
                room.Box(port.zinc, x, 3.455f, z, 1.54f, .065f, .61f);
                room.Box(lamp, x, 3.416f, z, 1.42f, .025f, .50f);
            }
            foreach (var position in new[] { new Vector3(-6.8f, 2.94f, .25f), new Vector3(4.9f, 2.94f, -4.5f), new Vector3(6.5f, 2.96f, 4.8f)})
            {
                var light = new GameObject("Office ceiling light").AddComponent<Light>();
                light.transform.SetParent(room.root.transform, false);
                light.transform.localPosition = position;
                light.type = LightType.Point;
                light.range = 9f;
                light.intensity = 2.8f;
                light.color = new Color(1f, .955f, .87f);
                light.shadows = LightShadows.None;
            }
        }

        void Plaque(string name, int index, Vector3 position)
        {
            Quad(room.root.transform, name, Graphic(name, 512, 512 + index * 128, 512, 128), position, 1.34f, .335f);
        }

        Material Graphic(string name, int pixelX, int pixelY, int width, int height)
        {
            var m = Paint(name, "FFFFFF", .12f);
            m.mainTexture = graphics;
            // Inset half a pixel so mip level zero cannot bleed into the neighbouring panel.
            m.mainTextureScale = new Vector2((width - 1) / 1024f, (height - 1) / 1024f);
            m.mainTextureOffset = new Vector2((pixelX + .5f) / 1024f, (1024 - pixelY - height + .5f) / 1024f);
            return m;
        }

        static void Quad(Transform parent, string name, Material mat, Vector3 pos, float width, float height, float yaw = 0)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = pos;
            quad.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            quad.transform.localScale = new Vector3(width, height, 1);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        void Place(GameObject obj, float x, float z, float yaw = 0)
        {
            var t = obj.transform;
            t.SetParent(room.root.transform, false);
            t.localPosition = new Vector3(x, .08f, z);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        void Put(GameObject template, float x, float z, float yaw = 0)
        {
            var copy = Object.Instantiate(template);
            copy.name = template.name;
            Place(copy, x, z, yaw);
        }
    }
}
