using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FirstPersonArms
{
    public static GameObject Create()
    {
        var root=new GameObject("First person arms and rifle");
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Operator.prefab"));
        actor.transform.SetParent(root.transform,false);
        var gun=actor.GetComponentsInChildren<Transform>().First(t=>t.name=="Training carbine");
        var rotation=Quaternion.Inverse(gun.rotation);var origin=gun.position;
        actor.transform.SetPositionAndRotation(rotation*(actor.transform.position-origin),rotation*actor.transform.rotation);
        // Keep the fitted hands, but place first-person shoulders behind/below the camera.
        // A menu pose turns across the torso and cannot simply be pasted into an FPS view.
        gun.SetParent(root.transform,true);
        var bones=actor.GetComponentsInChildren<Transform>();
        foreach(string side in new[]{"R","L"})
        {
            Transform Bone(string name)=>bones.First(t=>t.name=="J_Bip_"+side+"_"+name);
            var hand=Bone("Hand");var wrist=hand.position;var wristRotation=hand.rotation;
            var upper=Bone("UpperArm");upper.SetParent(root.transform,true);
            upper.position=side=="R"?new Vector3(.18f,-.20f,-.10f):new Vector3(-.20f,-.18f,-.04f);
            PrototypeBuilder.PoseArm(upper,Bone("LowerArm"),hand,wrist,new Vector3(side=="R"?.30f:-.26f,-.30f,.10f));
            hand.rotation=wristRotation;
            PrototypeBuilder.AlignForearm(Bone("LowerArm"),hand,side=="R"?Vector3.left:Vector3.up);
        }
        foreach(var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var source=renderer.sharedMesh;var weights=source.boneWeights;
            var armBones=renderer.bones.Select(b=>b && (b.name.Contains("_UpperArm")||b.name.Contains("_LowerArm")||b.name.Contains("_Hand")||new[]{"Thumb","Index","Middle","Ring","Little"}.Any(n=>b.name.Contains(n)))).ToArray();
            bool Arm(int index)
            {
                var w=weights[index];
                float sum=(armBones[w.boneIndex0]?w.weight0:0)+(armBones[w.boneIndex1]?w.weight1:0)+(armBones[w.boneIndex2]?w.weight2:0)+(armBones[w.boneIndex3]?w.weight3:0);
                return sum>.7f;
            }
            if(weights.Length==0 || armBones.Length==0){renderer.enabled=false;continue;}
            var mesh=Object.Instantiate(source);int kept=0;
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                var triangles=source.GetTriangles(sub);var selected=new List<int>();
                for(int i=0;i<triangles.Length;i+=3)
                    if(Arm(triangles[i])&&Arm(triangles[i+1])&&Arm(triangles[i+2])) {selected.Add(triangles[i]);selected.Add(triangles[i+1]);selected.Add(triangles[i+2]);}
                mesh.SetTriangles(selected,sub);kept+=selected.Count;
            }
            if(kept==0){Object.DestroyImmediate(mesh);renderer.enabled=false;continue;}
            string path="Assets/Generated/Arms_"+renderer.name+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);}else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
            renderer.sharedMesh=saved;renderer.updateWhenOffscreen=true;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
        return root;
    }
}
