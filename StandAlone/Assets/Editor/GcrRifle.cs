using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Nightfall;

public static class GcrRifle
{
    const string Art="Assets/GcrTrial/";
    static Transform Node(Transform root,string name) => root.GetComponentsInChildren<Transform>(true).First(n=>n.name==name);
    static GameObject Part(string name, Transform parent)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".glb");
        if(!prefab) throw new Exception("Model failed import "+name);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent,false);
        foreach(var animator in obj.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
        foreach(var animation in obj.GetComponentsInChildren<Animation>(true)) animation.enabled=false;
        foreach(var skin in obj.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen=true;
        return obj;
    }
    public static void InstallOnMap()
    {
        var scene = EditorSceneManager.OpenScene(SceneCatalog.TestMap.AssetPath);
        var gun = UnityEngine.Object.FindFirstObjectByType<PlayerWeapon>();
        if (gun.equipmentView) return;
        Attach(gun);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    internal static GameObject AssembleM4(Transform root, out Transform muzzle, out Transform magazine)
    {
        var main = Part("m4a1_main", root);
        var t = main.transform;
        t.localScale = Vector3.one * .11f;
        t.localRotation = Quaternion.Euler(0, 180, 0);
        t.localPosition = new Vector3(0, .07f, -.01f);
        var barrel = Part("m4_profile_fsb_barrel", Node(t, "BARREL"));
        var flash = Part("a2_flash_hider", Node(barrel.transform, "MUZZLE"));
        muzzle = Node(flash.transform, "MUZZLE_FLASH");
        magazine = Part("stanag_mag_30r", Node(t, "MAG")).transform;
        Part("car_15_handguard", Node(t, "HANDGUARD"));
        Part("ar_marine_stock", Node(t, "STOCK"));
        Part("a2_pistol_grip", Node(t, "REAR_GRIP"));
        Part("a2_carry_handle", Node(t, "SCOPE"));
        return main;
    }

    public static void Attach(PlayerWeapon gun)
    {
        var root=gun.weaponRoot;
        root.localPosition = new Vector3(.135f, -.185f, .39f);
        foreach(var r in root.GetComponentsInChildren<Renderer>())r.enabled=false;
        var trial=gun.gameObject.AddComponent<GcrView>();gun.equipmentView=trial;trial.gun=gun;
        trial.leftWrist=Node(root,"Left wrist");trial.rightWrist=Node(root,"Right wrist");
        var main = AssembleM4(root, out var muzzle, out trial.magazine);
        gun.muzzle = muzzle;
        trial.receiver = main;
        var t = main.transform;
        trial.support=Node(t,"INNER_L");trial.rightGrip=Node(t,"INNER_R");
        trial.magSocket=Node(t,"MAG");trial.barrelSocket=Node(t,"HANDGUARD");
        trial.cameraBone=Node(t,"camera");
        trial.clips=AssetDatabase.LoadAllAssetsAtPath(Art+"m4a1_main.glb").OfType<AnimationClip>().ToArray();
        foreach(var c in trial.clips)
        {
            var bindings=AnimationUtility.GetCurveBindings(c);
            if(bindings.Length==0 || bindings.Any(b=>b.path!="" && !t.Find(b.path)))throw new Exception("Unbound clip "+c.name);
            Debug.Log("GCR CLIP "+c.name+" length="+c.length+" bindings="+bindings.Length);
        }
        if(trial.clips.Length!=9)throw new Exception("Expected 9 clips");
        trial.timing=AssetDatabase.LoadAssetAtPath<TextAsset>(Art+"events.json");
        trial.sounds = JsonUtility.FromJson<GcrView.CueList>(trial.timing.text).events
            .Select(cue => cue.sound).Distinct()
            .Select(name => AssetDatabase.LoadAssetAtPath<AudioClip>(Art + "Audio/" + name + ".ogg"))
            .ToArray();
    }
}
