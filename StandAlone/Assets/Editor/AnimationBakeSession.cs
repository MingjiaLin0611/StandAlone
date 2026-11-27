using UnityEditor;
using UnityEngine;

public static class AnimationBakeSession
{
    public static void Run()
    {
        CharacterAnimations.RebuildRunClips();
        var profile = CharacterSetup.PrepareAndSelect(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Character/Saki/Saki.fbx"));
        Debug.Log("ACTIVE SAKI " + AssetDatabase.GetAssetPath(profile.prefab));
        PrototypeBuilder.BuildMenu();
        PrototypeBuilder.BuildMap();
        AssetDatabase.SaveAssets();
        CharacterAnimations.VerifyController();
        Debug.Log("NIGHTFALL_ANIMATION_VERIFIED");
    }
}
