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

        var root = new GameObject("南仓巡逻守卫");
        root.transform.position = new Vector3(27, .1f, -38);
        var body = new PortSection("Guard uniform", Vector3.zero);
        body.root.transform.SetParent(root.transform, false);
        body.Box(leaf, 0, 1.12f, 0, .47f, .56f, .29f);
        body.Box(seal, 0, 1.16f, .10f, .42f, .39f, .16f);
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
            body.Beam(leaf, new Vector3(x * 1.7f, 1.34f, 0), elbow, .14f, .15f);
            body.Beam(leaf, elbow, new Vector3(.1f, 1.18f, x < 0 ? .36f : .17f), .13f, .13f);
        }
        body.Box(steel, .1f, 1.21f, .26f, .08f, .13f, .48f);
        body.Box(seal, .1f, 1.23f, .54f, .05f, .05f, .20f);
        body.Finish("South shed guard");
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(body.root.transform, false);
        muzzle.localPosition = new Vector3(.1f, 1.23f, .65f);
        var collider = root.AddComponent<CapsuleCollider>();
        collider.height = 1.76f;
        collider.radius = .27f;
        collider.center = Vector3.up * .88f;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2.4f;
        agent.radius = .3f;
        agent.height = 1.76f;
        agent.stoppingDistance = .22f;
        var guard = root.AddComponent<HarborGuard>();
        guard.scene = scene;
        guard.model = body.root.transform;
        guard.muzzle = muzzle;
        guard.target = scene.player.GetComponent<CharacterController>();
        guard.patrol = new[] { new Vector3(27, .1f, -22), new Vector3(34, .1f, -28), root.transform.position };
    }
}
