using System;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BlockbenchImportTests
{
    [Test]
    public void ReimportedProjectKeepsPreviousPreparedMeshAndAtlasPairedWithItsBones()
    {
        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "NightfallBlockbench_" + Guid.NewGuid().ToString("N")));
        string path = folder + "/Editable.bbmodel";
        string generated = null;
        var pixel = new Texture2D(1, 1);
        try
        {
            string project = File.ReadAllText("Assets/Tests/EditMode/Fixtures~/Blockbench/Articulated.bbmodel")
                .Replace("\"north\":{", "\"north\":{\"texture\":0,");
            var prepare = Type.GetType("CharacterSetup, Assembly-CSharp-Editor", true).GetMethod("Prepare");
            GameObject Import(Color color)
            {
                pixel.SetPixel(0, 0, color);
                pixel.Apply();
                string texture = "{\"name\":\"paint\",\"source\":\"data:image/png;base64," + Convert.ToBase64String(pixel.EncodeToPNG()) + "\"}";
                File.WriteAllText(path, project.Replace("\"textures\": []", "\"textures\": [" + texture + "]"));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            GameObject Prepare(GameObject model) => (GameObject)prepare.Invoke(null, new object[] {model, null});
            Texture2D Paint(SkinnedMeshRenderer skin) =>
                (Texture2D)skin.sharedMaterials.Single(m => m.name == "paint").GetTexture("_BaseMap");

            var original = Import(Color.red);
            generated = "Assets/Generated/Characters/" + AssetDatabase.AssetPathToGUID(path);
            var first = Prepare(original);
            string preparedPath = AssetDatabase.GetAssetPath(first);
            var skin = first.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var positions = skin.sharedMesh.vertices;
            var firstBoneNames = skin.bones.Select(b => b.name).ToArray();
            Assert.That(AssetDatabase.GetAssetPath(skin.sharedMesh), Is.EqualTo(AssetDatabase.GetAssetPath(Paint(skin))));

            // Keep the same source GUID while changing the bone table, vertex order and material.
            const string newCube = "{\"uuid\":\"badge\",\"name\":\"Badge\",\"from\":[0,0,0],\"to\":[1,1,1],\"faces\":{\"north\":{\"uv\":[0,0,1,1],\"texture\":0}}}";
            project = project.Replace("\"elements\": [", "\"elements\": [" + newCube + ",")
                .Replace("\"outliner\": [", "\"outliner\": [\"badge\",");
            var updated = Import(Color.blue);
            var next = Prepare(updated);
            Assert.That(AssetDatabase.GetAssetPath(next), Is.Not.EqualTo(preparedPath));
            var newSkin = next.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.That(newSkin.bones.Select(b => b.name).ToArray(), Is.Not.EqualTo(firstBoneNames));
            Assert.That(newSkin.sharedMesh.vertices, Is.Not.EqualTo(positions));
            Assert.That(Paint(newSkin).GetPixel(0, 0).b, Is.GreaterThan(.99f));

            AssetDatabase.ImportAsset(preparedPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var previousSkin = AssetDatabase.LoadAssetAtPath<GameObject>(preparedPath).GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.That(previousSkin.bones.Select(b => b.name).ToArray(), Is.EqualTo(firstBoneNames));
            Assert.That(previousSkin.sharedMesh.vertices, Is.EqualTo(positions));
            Assert.That(Paint(previousSkin).GetPixel(0, 0).r, Is.GreaterThan(.99f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pixel);
            if (generated != null && AssetDatabase.IsValidFolder(generated)) AssetDatabase.DeleteAsset(generated);
            AssetDatabase.DeleteAsset(folder);
        }
    }

    [Test]
    public void ArticulatedProjectPreparesWithBlockHandsAndFirstPersonArmGeometry()
    {
        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "NightfallBlockbench_" + Guid.NewGuid().ToString("N")));
        string generated = null;
        GameObject instance = null;
        try
        {
            string path = folder + "/Articulated.bbmodel";
            File.Copy("Assets/Tests/EditMode/Fixtures~/Blockbench/Articulated.bbmodel", path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(source.GetComponent<BlockCharacterRig>(), Is.Not.Null);
            generated = "Assets/Generated/Characters/" + AssetDatabase.AssetPathToGUID(path);
            var setup = Type.GetType("CharacterSetup, Assembly-CSharp-Editor", true);
            var prefab = (GameObject)setup.GetMethod("Prepare").Invoke(null, new object[] {source, null});
            instance = UnityEngine.Object.Instantiate(prefab);
            var animator = instance.GetComponentInChildren<Animator>();
            Assert.That(animator.avatar.isValid && animator.avatar.isHuman, Is.True);
            Assert.That(animator.GetBoneTransform(HumanBodyBones.LeftHand), Is.Not.Null);
            Assert.That(animator.GetComponent<BlockCharacterRig>().enabled, Is.True);
            Assert.That(instance.GetComponentsInChildren<BlockCharacterRig>(true).Length, Is.EqualTo(1));
            var arms = instance.GetComponentInChildren<CharacterArmSkin>(true);
            Assert.That(arms.arms.triangles.Length, Is.GreaterThan(0));
            Assert.That(arms.arms.triangles.Length, Is.LessThan(source.GetComponent<SkinnedMeshRenderer>().sharedMesh.triangles.Length));
        }
        finally
        {
            if (instance) UnityEngine.Object.DestroyImmediate(instance);
            if (generated != null && AssetDatabase.IsValidFolder(generated)) AssetDatabase.DeleteAsset(generated);
            AssetDatabase.DeleteAsset(folder);
        }
    }

    [Test]
    public void ImportsMirroredBoxUvAndInflatedSkinWhileOmittingDisabledFaces()
    {
        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "NightfallBlockbench_" + Guid.NewGuid().ToString("N")));
        var pixel = new Texture2D(1, 1);
        try
        {
            string json = @"{'meta':{'model_format':'skin','format_version':'5.0','box_uv':true},
                'resolution':{'width':64,'height':64},'textures':[{'name':'skin.png','source':'data:image/png;base64," +
                Convert.ToBase64String(pixel.EncodeToPNG()) + @"'}],
                'elements':[{'type':'cube','name':'hat','uuid':'hat','from':[0,0,0],'to':[8,8,8],
                'inflate':0.5,'mirror_uv':true,'uv_offset':[16,16],
                'faces':{'north':{},'east':{},'south':{'texture':null},'up':{'enabled':false}}}],
                'outliner':['hat'],'groups':[]}";
            string path = folder + "/Skin.bbmodel";
            File.WriteAllText(path, json.Replace('\'', '"'));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<SkinnedMeshRenderer>();
            Assert.That(skin.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            var mesh = skin.sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(8));
            Assert.That(mesh.triangles.Length, Is.EqualTo(12));
            Assert.That(mesh.vertices[0], Is.EqualTo(new Vector3(8.5f, 8.5f, .5f) / 16f));
            Assert.That(mesh.uv[0], Is.EqualTo(new Vector2(32f / 64, 1 - 24f / 64)));
            Assert.That(mesh.uv[4], Is.EqualTo(new Vector2(40f / 64, 1 - 24f / 64)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pixel);
            AssetDatabase.DeleteAsset(folder);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportsNestedGroupPivotsFaceUvAndTexture(bool separateGroups)
    {
        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "NightfallBlockbench_" + Guid.NewGuid().ToString("N")));
        var image = new Texture2D(2, 2);
        try
        {
            image.SetPixel(0, 0, Color.red);
            image.Apply();
            var groupData = @"{'uuid':'arm','name':'LeftUpperArm','origin':[16,16,0],'rotation':[0,0,90]}";
            var childData = @"{'uuid':'elbow','name':'LeftLowerArm','origin':[16,8,0]}";
            var tree = separateGroups
                ? @"'groups':[" + groupData + "," + childData + @"],'outliner':[{'uuid':'arm','children':[{'uuid':'elbow','children':['cube']}]}]"
                : @"'outliner':[" + groupData.TrimEnd('}') + ",'children':[" + childData.TrimEnd('}') + ",'children':['cube']}]}]";
            string textureSource = separateGroups ? "'relative_path':'pixel.png'" :
                "'source':'data:image/png;base64," + Convert.ToBase64String(image.EncodeToPNG()) + "'";
            string version = separateGroups ? "5.0" : "4.10";
            var json = "{'meta':{'format_version':'" + version + @"','model_format':'free'},'resolution':{'width':16,'height':16},
                'elements':[{'type':'cube','uuid':'cube','name':'Sleeve','from':[16,4,0],'to':[20,8,4],'origin':[16,8,0],
                             'faces':{'north':{'texture':0,'uv':[4,8,12,16],'rotation':90}}}],
                'textures':[{'uuid':'fabric','name':'pixel.png','uv_width':32,'uv_height':32," + textureSource + "}]," + tree + "}";
            var path = folder + "/Character.bbmodel";
            if (separateGroups)
            {
                File.WriteAllBytes(folder + "/pixel.png", image.EncodeToPNG());
                AssetDatabase.ImportAsset(folder + "/pixel.png", ImportAssetOptions.ForceSynchronousImport);
            }
            File.WriteAllText(path, json.Replace('\'', '"'));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(root, Is.Not.Null);
            var elbow = root.transform.Find("LeftUpperArm/LeftLowerArm");
            Assert.That(elbow, Is.Not.Null);
            Assert.That(Vector3.Distance(elbow.position, new Vector3(1.5f, 1f, 0f)), Is.LessThan(.0001f));
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = skin.sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(4));
            Assert.That(mesh.triangles.Length, Is.EqualTo(6));
            Assert.That(skin.bones[mesh.boneWeights[0].boneIndex0].IsChildOf(elbow), Is.True);
            Assert.That(Vector3.Distance(mesh.vertices[0], new Vector3(1.5f, 1.25f, 0f)), Is.LessThan(.0001f));
            Assert.That(Vector3.Dot(mesh.normals[0], Vector3.forward), Is.GreaterThan(.99f));
            Assert.That(mesh.uv[0], Is.EqualTo(new Vector2(.125f, .5f)));
            var texture = (Texture2D)skin.sharedMaterial.GetTexture("_BaseMap");
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(texture.GetPixel(0, 0).r, Is.GreaterThan(.99f));
            Assert.That(AssetDatabase.LoadAllAssetsAtPath(path).Contains(mesh), Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.DeleteAsset(folder);
        }
    }
}
