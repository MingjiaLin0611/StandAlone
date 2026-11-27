using System.Collections.Generic;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEngine;

public static class CharacterArmMeshes
{
    public static void Prepare(GameObject preparedRoot, string generatedFolder)
        => Prepare(preparedRoot, generatedFolder, Save);

    internal static void Prepare(GameObject preparedRoot, string generatedFolder, System.Func<Mesh, string, Mesh> save)
    {
        var animator = preparedRoot.GetComponentsInChildren<Animator>(true)
            .First(a => a.avatar && a.avatar.isValid && a.avatar.isHuman);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        int index = 0;
        foreach (var skin in preparedRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string path = generatedFolder + "/Arms" + index++ + ".asset";
            var source = skin.sharedMesh;
            if (!source || skin.bones.Length == 0) continue;
            var belongs = skin.bones.Select(b => b && (b.IsChildOf(left) || b.IsChildOf(right))).ToArray();
            var counts = source.GetBonesPerVertex();
            var weights = source.GetAllBoneWeights();
            var armVertex = new bool[source.vertexCount];
            int cursor = 0;
            for (int v = 0; v < counts.Length; v++)
            {
                float weight = 0;
                for (int j = 0; j < counts[v]; j++)
                {
                    var influence = weights[cursor++];
                    if (influence.boneIndex < belongs.Length && belongs[influence.boneIndex]) weight += influence.weight;
                }
                armVertex[v] = weight > .6f;
            }
            if (!armVertex.Any(a => a)) continue;
            var mesh = Object.Instantiate(source);
            int kept = 0;
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var triangles = source.GetTriangles(sub);
                var selected = new List<int>();
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    if (!armVertex[triangles[t]] || !armVertex[triangles[t + 1]] || !armVertex[triangles[t + 2]]) continue;
                    selected.Add(triangles[t]); selected.Add(triangles[t + 1]); selected.Add(triangles[t + 2]);
                }
                mesh.SetTriangles(selected, sub);
                kept += selected.Count;
            }
            if (kept == 0) { Object.DestroyImmediate(mesh); continue; }
            mesh.name = source.name + " (first person)";
            var marker = skin.GetComponent<CharacterArmSkin>();
            if (!marker) marker = skin.gameObject.AddComponent<CharacterArmSkin>();
            marker.arms = save(mesh, path);
        }
    }

    static Mesh Save(Mesh mesh, string path)
    {
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved) { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); }
        else { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
        return saved;
    }
}
