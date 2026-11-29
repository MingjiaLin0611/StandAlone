using UnityEditor;
using UnityEngine;

internal sealed partial class PortTerminal
{
    void FreightStaging()
    {
        var staging = new GameObject("Freight staging").transform;
        var lumber = LumberBundle();
        var pipes = PipeCradle();
        var wrapped = WrappedFreight();
        var pallet = new PortSection("Empty pallet", Vector3.zero);
        Pallet(pallet);
        pallet.Finish("Empty stevedore pallet");

        // Each load is a separate visible handling unit with a collider for its footprint.
        void Place(GameObject template, float x, float y, float z, float yaw)
        {
            var copy = Object.Instantiate(template, new Vector3(x,y,z), Quaternion.Euler(0,yaw,0), staging);
            copy.name = template.name;
        }
        for (int row = 0; row < 3; row++)
        for (int bay = 0; bay < 4; bay++)
        {
            float x = -37 + bay * 6.4f;
            float z = -59 + row * 4;
            Place(lumber, x, 0, z, 90);
            if ((row + bay) % 3 != 0) Place(lumber, x, .96f, z, 90);
        }
        for (int row = 0; row < 2; row++)
        for (int bay = 0; bay < 5; bay++)
            Place(pipes, -37 + row * 4, 0, -33 + bay * 7.8f, 0);
        // North export apron and the rear of the north transit shed.
        for (int row = 0; row < 3; row++)
        for (int bay = 0; bay < 5; bay++)
        {
            float x = -35 + bay * 3.5f;
            float z = 51 + row * 3.2f;
            Place(wrapped, x, 0, z, 90);
            if ((row + bay) % 3 == 0) Place(wrapped, x, 1.55f, z, 90);
        }
        for (int bay = 0; bay < 4; bay++)
        {
            Place(wrapped, 46, .06f, 26 + bay * 3, 0);
            Place(lumber, 35 + bay * 3.2f, 0, 49, 0);
        }
        foreach (var corner in new[] { new Vector2(-18,-44), new Vector2(-22,-44),
            new Vector2(-20,62), new Vector2(14,28), new Vector2(15,-53), new Vector2(-41,22) })
            for (int layer = 0; layer < 4; layer++)
                Place(pallet.root, corner.x, layer*.2f, corner.y, layer%2 == 0 ? 0 : 3);

        foreach (var template in new[] { lumber, pipes, wrapped, pallet.root })
            Object.DestroyImmediate(template);
        PlaceVehicle("forklift", "Forklift", staging, -31, -43, -55);
        PlaceVehicle("forklift", "Forklift", staging, 15, 18, 135);
        PlaceVehicle("yard_tractor", "Terminal tractor", staging, -13, 55, 12);
        PlaceVehicle("yard_tractor", "Terminal tractor", staging, -23, -36, 164);
    }

    GameObject LumberBundle()
    {
        var p = new PortSection("Banded sawn timber", Vector3.zero, freightTimber);
        foreach (float z in new[] { -1.6f, 1.6f })
            p.Box(freightTimber, 0, .08f, z, 1.85f, .16f, .24f);
        for (int layer = 0; layer < 5; layer++)
        for (int board = 0; board < 5; board++)
            p.Box(freightTimber, (board-2)*.35f, .24f+layer*.16f, 0, .336f, .153f, 5.1f);
        foreach (float z in new[] { -1.58f, 0, 1.58f })
        {
            p.Box(steel, 0, .958f, z, 1.75f, .016f, .065f);
            foreach (int side in new[] { -1, 1 })
                p.Box(steel, side*.872f, .56f, z, .012f, .8f, .065f);
        }
        p.Collider(new Vector3(0,.48f,0),new Vector3(1.77f,.96f,5.1f));
        p.Finish("Banded lumber load");
        return p.root;
    }

    GameObject PipeCradle()
    {
        var p = new PortSection("Steel pipe cradle", Vector3.zero, freightTimber);
        var axle = Quaternion.Euler(90,0,0);
        foreach (float z in new[] { -1.85f, 1.85f })
        {
            p.Box(freightTimber, 0,.12f,z,2.5f,.24f,.32f);
            foreach (int side in new[] { -1, 1 })
                p.Box(ochre, side*1.18f,.64f,z,.10f,1.15f,.12f);
        }
        for (int layer = 0; layer < 2; layer++)
        for (int pipe = 0; pipe < 4-layer; pipe++)
        {
            float x = (pipe-1.5f+layer*.5f)*.56f;
            float y = .52f+layer*.49f;
            p.Shape(zinc,PrimitiveType.Cylinder,new Vector3(x,y,0),new Vector3(.55f,2.7f,.55f),axle);
            foreach (int end in new[] { -1, 1 })
                p.Shape(seal,PrimitiveType.Cylinder,new Vector3(x,y,end*2.701f),new Vector3(.49f,.003f,.49f),axle);
        }
        p.Collider(new Vector3(0,.63f,0), new Vector3(2.3f,1.26f,5.4f));
        p.Finish("Galvanized pipe load");
        return p.root;
    }

    GameObject WrappedFreight()
    {
        var p = new PortSection("Covered export pallet", Vector3.zero, freightTimber);
        Pallet(p);
        var canvas = Paint("Tarpaulin bottle green", "526E68", .34f);
        p.Box(canvas,0,.86f,0,1.94f,1.32f,1.35f,true);
        p.Box(canvas,0,1.50f,0,2,.1f,1.40f);
        foreach (float x in new[] { -.60f,.60f })
        {
            p.Box(ochre,x,1.55f,0,.055f,.012f,1.41f);
            foreach (int side in new[] { -1,1 })
                p.Box(ochre,x,.88f,side*.684f,.055f,1.34f,.015f);
        }
        p.Box(ivory,0,1.11f,-.686f,.32f,.24f,.02f);
        p.Finish("Strapped export pallet");
        return p.root;
    }

    static void PlaceVehicle(string asset, string name, Transform parent, float x, float z, float yaw)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Port/" + asset + ".glb");
        if (!source) throw new System.IO.FileNotFoundException(asset);
        var vehicle = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        var meshes = vehicle.GetComponentsInChildren<MeshRenderer>();
        var bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        var box = vehicle.AddComponent<BoxCollider>();
        box.center = vehicle.transform.InverseTransformPoint(bounds.center);
        box.size = bounds.size;
        vehicle.name = name;
        vehicle.transform.SetPositionAndRotation(new Vector3(x,-bounds.min.y,z), Quaternion.Euler(0,yaw,0));
        PrefabUtility.RecordPrefabInstancePropertyModifications(vehicle.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(vehicle);
    }
}
