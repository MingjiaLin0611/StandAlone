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

    public static void RefreshGuardInTestMap()
    {
        var map = EditorSceneManager.OpenScene(SceneCatalog.TestMap.AssetPath);
        var scene = Object.FindFirstObjectByType<Nightfall.SceneView>();
        var oldGuard = Object.FindFirstObjectByType<HarborGuard>();
        if (oldGuard) Object.DestroyImmediate(oldGuard.gameObject);
        new PortTerminal().PlaceGuardActor(scene);
        EditorSceneManager.MarkSceneDirty(map);
        EditorSceneManager.SaveScene(map);
    }

    internal void PlaceGuardActor(Nightfall.SceneView scene)
    {
        var root = new GameObject("南仓巡逻守卫");
        root.transform.position = new Vector3(27, .1f, -38);
        var agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 2.4f;
        agent.radius = .3f;
        agent.height = 1.76f;
        agent.stoppingDistance = .22f;
        var guard = root.AddComponent<HarborGuard>();
        guard.scene = scene;
        guard.shotSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GcrTrial/WeaponSounds/m4a1_fire.ogg");
        guard.target = scene.player.GetComponent<CharacterController>();
        guard.patrol = new[] { new Vector3(27, .1f, -22), new Vector3(34, .1f, -28), root.transform.position };

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Characters/BlockSaki/Character.prefab");
        var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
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
