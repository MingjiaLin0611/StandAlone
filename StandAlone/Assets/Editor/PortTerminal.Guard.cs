using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using Nightfall;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

internal sealed partial class PortTerminal
{
    static void BakePortNavigation()
    {
        var nav = new GameObject("Port navigation").AddComponent<NavMeshSurface>();
        nav.collectObjects = CollectObjects.Volume;
        nav.center = new Vector3(38, 1, 0);
        nav.size = new Vector3(196, 8, 144);
        nav.layerMask = LayerMask.GetMask("Default");
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        nav.BuildNavMesh();
        const string path = PortSection.Folder + "/Port navigation.asset";
        var baked = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (baked)
        {
            nav.RemoveData();
            var fresh = nav.navMeshData;
            EditorUtility.CopySerialized(fresh, baked);
            nav.navMeshData = baked;
            Object.DestroyImmediate(fresh);
            nav.AddData();
            EditorUtility.SetDirty(baked);
        }
        else AssetDatabase.CreateAsset(nav.navMeshData, path);
    }

    public static void RefreshGuardInTestMap()
    {
        var map = EditorSceneManager.OpenScene(SceneCatalog.TestMap.AssetPath);
        var scene = Object.FindFirstObjectByType<Nightfall.SceneView>();
        foreach (var guard in Object.FindObjectsByType<HarborGuard>(FindObjectsSortMode.None))
            Object.DestroyImmediate(guard.gameObject);
        foreach (var nav in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
            if (nav.name == "Port navigation" || nav.name == "South shed navigation")
                Object.DestroyImmediate(nav.gameObject);
        new PortTerminal().PlaceGuards(scene);
        EditorSceneManager.MarkSceneDirty(map);
        EditorSceneManager.SaveScene(map);
        AssetDatabase.SaveAssets();
    }

    // Every guard uses the same actor and owns its own patrol, detection state and dropped inventory.
    public void PlaceGuards(Nightfall.SceneView scene)
    {
        BakePortNavigation();
        var prefab = BuildGuardPrefab();
        var player = scene.player.GetComponent<CharacterController>();
        if (!NavMesh.SamplePosition(scene.player.transform.position, out var entrance, 2f, NavMesh.AllAreas))
            throw new System.InvalidOperationException("Player spawn is outside the port NavMesh.");

        void Patrol(string name, string district, params Vector2[] points)
        {
            var route = points.Select(p => ReachablePatrolPoint(p, entrance.position, name)).ToArray();
            var parent = district == null ? null : GameObject.Find(district).transform;
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            root.name = name;
            root.transform.SetPositionAndRotation(route[0], Quaternion.LookRotation(route[1] - route[0], Vector3.up));
            var guard = root.GetComponent<HarborGuard>();
            guard.scene = scene;
            guard.target = player;
            guard.patrol = route.Skip(1).Append(route[0]).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        }

        Patrol("南仓巡逻守卫", null, new(27, -38), new(27, -22), new(34, -28), new(39, -40));
        Patrol("码头补给巡逻守卫", null, new(-30.5f, -23), new(-30.5f, -31), new(-12, -30), new(-18, -27));
        Patrol("堆场巡逻守卫", null, new(-28, -9), new(-31, 10), new(-21, 13), new(-20, -12));
        Patrol("北港巡逻守卫", null, new(-10, 45), new(6, 45), new(22, 39), new(27, 36));
        Patrol("通道巡逻守卫", null, new(15, -10), new(17, 7), new(9, -6));
        Patrol("办公区巡逻守卫", "Port offices", new(77, -40), new(75, -39), new(81, -40), new(76.8f, -43), new(78, -48), new(76.8f, -43));
        Patrol("装卸区巡逻守卫", "Loading apron", new(76, 9.8f), new(81.5f, 11.4f), new(71.6f, 10.8f), new(71, -1));
        Patrol("保税仓巡逻守卫", "Bonded warehouse", new(116, 12), new(116, 1), new(116, 21));
        Patrol("停车场巡逻守卫", "Fleet parking", new(115, -54), new(104, -54), new(122, -54), new(129, -47));
        Patrol("补给区巡逻守卫", "Supply depot", new(95, 44), new(82, 44), new(111, 44));
    }

    static Vector3 ReachablePatrolPoint(Vector2 point, Vector3 entrance, string name)
    {
        var desired = new Vector3(point.x, .1f, point.y);
        var path = new NavMeshPath();
        if (NavMesh.SamplePosition(desired, out var sample, 2f, NavMesh.AllAreas) &&
            Mathf.Abs(sample.position.y - desired.y) < .65f &&
            NavMesh.CalculatePath(entrance, sample.position, NavMesh.AllAreas, path) &&
            path.status == NavMeshPathStatus.PathComplete)
            return sample.position;
        throw new System.InvalidOperationException($"{name} patrol point {desired} is unreachable from the port entrance.");
    }

    GameObject BuildGuardPrefab()
    {
        var root = new GameObject("Harbor guard");
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2.4f;
        agent.radius = .3f;
        agent.height = 1.76f;
        agent.stoppingDistance = .22f;
        var guard = root.AddComponent<HarborGuard>();
        guard.shotSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GcrTrial/WeaponSounds/m4a1_fire.ogg");

        var character = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Characters/BlockSaki/Character.prefab");
        var body = (GameObject)PrefabUtility.InstantiatePrefab(character, root.transform);
        guard.model = body.transform;
        var animator = body.GetComponent<Animator>();
        animator.runtimeAnimatorController = Resources.Load<AnimatorOverrideController>("ArmedLocomotion");
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Character/BlockSaki/Harbor Uniform.mat");
        PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
        AddGuardZones(skin);

        var mount = new GameObject("M4A1").transform;
        mount.SetParent(body.transform, false);
        var receiver = GcrRifle.AssembleM4(mount, out var muzzle, out _);
        var nodes = receiver.GetComponentsInChildren<Transform>(true);
        Transform Node(string name) => nodes.Single(t => t.name == name);
        mount.rotation = root.transform.rotation *
            Quaternion.Inverse(Quaternion.LookRotation(muzzle.position - Node("BARREL").position, root.transform.up));
        var rearGrip = Node("REAR_GRIP");
        mount.position += body.transform.TransformPoint(new Vector3(.065f, 1.22f, .17f)) - rearGrip.position;
        muzzle.rotation = root.transform.rotation;
        guard.muzzle = muzzle;

        var view = body.AddComponent<HarborGuardView>();
        var grip = body.AddComponent<CharacterGrip>();
        grip.leftWrist = grip.rightWrist = mount;
        view.mount = mount;
        view.receiver = receiver;
        view.rearGrip = rearGrip;
        view.firingPalm = Node("INNER_R").Find("R_MALE");
        view.supportPalm = Node("HANDGUARD").GetComponentsInChildren<Transform>().Single(t => t.name == "L_MALE");
        var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/GcrTrial/m4a1_main.glb").OfType<AnimationClip>();
        view.basePose = clips.Single(c => c.name == "base");
        view.firePose = clips.Single(c => c.name == "shoot");
        PlaceGuardLootBox(guard);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PortSection.Folder + "/Harbor guard.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Each section of BlockSaki is a rigid cuboid weighted to one joint.
    // Build the collider in that joint's bind space so it follows the visible surface.
    static void AddGuardZones(SkinnedMeshRenderer skin)
    {
        var mesh = skin.sharedMesh;
        var vertices = mesh.vertices;
        var weights = mesh.boneWeights;
        var bind = mesh.bindposes;
        var parts = new Dictionary<int, Bounds>();
        for (int i = 0; i < vertices.Length; i++)
        {
            int bone = weights[i].boneIndex0;
            var point = bind[bone].MultiplyPoint3x4(vertices[i]);
            if (!parts.TryGetValue(bone, out var bounds)) bounds = new Bounds(point, Vector3.zero);
            else bounds.Encapsulate(point);
            parts[bone] = bounds;
        }
        var bones = skin.bones;
        foreach (var part in parts)
        {
            var bone = bones[part.Key];
            var hit = new GameObject("Hit zone");
            hit.transform.SetParent(bone, false);
            hit.layer = LayerMask.NameToLayer("GuardHitZone");
            var box = hit.AddComponent<BoxCollider>();
            box.center = part.Value.center;
            box.size = part.Value.size;
            hit.AddComponent<BodyHitZone>().region = bone.name switch
            {
                "Head" => BodyRegion.Head,
                "Spine" => BodyRegion.Chest,
                _ => BodyRegion.Limb
            };
        }
    }
}
