using System;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Model pivots are authored at the rear rim, in each model's closed pose.
internal static class PortContainerLids
{
    internal static void Bind(GameObject root, string pivotName = "LidHinge", bool gunCase = false)
    {
        var pivot = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == pivotName);
        if (!pivot.TryGetComponent<ContainerLidView>(out var lid))
            lid = pivot.gameObject.AddComponent<ContainerLidView>();
        var angle = pivotName == "lid" ? Vector3.forward * 88f :
            gunCase ? Vector3.back * 66f : Vector3.left * 88f;
        lid.Configure(angle);
        EditorUtility.SetDirty(lid);
    }

    // Refresh the shipped scene in place so its existing objects and navmesh retain their IDs.
    public static void Refresh()
    {
        foreach (string name in new[] { "AmmunitionCrate", "WeaponCrate" })
        {
            string path = "Assets/Art/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Bind(root, gunCase: name == "WeaponCrate");
                var renderers = root.GetComponentsInChildren<MeshRenderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                var collider = root.GetComponent<BoxCollider>();
                collider.center = root.transform.InverseTransformPoint(bounds.center);
                collider.size = bounds.size;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var scene = EditorSceneManager.OpenScene(SceneCatalog.TestMap.AssetPath);
        foreach (var loot in Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None))
        {
            if (loot.name == "Survey case")
                Bind(loot.gameObject, "lid");
            else if (loot.name.StartsWith("Loot crate ", StringComparison.Ordinal) ||
                loot.name == "Wearable supply crate" || loot.name == "Harbor provisions" ||
                loot.name == "Sealed harbor archive")
                Bind(loot.gameObject);
        }
        foreach (var guard in Object.FindObjectsByType<HarborGuard>(FindObjectsSortMode.None))
        {
            var box = guard.lootBox;
            if (box.transform.Find("LidHinge")) continue;
            var previousModel = box.transform.Find("HarborChest");
            if (previousModel) Object.DestroyImmediate(previousModel.gameObject);
            PortTerminal.FitGuardCrate(box);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
