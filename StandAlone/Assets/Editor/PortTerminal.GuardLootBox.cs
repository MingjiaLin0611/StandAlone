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
        box.transform.localScale = new Vector3(.48f, .38f, .44f);
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PortSection.Folder + "/Braced timber cargo.asset");
        box.AddComponent<MeshFilter>().sharedMesh = mesh;
        var wood = Paint("Guard crate olive wood", "869C60");
        wood.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Art/Port/Surfaces/raw_plank_wall/RawPlankWall.jpg");
        box.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood, zinc };
        var trigger = box.AddComponent<BoxCollider>();
        trigger.center = mesh.bounds.center;
        trigger.size = mesh.bounds.size;
        trigger.isTrigger = true;
        guard.lootBox = box;
    }
}
