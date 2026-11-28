using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Bone = UnityEngine.HumanBodyBones;

public static class BlockCharacterBuilder
{
    const string SkinPath = "Assets/Art/Character/BlockSaki/SakiSkin.png";
    const string Output = "Assets/Generated/Characters";
    internal const float Unit = 1.75f / 32f;

    [MenuItem("StandAlone/方块角色/生成并使用方块 Saki")]
    public static void SelectSaki()
    {
        CharacterSetup.Activate(Build(SkinPath, false, true));
    }

    [MenuItem("Assets/StandAlone/从皮肤生成并使用角色/经典手臂 (4 px)")]
    static void SelectClassic() => SelectSkin(false);

    [MenuItem("Assets/StandAlone/从皮肤生成并使用角色/纤细手臂 (3 px)")]
    static void SelectSlim() => SelectSkin(true);

    [MenuItem("Assets/StandAlone/从皮肤生成并使用角色/经典手臂 (4 px)", true)]
    [MenuItem("Assets/StandAlone/从皮肤生成并使用角色/纤细手臂 (3 px)", true)]
    static bool SelectedPng() => Selection.activeObject &&
        AssetDatabase.GetAssetPath(Selection.activeObject).EndsWith(".png", StringComparison.OrdinalIgnoreCase);

    static void SelectSkin(bool slim)
    {
        var prefab = Build(AssetDatabase.GetAssetPath(Selection.activeObject), slim);
        CharacterSetup.Activate(prefab);
        Selection.activeObject = prefab;
    }

    // Build independently of selection so a content pipeline can prepare several skins at once.
    public static GameObject Build(string pngPath, bool slim, bool builtInSaki = false)
    {
        if (builtInSaki && (pngPath != SkinPath || slim))
            throw new ArgumentException("内置 Saki 使用经典四像素手臂皮肤。", nameof(pngPath));
        string folder = builtInSaki ? Output + "/BlockSaki" :
            Output + "/" + AssetDatabase.AssetPathToGUID(pngPath) + (slim ? "/Slim" : "/Classic");
        var texture = ImportSkin(pngPath, folder);
        var root = new GameObject("Character");
        try
        {
            var map = MakeSkeleton(root.transform, slim, builtInSaki);
            var avatar = CharacterSetupBones.Build(root, map);
            var mesh = BlockSkinMesh.Build(map, root.transform, slim, builtInSaki, out var bones);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("缺少 URP Lit 着色器。");
            var material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0);
            material = Save(material, folder + "/Skin.mat");
            Material[] materials = { material };
            if (!builtInSaki)
            {
                var layer = new Material(material);
                layer.SetFloat("_Surface", 1);
                layer.SetFloat("_BlendModePreserveSpecular", 0);
                layer.SetFloat("_AlphaClip", 1);
                layer.SetFloat("_Cutoff", .001f);
                BaseShaderGUI.SetupMaterialBlendMode(layer);
                layer.SetShaderPassEnabled("ShadowCaster", false);
                materials = new[] { material, Save(layer, folder + "/SkinLayer.mat") };
            }

            var surface = new GameObject("Skin");
            surface.transform.SetParent(root.transform, false);
            var skin = surface.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = SaveBlockMesh(mesh, folder + "/Body.asset");
            skin.sharedMaterials = materials;
            skin.bones = bones;
            skin.rootBone = root.transform;
            skin.updateWhenOffscreen = true;

            root.AddComponent<BlockCharacterRig>();
            var animator = root.AddComponent<Animator>();
            animator.avatar = Save(avatar, folder + "/Humanoid.asset");
            animator.runtimeAnimatorController = CharacterAnimations.EnsureController();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            CharacterWearables.Ensure(animator, root.transform);
            CharacterArmMeshes.Prepare(root, folder, SaveBlockMesh);
            var marker = skin.GetComponent<CharacterArmSkin>();
            if (!marker || !marker.arms)
                throw new InvalidOperationException("未生成第一人称手臂。");
            if (!builtInSaki) FitFirstPersonArms(marker.arms, slim);
            RunContactBaker.Prepare(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Character.prefab");
            if (!prefab) throw new IOException("无法保存方块角色预制体：" + folder);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Mesh SaveBlockMesh(Mesh mesh, string path)
    {
        mesh.name = Path.GetFileNameWithoutExtension(path);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        // Keep existing asset references. CopySerialized can leave the old native
        // vertex/index buffers active until reload when the generated topology changes.
        existing.Clear(false);
        existing.indexFormat = mesh.indexFormat;
        existing.vertices = mesh.vertices;
        existing.normals = mesh.normals;
        existing.uv = mesh.uv;
        existing.bindposes = mesh.bindposes;
        existing.boneWeights = mesh.boneWeights;
        existing.subMeshCount = mesh.subMeshCount;
        for (int i = 0; i < mesh.subMeshCount; i++)
            existing.SetTriangles(mesh.GetTriangles(i), i, false);
        existing.bounds = mesh.bounds;
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    static void FitFirstPersonArms(Mesh arms, bool slim)
    {
        // External PNGs keep canonical full-body proportions. Saki already has these
        // arm proportions in the shared full-body mesh.
        var points = arms.vertices;
        foreach (int i in arms.triangles.Distinct())
            points[i] = BlockCharacterShape.Arm(points[i] / Unit, slim ? 3 : 4) * Unit;
        arms.vertices = points;
        arms.RecalculateNormals();
        arms.RecalculateBounds();
        EditorUtility.SetDirty(arms);
    }

    static T Save<T>(T value, string path) where T : Object
    {
        value.name = Path.GetFileNameWithoutExtension(path);
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }
        EditorUtility.CopySerialized(value, existing);
        Object.DestroyImmediate(value);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Texture2D ImportSkin(string path, string folder)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            AssetImporter.GetAtPath(path) is not TextureImporter importer)
            throw new ArgumentException("请选择已导入的现代 Minecraft 皮肤 PNG。");
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != height || width < 64 || width % 64 != 0)
            throw new ArgumentException("皮肤必须为 64×64 或等比例整数倍的现代方形皮肤。");

        // Sample the original pixels independently of any sprite slicing, compression or filtering used elsewhere.
        CharacterSetup.EnsureFolder(folder);
        string target = folder + "/Pixels.asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        bool creating = !texture;
        if (creating) texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Skin pixels" };
        if (!texture.LoadImage(File.ReadAllBytes(path)))
        {
            if (creating) Object.DestroyImmediate(texture);
            throw new InvalidDataException("无法读取皮肤 PNG：" + path);
        }
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        if (creating) AssetDatabase.CreateAsset(texture, target);
        else EditorUtility.SetDirty(texture);
        return texture;
    }

    internal static float ShoulderX(int width) => 4 + width * .5f;
    internal const float ShoulderY = 22.5f;
    internal const float ArmPivotRow = 23.5f;
    internal const float ElbowRow = 18f;
    internal const float WristRow = 14.3f;

    static Dictionary<Bone, Transform> MakeSkeleton(Transform root, bool slim, bool builtInSaki)
    {
        var map = new Dictionary<Bone, Transform>();
        Transform Add(Bone id, Transform parent, float x, float y, float z = 0)
        {
            var t = new GameObject(id.ToString()).transform;
            t.SetParent(parent, false);
            var point = new Vector3(x, y, z);
            t.position = (builtInSaki ? BlockCharacterShape.Saki(id, point, slim ? 3 : 4) : point) * Unit;
            map.Add(id, t);
            return t;
        }

        var hips = Add(Bone.Hips, root, 0, 12);
        var spine = Add(Bone.Spine, hips, 0, 15);
        var chest = Add(Bone.Chest, spine, 0, 19);
        var upperChest = Add(Bone.UpperChest, chest, 0, 21);
        var neck = Add(Bone.Neck, upperChest, 0, 23.6f);
        Add(Bone.Head, neck, 0, 24.5f);
        foreach (bool right in new[] { false, true })
        {
            int sign = right ? 1 : -1;
            float sh = ShoulderX(slim ? 3 : 4);
            float elbow = sh + ArmPivotRow - ElbowRow;
            float wrist = sh + ArmPivotRow - WristRow;
            var shoulder = Add(right ? Bone.RightShoulder : Bone.LeftShoulder, upperChest, sign * 2, ShoulderY);
            var arm = Add(right ? Bone.RightUpperArm : Bone.LeftUpperArm, shoulder, sign * sh, ShoulderY);
            var forearm = Add(right ? Bone.RightLowerArm : Bone.LeftLowerArm, arm, sign * elbow, ShoulderY);
            var hand = Add(right ? Bone.RightHand : Bone.LeftHand, forearm, sign * wrist, ShoulderY);
            // The solid hand is attached at the wrist. Humanoid finger landmarks also give
            // the grip solver a palm plane and a point of contact inside the mitten.
            int thumb = (int)(right ? Bone.RightThumbProximal : Bone.LeftThumbProximal);
            for (int finger = 0; finger < 5; finger++)
            {
                var parent = hand;
                for (int joint = 0; joint < 3; joint++)
                {
                    float x = wrist + (finger == 0 ? .30f : 1.10f) + joint * .45f;
                    float z = finger == 0 ? 1.2f + joint * .17f : 1.05f - (finger - 1) * .7f;
                    parent = Add((Bone)(thumb + finger * 3 + joint), parent, sign * x,
                        ShoulderY - (finger == 0 ? .35f : .08f), z);
                }
            }
            var thigh = Add(right ? Bone.RightUpperLeg : Bone.LeftUpperLeg, hips, sign * 2, 12);
            var shin = Add(right ? Bone.RightLowerLeg : Bone.LeftLowerLeg, thigh, sign * 2, 6, .12f);
            var foot = Add(right ? Bone.RightFoot : Bone.LeftFoot, shin, sign * 2, 1.7f);
            Add(right ? Bone.RightToes : Bone.LeftToes, foot, sign * 2, .6f, 1.7f);
        }
        return map;
    }
}
