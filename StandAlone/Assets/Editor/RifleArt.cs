using System;
using UnityEditor;
using UnityEngine;

public static class RifleArt
{
    public const string PrefabPath = "Assets/Art/Nightjar/NightjarCarbine.prefab";

    public static GameObject Create()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab)
            throw new InvalidOperationException($"Missing carbine prefab at {PrefabPath}");

        return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    }
}
