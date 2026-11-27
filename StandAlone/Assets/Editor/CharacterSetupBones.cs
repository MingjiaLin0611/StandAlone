using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

internal static class CharacterSetupBones
{
    static readonly Dictionary<string, string> Japanese = new Dictionary<string, string> {
        {"Hips","下半身"}, {"Spine","上半身"}, {"Chest","上半身2"}, {"UpperChest","上半身3"},
        {"Neck","首"}, {"Head","頭"}, {"Shoulder","肩"}, {"UpperArm","腕"}, {"LowerArm","ひじ"},
        {"Hand","手首"}, {"UpperLeg","足"}, {"LowerLeg","ひざ"}, {"Foot","足首"}, {"Toes","つま先"}, {"Eye","目"}
    };
    static string Normal(string value) => value.Normalize(NormalizationForm.FormKC).Replace(" ", "").ToLowerInvariant();

    static IEnumerable<string> Names(HumanBodyBones bone)
    {
        string name = bone.ToString();
        string side = name.StartsWith("Left") ? "Left" : name.StartsWith("Right") ? "Right" : "";
        string part = name.Substring(side.Length);
        string prefix = side == "Left" ? "左" : side == "Right" ? "右" : "";
        string bip = "J_Bip_" + (side == "" ? "C" : side.Substring(0, 1)) + "_";
        yield return name;
        yield return bip + (part == "Toes" ? "ToeBase" : part);
        if (Japanese.TryGetValue(part, out var jp))
        {
            yield return prefix + jp;
            if (part == "LowerArm") yield return prefix + "肘";
            if (part == "LowerLeg") yield return prefix + "膝";
            if (part == "Toes") { yield return prefix + "爪先"; yield return prefix + "つま先EX"; }
            if (part == "UpperLeg" || part == "LowerLeg" || part == "Foot") yield return prefix + jp + "D";
        }
        var fingers = new[]{"Thumb","Index","Middle","Ring","Little"};
        var jpFingers = new[]{"親指","人指","中指","薬指","小指"};
        var joints = new[]{"Proximal","Intermediate","Distal"};
        for (int i = 0; i < fingers.Length; i++)
        for (int j = 0; j < joints.Length; j++)
        {
            if (part != fingers[i] + joints[j]) continue;
            yield return bip + fingers[i] + (j + 1);
            yield return prefix + jpFingers[i] + (i == 0 ? j : j + 1);
            if (i == 1) yield return prefix + "人差指" + (j + 1);
        }
    }

    internal static Dictionary<HumanBodyBones, Transform> Resolve(GameObject model, IDictionary<HumanBodyBones,string> overrides)
    {
        var transforms = model.GetComponentsInChildren<Transform>(true);
        var result = new Dictionary<HumanBodyBones, Transform>();
        var errors = new List<string>();
        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
        {
            var bone = (HumanBodyBones)i;
            Transform chosen = null;
            if (overrides != null && overrides.TryGetValue(bone, out string path))
            {
                chosen = model.transform.Find(path);
                if (!chosen) errors.Add(bone + " 路径不存在：" + path);
            }
            else
            {
                var names = new HashSet<string>(Names(bone).Select(Normal));
                var matches = transforms.Where(t => names.Contains(Normal(t.name))).ToArray();
                if (matches.Length > 1) errors.Add(bone + " 有多个候选，请手动选择：" + string.Join(", ", matches.Select(t => t.name)));
                else if (matches.Length == 1) chosen = matches[0];
            }
            if (chosen) result.Add(bone,chosen);
            else if (HumanTrait.RequiredBone(i)) errors.Add("缺少 " + bone + "（" + Names(bone).Last() + "）");
        }
        if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
        if (result.Values.Distinct().Count() != result.Count) throw new InvalidOperationException("多个关节使用同一骨骼，请核对映射。");
        return result;
    }

    internal static Quaternion Facing(Transform left, Transform right)
    {
        Vector3 lateral = Vector3.ProjectOnPlane(right.position - left.position, Vector3.up);
        if (lateral.sqrMagnitude < 1e-8f) throw new InvalidOperationException("左右腿根重合，请核对姿势。");
        return Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(lateral, Vector3.up), Vector3.up));
    }

    internal static Avatar Build(GameObject root, Dictionary<HumanBodyBones,Transform> map)
    {
        var hips = map[HumanBodyBones.Hips];
        var spine = map[HumanBodyBones.Spine];
        // Standard MMD uses sibling upper/lower body pivots. Preserve the bind pose in world space.
        if (!spine.IsChildOf(hips) && !hips.IsChildOf(spine)) spine.SetParent(hips, true);
        var boneSet = new HashSet<Transform>();
        foreach (var pair in map)
            for (var t = pair.Value; t; t = t.parent)
            {
                boneSet.Add(t);
                if (t == root.transform) break;
            }
        var skeleton = root.GetComponentsInChildren<Transform>(true).Where(boneSet.Contains).ToArray();
        // AvatarBuilder identifies bones by name, including their intermediate parents.
        var used = new HashSet<string>();
        foreach (var t in skeleton)
        {
            var original = t.name;
            int suffix = 0;
            while (!used.Add(t.name)) t.name = original + "_" + ++suffix;
        }
        var human = map.Select(pair => new HumanBone {
            boneName = pair.Value.name, humanName = HumanTrait.BoneName[(int)pair.Key],
            limit = new HumanLimit { useDefaultValues = true }
        }).ToArray();
        var avatar = AvatarBuilder.BuildHumanAvatar(root, new HumanDescription {
            skeleton = skeleton.Select(t => new SkeletonBone {name=t.name, position=t.localPosition, rotation=t.localRotation, scale=t.localScale}).ToArray(),
            human = human, armStretch=.05f, legStretch=.05f, upperArmTwist=.5f, lowerArmTwist=.5f,
            upperLegTwist=.5f, lowerLegTwist=.5f, hasTranslationDoF=false
        });
        if (!avatar || !avatar.isHuman || !avatar.isValid)
        {
            if (avatar) UnityEngine.Object.DestroyImmediate(avatar);
            throw new InvalidOperationException("Humanoid Avatar 无效，请核对骨骼层级、左右映射及参考姿势。");
        }
        return avatar;
    }
}
