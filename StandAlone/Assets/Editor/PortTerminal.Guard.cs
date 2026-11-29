using Nightfall;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

internal sealed partial class PortTerminal
{
    public void PlaceGuard(Nightfall.SceneView scene)
    {
        var nav = new GameObject("South shed navigation").AddComponent<NavMeshSurface>();
        nav.transform.position = new Vector3(32, 0, -30);
        nav.collectObjects = CollectObjects.Volume;
        nav.size = new Vector3(56, 8, 48);
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        nav.BuildNavMesh();
        const string path = PortSection.Folder + "/South shed navigation.asset";
        var baked = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (baked)
        {
            nav.RemoveData();
            EditorUtility.CopySerialized(nav.navMeshData, baked);
            nav.navMeshData = baked;
            nav.AddData();
            EditorUtility.SetDirty(baked);
        }
        else AssetDatabase.CreateAsset(nav.navMeshData, path);

        PlaceGuardActor(scene);
    }

    internal void PlaceGuardActor(Nightfall.SceneView scene)
    {
        var root = new GameObject("南仓巡逻守卫");
        root.transform.position = new Vector3(27, .1f, -38);
        var body = new PortSection("Guard uniform", Vector3.zero);
        body.root.transform.SetParent(root.transform, false);
        body.Box(leaf, 0, 1.12f, 0, .47f, .56f, .29f);
        void Zone(BodyRegion region, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var zone = new GameObject(region.ToString());
            zone.layer = LayerMask.NameToLayer("GuardHitZone");
            zone.transform.SetParent(body.root.transform, false);
            zone.transform.localPosition = center;
            zone.transform.localRotation = rotation;
            zone.AddComponent<BoxCollider>().size = size;
            zone.AddComponent<BodyHitZone>().region = region;
        }

        void Arm(Vector3 start, Vector3 end, float width, float depth)
        {
            body.Beam(leaf, start, end, width, depth);
            var delta = end - start;
            Zone(BodyRegion.Limb, (start + end) * .5f, new Vector3(width, delta.magnitude, depth),
                Quaternion.FromToRotation(Vector3.up, delta));
        }

        Zone(BodyRegion.Chest, new Vector3(0, 1.11f, 0), new Vector3(.47f, .60f, .31f), Quaternion.identity);
        Zone(BodyRegion.Head, new Vector3(0, 1.565f, 0), new Vector3(.31f, .38f, .32f), Quaternion.identity);
        body.Box(bark, 0, .86f, 0, .43f, .10f, .31f);
        body.Shape(seal, PrimitiveType.Sphere, new Vector3(0, 1.53f, 0),
            new Vector3(.27f, .34f, .27f), Quaternion.identity);
        body.Shape(leaf, PrimitiveType.Sphere, new Vector3(0, 1.65f, 0),
            new Vector3(.34f, .23f, .34f), Quaternion.identity);
        body.Box(glass, 0, 1.55f, .13f, .22f, .07f, .04f);
        foreach (float x in new[] { -.13f, .13f })
        {
            body.Box(leaf, x, .49f, 0, .18f, .71f, .21f);
            body.Box(seal, x, .12f, .04f, .20f, .21f, .31f);
            var elbow = new Vector3(x * 2f, 1.03f, .07f);
            Zone(BodyRegion.Limb, new Vector3(x, .43f, .02f), new Vector3(.20f, .84f, .31f), Quaternion.identity);
            Arm(new Vector3(x * 1.7f, 1.34f, 0), elbow, .14f, .15f);
            Arm(elbow, new Vector3(.1f, 1.18f, x < 0 ? .36f : .17f), .13f, .13f);
        }
        body.Finish("South shed guard");
        var mount = new GameObject("M4A1").transform;
        mount.SetParent(body.root.transform, false);
        var receiver = GcrRifle.AssembleM4(mount, out var muzzle, out _);
        var nodes = receiver.GetComponentsInChildren<Transform>(true);
        var grip = System.Array.Find(nodes, t => t.name == "REAR_GRIP");
        var barrel = System.Array.Find(nodes, t => t.name == "BARREL");
        mount.rotation = Quaternion.Inverse(Quaternion.LookRotation(muzzle.position - barrel.position, root.transform.up));
        mount.position += body.root.transform.TransformPoint(new Vector3(.1f, 1.2f, .17f)) - grip.position;
        muzzle.rotation = root.transform.rotation;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2.4f;
        agent.radius = .3f;
        agent.height = 1.76f;
        agent.stoppingDistance = .22f;
        var guard = root.AddComponent<HarborGuard>();
        guard.scene = scene;
        guard.shotSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GcrTrial/WeaponSounds/m4a1_fire.ogg");
        guard.model = body.root.transform;
        guard.muzzle = muzzle;
        guard.target = scene.player.GetComponent<CharacterController>();
        guard.patrol = new[] { new Vector3(27, .1f, -22), new Vector3(34, .1f, -28), root.transform.position };
    }
}
