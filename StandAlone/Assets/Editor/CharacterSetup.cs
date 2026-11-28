using System;
using System.Collections.Generic;
using System.Linq;
using Nightfall;
using Nightfall.Editor.Blockbench;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CharacterSetup
{
    public const string DefaultSource = "Assets/Art/Character/Shino.glb";
    const string ProfilePath = "Assets/Resources/ActiveCharacter.asset";
    const string Output = "Assets/Generated/Characters";

    public static CharacterProfile EnsureDefault()
    {
        var current = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
        if (current && current.prefab)
        {
            var animator = PreparedAnimator(current.prefab);
            if (current.controller) return current;
            if (animator && animator.runtimeAnimatorController)
                return Activate(current.prefab);
        }
        return Activate(Prepare(AssetDatabase.LoadAssetAtPath<GameObject>(DefaultSource)));
    }

    public static CharacterProfile PrepareAndSelect(GameObject model) => Activate(Prepare(model));

    public static CharacterProfile Activate(GameObject prepared)
    {
        var animator = PreparedAnimator(prepared);
        if (!animator || !animator.runtimeAnimatorController)
            throw new InvalidOperationException("角色缺少有效的人形动画控制器。");
        var profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
        bool create = !profile;
        if (create) profile = ScriptableObject.CreateInstance<CharacterProfile>();
        if (profile.prefab != prepared)
        {
            if (profile.prefab)
            {
                var saved = SavedSettings(profile.prefab);
                if (saved || profile.leftGripEuler != Vector3.zero || profile.rightGripEuler != Vector3.zero)
                {
                    if (!saved)
                    {
                        saved = ScriptableObject.CreateInstance<CharacterProfile>();
                        AssetDatabase.CreateAsset(saved, SettingsPath(profile.prefab));
                    }
                    saved.leftGripEuler = profile.leftGripEuler;
                    saved.rightGripEuler = profile.rightGripEuler;
                    EditorUtility.SetDirty(saved);
                }
            }
            var next = SavedSettings(prepared);
            profile.leftGripEuler = next ? next.leftGripEuler : Vector3.zero;
            profile.rightGripEuler = next ? next.rightGripEuler : Vector3.zero;
        }
        profile.prefab = prepared;
        profile.controller = animator.runtimeAnimatorController;
        if (create) { EnsureFolder("Assets/Resources"); AssetDatabase.CreateAsset(profile, ProfilePath); }
        else EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static string SettingsPath(GameObject model) => System.IO.Path.ChangeExtension(AssetDatabase.GetAssetPath(model), "grip.asset");

    internal static CharacterProfile SavedSettings(GameObject prepared)
        => AssetDatabase.LoadAssetAtPath<CharacterProfile>(SettingsPath(prepared));

    internal static Animator HumanAnimator(GameObject model) => model ? model.GetComponentsInChildren<Animator>(true)
        .FirstOrDefault(a => a.avatar && a.avatar.isHuman && a.avatar.isValid) : null;

    static bool IsGeneratedPrefab(string path) =>
        path.StartsWith(Output + "/", StringComparison.Ordinal) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);

    static Animator PreparedAnimator(GameObject prefab)
    {
        var animator = HumanAnimator(prefab);
        if (!animator) return animator;
        string path = AssetDatabase.GetAssetPath(prefab);
        if (!IsGeneratedPrefab(path)) return animator;

        var mounts = animator.GetComponent<CharacterWearables>();
        if (animator.runtimeAnimatorController && mounts && mounts.HasMounts) return animator;
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var instance = HumanAnimator(root);
            if (!instance.runtimeAnimatorController)
            {
                var active = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
                instance.runtimeAnimatorController = active && active.prefab == prefab && active.controller
                    ? active.controller
                    : AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterAnimations.ControllerPath);
                if (!instance.runtimeAnimatorController)
                    throw new InvalidOperationException("请恢复角色动画控制器：" + CharacterAnimations.ControllerPath);
                if (PrefabUtility.IsPartOfPrefabInstance(instance))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }
            CharacterWearables.Ensure(instance, root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) throw new InvalidOperationException("角色预制体修复失败：" + path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return HumanAnimator(prefab);
    }

    public static GameObject Prepare(GameObject source, IDictionary<HumanBodyBones,string> overrides = null)
    {
        string path = AssetDatabase.GetAssetPath(source);
        if (!source || string.IsNullOrEmpty(path) || !EditorUtility.IsPersistent(source))
            throw new InvalidOperationException("请选择 Project 中已导入的模型或角色预制体。");
        if (IsGeneratedPrefab(path) && PreparedAnimator(source)) return source;
        if (!source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.sharedMesh))
            throw new InvalidOperationException("模型缺少带骨骼权重的 SkinnedMeshRenderer。");
        string mapping = overrides == null ? "" : string.Join("|", overrides.OrderBy(p=>p.Key).Select(p=>p.Key+"="+p.Value));
        string guid = AssetDatabase.AssetPathToGUID(path);
        bool blockCharacter = source.GetComponentInChildren<BlockCharacterRig>(true);
        bool blockbench = path.EndsWith(".bbmodel", StringComparison.OrdinalIgnoreCase);
        string formatVersion = blockbench ? "bbmodel-2" : blockCharacter ? "block-1" : "4";
        string revision = Hash128.Compute(formatVersion + "|" + AssetDatabase.GetAssetDependencyHash(path) + "|" + mapping).ToString();
        string folder = Output + "/" + guid + "/" + revision;
        string target = folder + "/Character.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(target);
        if (PreparedAnimator(existing)) return existing;

        var prepared = new GameObject("Character");
        try
        {
            var model = Object.Instantiate(source, prepared.transform, false);
            model.name = source.name;
            var animator = HumanAnimator(model);
            if (animator && !animator.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
            if (!model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.sharedMesh && s.bones.Length > 0))
                throw new InvalidOperationException("蒙皮缺少可读取的骨骼，请检查模型 Rig 的 Optimize Game Objects 设置。");
            // Copy the appearance and bones. Third-party character logic belongs to its source project.
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour) behaviour.enabled = false;
            foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var listener in model.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
            foreach (var other in model.GetComponentsInChildren<Animator>(true))
                if (other != animator) Object.DestroyImmediate(other);

            Avatar generated = null;
            if (!animator)
            {
                var map = CharacterSetupBones.Resolve(model, overrides);
                model.transform.rotation = CharacterSetupBones.Facing(map[HumanBodyBones.LeftUpperLeg], map[HumanBodyBones.RightUpperLeg]) * model.transform.rotation;
                AlignArm(map, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, Vector3.left);
                AlignArm(map, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, Vector3.right);
                // Keep the animator transform at unit scale when normalizing the outer model.
                var rig = new GameObject("Humanoid");
                rig.transform.SetParent(prepared.transform,false);
                model.transform.SetParent(rig.transform,true);
                rig.transform.SetParent(null, true);
                try { generated = CharacterSetupBones.Build(rig,map); }
                finally { rig.transform.SetParent(prepared.transform,true); }
                animator = rig.AddComponent<Animator>();
                animator.avatar = generated;
            }
            if (blockCharacter)
            {
                // Auto-built Avatars have an Animator above the original model. Both hand and camera presentation read this marker there.
                foreach (var marker in model.GetComponentsInChildren<BlockCharacterRig>(true))
                    if (marker.gameObject != animator.gameObject) Object.DestroyImmediate(marker);
                var blockRig = animator.GetComponent<BlockCharacterRig>();
                if (!blockRig) blockRig = animator.gameObject.AddComponent<BlockCharacterRig>();
                blockRig.enabled = true;
            }
            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = CharacterAnimations.EnsureController();
            animator.Rebind();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                if (HumanTrait.RequiredBone(i) && !animator.GetBoneTransform((HumanBodyBones)i))
                    throw new InvalidOperationException("Avatar 与模型层级不匹配：缺少 " + (HumanBodyBones)i);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (!left || !right) throw new InvalidOperationException("Avatar 与所选模型层级不匹配：无法读取左右大腿。");
            var animatedRoot = prepared.transform.GetChild(0);
            var visual = new GameObject("Model placement").transform;
            visual.SetParent(prepared.transform, false);
            animatedRoot.SetParent(visual, true);
            visual.rotation = CharacterSetupBones.Facing(left,right) * visual.rotation;
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bounds = PoseBounds(skins);
            if (bounds.size.y <= 0.001f) throw new InvalidOperationException("蒙皮模型高度为零。");
            visual.localScale *= 1.75f / bounds.size.y;
            bounds = PoseBounds(skins);
            visual.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            if (path == DefaultSource) ApplyShinoMaterials(skins);

            EnsureFolder(folder);
            if (generated)
            {
                generated.name = source.name + " Humanoid";
                AssetDatabase.CreateAsset(generated,folder + "/Humanoid.asset");
            }
            CharacterArmMeshes.Prepare(prepared, folder);
            CharacterWearables.Ensure(animator, prepared.transform);
            if (!prepared.GetComponentsInChildren<CharacterArmSkin>(true).Any(s => s.arms))
                throw new InvalidOperationException("没有可显示的手臂三角形，请检查手臂的蒙皮权重。");
            if (blockbench) BlockbenchModelImporter.SavePreparedAppearance(model, folder);
            RunContactBaker.Prepare(prepared);
            var saved = PrefabUtility.SaveAsPrefabAsset(prepared,target);
            if (!saved || !HumanAnimator(saved)) throw new InvalidOperationException("角色预制体保存失败。");
            AssetDatabase.SaveAssets();
            return saved;
        }
        finally { Object.DestroyImmediate(prepared); }
    }

    static void AlignArm(IDictionary<HumanBodyBones,Transform> map, HumanBodyBones arm, HumanBodyBones elbow, HumanBodyBones wrist, Vector3 target)
    {
        Transform upper = map[arm], lower = map[elbow], hand = map[wrist];
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, target) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target) * lower.rotation;
    }

    internal static Bounds PoseBounds(SkinnedMeshRenderer[] skins)
    {
        var baked = new Mesh();
        Bounds bounds = default;
        bool first = true;
        try
        {
            foreach (var skin in skins)
            {
                if (!skin.enabled || !skin.gameObject.activeInHierarchy || !skin.sharedMesh) continue;
                // Unity 6 compensates for the renderer scale with true. TransformPoint
                // can then apply the full local-to-world transform exactly once.
                skin.BakeMesh(baked, true);
                foreach (var vertex in baked.vertices)
                {
                    var world = skin.transform.TransformPoint(vertex);
                    if (first) {bounds = new Bounds(world,Vector3.zero); first = false;}
                    else bounds.Encapsulate(world);
                }
            }
        }
        finally { Object.DestroyImmediate(baked); }
        return bounds;
    }

    static void ApplyShinoMaterials(IEnumerable<SkinnedMeshRenderer> skins)
    {
        foreach (var skin in skins)
            skin.sharedMaterials = skin.sharedMaterials.Select(m => m ?
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Shino_" + m.name.Replace('/', '_') + ".mat") ?? m : null).ToArray();
    }

    internal static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/');
        string parent = path.Substring(0, split);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(split+1));
    }
}



