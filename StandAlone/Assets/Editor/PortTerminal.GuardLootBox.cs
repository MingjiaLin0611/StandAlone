using Nightfall;
using UnityEditor;
using UnityEngine;

internal sealed partial class PortTerminal
{
    void PlaceGuardLootBox(HarborGuard guard)
    {
        var box = new GameObject("守卫遗物木箱");
        box.SetActive(false);
        box.transform.SetParent(guard.transform, false);
        FitGuardCrate(box);
        guard.lootBox = box;
    }

    internal static void FitGuardCrate(GameObject box)
    {
        box.transform.localScale = Vector3.one;
        var wood = AssetDatabase.LoadAssetAtPath<Material>(PortSection.Folder + "/Guard crate olive wood.mat");
        var steelBand = AssetDatabase.LoadAssetAtPath<Material>(PortSection.Folder + "/Galvanized steel.mat");
        var body = AssetDatabase.LoadAssetAtPath<Mesh>(PortSection.Folder + "/Guard timber box.asset");
        var cover = AssetDatabase.LoadAssetAtPath<Mesh>(PortSection.Folder + "/Guard timber lid.asset");

        if (!box.TryGetComponent<MeshFilter>(out var filter)) filter = box.AddComponent<MeshFilter>();
        if (!box.TryGetComponent<MeshRenderer>(out var renderer)) renderer = box.AddComponent<MeshRenderer>();
        filter.sharedMesh = body;
        renderer.sharedMaterials = new[] { wood };

        var hinge = new GameObject("LidHinge");
        hinge.transform.SetParent(box.transform, false);
        hinge.transform.localPosition = new Vector3(0f, .4997f, -.275f);
        hinge.AddComponent<MeshFilter>().sharedMesh = cover;
        hinge.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood, steelBand };
        PortContainerLids.Bind(box);

        var bounds = body.bounds;
        var closedLid = cover.bounds;
        closedLid.center += hinge.transform.localPosition;
        bounds.Encapsulate(closedLid);
        if (!box.TryGetComponent<BoxCollider>(out var trigger)) trigger = box.AddComponent<BoxCollider>();
        trigger.size = bounds.size;
        trigger.center = bounds.center;
        trigger.isTrigger = true;
    }
}
