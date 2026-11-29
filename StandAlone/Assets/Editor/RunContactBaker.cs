using Nightfall;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class RunContactBaker
{
    [MenuItem("StandAlone/Animation/Calibrate prepared run contacts")]
    public static void Rebuild()
    {
        foreach (string guid in AssetDatabase.FindAssets("Character t:Prefab", new[] { "Assets/Generated/Characters" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!Prepare(root)) continue;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    public static bool Prepare(GameObject root)
    {
        var actor = root.GetComponentInChildren<Animator>();
        if (!actor || !actor.isHuman) return false;
        var l = FindSole(root, actor, true);
        var r = FindSole(root, actor, false);
        if (!l.bone || !r.bone) return false;
        var contacts = root.GetComponent<RunFootContacts>();
        if (!contacts) contacts = root.AddComponent<RunFootContacts>();
        contacts.left = l;
        contacts.right = r;
        // Sample a throwaway copy so calibration never serializes an animated prefab pose.
        var sample = Object.Instantiate(root);
        try
        {
            var rig = sample.GetComponentInChildren<Animator>();
            var measured = sample.GetComponent<RunFootContacts>();
            var armed = Resources.Load<AnimatorOverrideController>("ArmedLocomotion");
            if (armed && armed.runtimeAnimatorController == rig.runtimeAnimatorController) rig.runtimeAnimatorController = armed;
            rig.applyRootMotion = false;
            rig.Rebind();
            rig.SetFloat("Speed", MovementSpeed.Resolve(true, false));
            rig.SetFloat("MoveZ", 1);
            Vector3 At(float phase, RunFootContacts.Shoe shoe)
            {
                rig.Play("Base Layer.Walk", 0, phase);
                rig.Update(0);
                return sample.transform.InverseTransformPoint(shoe.WorldPoint);
            }
            contacts.directions = new RunFootContacts.Stride[8];
            for (int i = 0; i < contacts.directions.Length; i++)
            {
                var axis = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
                rig.SetFloat("MoveX", axis.x);
                rig.SetFloat("MoveZ", axis.z);
                var left = At(0, measured.left);
                var right = At(.5f, measured.right);
                var travel = left - At(RunFootContacts.SupportEnd, measured.left)
                    + right - At(.5f + RunFootContacts.SupportEnd, measured.right);
                contacts.directions[i] = new RunFootContacts.Stride { leftLanding = left, rightLanding = right,
                    distance = Vector3.Dot(travel, axis) / (2 * RunFootContacts.SupportEnd) };
            }
            l.landing = contacts.directions[0].leftLanding;
            r.landing = contacts.directions[0].rightLanding;
            contacts.cycleDistance = contacts.directions[0].distance;
            contacts.left = l;
            contacts.right = r;
            Debug.Log($"Run contacts {actor.name}: stride {contacts.cycleDistance:F3}, landings {l.landing:F3}, {r.landing:F3}");
        }
        finally { Object.DestroyImmediate(sample); }
        return true;
    }

    static RunFootContacts.Shoe FindSole(GameObject root, Animator actor, bool left)
    {
        var ankle = actor.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        var shin = actor.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
        var contact = new RunFootContacts.Shoe();
        float best = float.PositiveInfinity;
        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = skin.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            var bones = skin.bones;
            var weights = mesh.boneWeights;
            var vertices = mesh.vertices;
            var bind = mesh.bindposes;
            for (int i = 0; i < weights.Length; i++)
            {
                int index = weights[i].boneIndex0;
                var joint = bones[index];
                if (weights[i].weight0 < .99f || !joint || (joint != shin && joint != ankle && !joint.IsChildOf(ankle))) continue;
                var local = bind[index].MultiplyPoint3x4(vertices[i]);
                var point = root.transform.InverseTransformPoint(joint.TransformPoint(local));
                float score = point.y + .08f * Mathf.Abs(point.z - .08f);
                if (score >= best) continue;
                best = score;
                contact.bone = joint;
                contact.localPoint = local;
            }
        }
        return contact;
    }
}