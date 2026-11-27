using System;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class BlockCharacterTests
{
    [TestCase("RightUpperLeg", -1, 4, 25)]
    [TestCase("RightLowerLeg",  1, 4, 26)]
    [TestCase("LeftUpperLeg", -1, 20, 57)]
    [TestCase("LeftLowerLeg",  1, 20, 58)]
    public void BentKneeCapShowsTheSkinPixelsBesideTheCut(string piece, int up, int firstColumn, int row)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Characters/BlockSaki/Character.prefab");
        var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = skin.sharedMesh;
        var texture = (Texture2D)skin.sharedMaterial.GetTexture("_BaseMap");
        int index = Array.FindIndex(skin.bones, t => t.name == piece);
        var weights = mesh.boneWeights;
        var normals = mesh.normals;
        var uvs = mesh.uv;
        var cap = mesh.triangles.Distinct().Where(i => weights[i].boneIndex0 == index && up * normals[i].y > .99f)
            .Select(i => uvs[i]).ToArray();
        Assert.That(cap.Length, Is.EqualTo(4));
        float v = cap[0].y;
        Assert.That(cap.All(point => Mathf.Abs(point.y - v) < .00001f), Is.True);
        for (int col = 0; col < 4; col++)
        {
            float u = Mathf.Lerp(cap.Min(p => p.x), cap.Max(p => p.x), (col + .5f) / 4);
            int sampleX = Mathf.FloorToInt(u * texture.width);
            int sampleY = Mathf.FloorToInt(v * texture.height);
            int expectedX = Mathf.FloorToInt((firstColumn + col + .5f) * texture.width / 64);
            int expectedY = Mathf.FloorToInt((63.5f - row) * texture.height / 64);
            Assert.That(texture.GetPixel(sampleX, sampleY), Is.EqualTo(texture.GetPixel(expectedX, expectedY)),
                piece + " shows a different color inside the knee at column " + col);
        }
    }

    [Test]
    public void BuiltInSakiRetainsTheSameHandScaleInBothPerspectives()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Characters/BlockSaki/Character.prefab");
        Assert.That(prefab, Is.Not.Null);
        var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = skin.sharedMesh;
        var binds = mesh.bindposes;
        int Index(string name) => Array.FindIndex(skin.bones, t => t.name == name);
        Vector3 Joint(string name) => binds[Index(name)].inverse.MultiplyPoint3x4(Vector3.zero);
        float shoulderWidth = Vector3.Distance(Joint("LeftUpperArm"), Joint("RightUpperArm"));
        float reach = Vector3.Distance(Joint("LeftUpperArm"), Joint("LeftLowerArm")) +
            Vector3.Distance(Joint("LeftLowerArm"), Joint("LeftHand"));
        Assert.That(shoulderWidth, Is.InRange(.24f, .26f));
        Assert.That(reach, Is.InRange(.445f, .47f));

        var points = mesh.vertices;
        var weights = mesh.boneWeights;
        var arms = skin.GetComponent<CharacterArmSkin>().arms;
        var armPoints = arms.vertices;
        var armIndices = arms.triangles.Distinct().ToArray();
        int leftHand = Index("LeftHand");
        var hand = armIndices.Where(i => weights[i].boneIndex0 == leftHand).Select(i => points[i]).ToArray();
        Assert.That(hand.Max(p => p.z) - hand.Min(p => p.z), Is.InRange(.08f, .095f));
        foreach (int i in armIndices)
            Assert.That(armPoints[i], Is.EqualTo(points[i]), "Perspective changed the arm's geometry");
    }

    [Test]
    public void BuiltInSakiUsesClassicArmUvsAndOnlyStraightSingleLayerBlocks()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Characters/BlockSaki/Character.prefab");
        var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = skin.sharedMesh;
        Assert.That(mesh.subMeshCount, Is.EqualTo(1));
        Assert.That(skin.sharedMaterials.Length, Is.EqualTo(1));
        var points = mesh.vertices;
        var normals = mesh.normals;
        var uvs = mesh.uv;
        var weights = mesh.boneWeights;
        var pieces = mesh.triangles.Distinct().GroupBy(i => skin.bones[weights[i].boneIndex0].name)
            .ToDictionary(group => group.Key, group => group.ToArray());
        CollectionAssert.AreEquivalent(new[] { "Head", "Spine", "LeftUpperArm", "RightUpperArm",
            "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand", "LeftUpperLeg", "RightUpperLeg",
            "LeftLowerLeg", "RightLowerLeg" }, pieces.Keys);
        foreach (var piece in pieces)
        {
            var corners = piece.Value.Select(i => points[i]).Distinct().ToArray();
            Assert.That(corners.Length, Is.EqualTo(8), piece.Key);
            var bounds = new Bounds(corners[0], Vector3.zero);
            foreach (var corner in corners) bounds.Encapsulate(corner);
            foreach (int i in piece.Value)
            {
                var n = normals[i];
                Assert.That(Mathf.Max(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)),
                    Is.GreaterThan(.99999f), piece.Key + " has a sloped face");
            }
            if (piece.Key == "Head")
            {
                Assert.That(bounds.size.x, Is.EqualTo(bounds.size.y).Within(.0001f));
                Assert.That(bounds.size.x, Is.EqualTo(bounds.size.z).Within(.0001f));
            }
            if (piece.Key.Contains("Arm") || piece.Key.Contains("Hand"))
            {
                Assert.That(bounds.size.y, Is.EqualTo(.091875f).Within(.0001f), piece.Key);
                Assert.That(bounds.size.z, Is.EqualTo(bounds.size.y).Within(.0001f), piece.Key);
            }
        }
        foreach (var side in new[] { "LeftUpperArm", "RightUpperArm" })
        {
            var front = pieces[side].Where(i => normals[i].z > .99f).ToArray();
            Assert.That(front.Length, Is.EqualTo(4));
            Assert.That(front.Min(i => uvs[i].x) * 64, Is.EqualTo(side == "LeftUpperArm" ? 36 : 44));
            Assert.That((front.Max(i => uvs[i].x) - front.Min(i => uvs[i].x)) * 64, Is.EqualTo(4));
        }
    }

    [TestCase(false, 4)]
    [TestCase(true, 3)]
    public void ModernSkinBuildsHumanoidWithCorrespondingArmUvsAndLayers(bool slim, int armWidth)
    {
        string input = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "SkinTest_" + Guid.NewGuid().ToString("N")));
        string png = input + "/Player.png";
        string generated = null;
        var texture = new Texture2D(64, 64);
        GameObject instance = null;
        try
        {
            File.WriteAllBytes(png, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceSynchronousImport);
            var sourceFilter = AssetDatabase.LoadAssetAtPath<Texture2D>(png).filterMode;
            generated = "Assets/Generated/Characters/" + AssetDatabase.AssetPathToGUID(png);
            var build = Type.GetType("BlockCharacterBuilder, Assembly-CSharp-Editor", true).GetMethod("Build");
            var args = new object[] { png, slim, false };
            var prefab = (GameObject)build.Invoke(null, args);
            var avatar = prefab.GetComponent<Animator>().avatar;
            var savedMesh = prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            // Also simulate a preceding generator version with fewer vertices and one submesh.
            // Regeneration must replace native index buffers without changing asset references.
            savedMesh.Clear(false);
            savedMesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            savedMesh.triangles = new[] { 0, 1, 2 };
            EditorUtility.SetDirty(savedMesh);
            AssetDatabase.SaveAssetIfDirty(savedMesh);
            prefab = (GameObject)build.Invoke(null, args);
            instance = Object.Instantiate(prefab);
            var actor = instance.GetComponent<Animator>();
            Assert.That(instance.GetComponent<BlockCharacterRig>(), Is.Not.Null);
            Assert.That(actor.avatar, Is.EqualTo(avatar));
            Assert.That(actor.avatar.isValid && actor.isHuman, Is.True);
            Assert.That(actor.runtimeAnimatorController, Is.Not.Null);
            foreach (var bone in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightFoot,
                HumanBodyBones.LeftLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LeftMiddleProximal })
                Assert.That(actor.GetBoneTransform(bone), Is.Not.Null, bone.ToString());

            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = skin.sharedMesh;
            Assert.That(mesh, Is.EqualTo(savedMesh));
            Assert.That(mesh.subMeshCount, Is.EqualTo(2));
            Assert.That(skin.sharedMaterials[1].GetFloat("_Surface"), Is.EqualTo(1));
            var imported = skin.sharedMaterials[0].GetTexture("_BaseMap") as Texture2D;
            Assert.That(AssetDatabase.GetAssetPath(imported), Is.Not.EqualTo(png));
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(png).filterMode, Is.EqualTo(sourceFilter),
                "Generating a character must keep the source texture's sampling settings.");
            Assert.That(imported.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(imported.mipmapCount, Is.EqualTo(1));
            Assert.That(imported.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            var normals = mesh.normals;
            var weights = mesh.boneWeights;
            var uvs = mesh.uv;
            void CheckFront(HumanBodyBones bone, int layer, int u, int v, int width)
            {
                int index = Array.IndexOf(skin.bones, actor.GetBoneTransform(bone));
                var front = mesh.GetTriangles(layer).Distinct().Where(i =>
                    weights[i].boneIndex0 == index && normals[i].z > .99f).ToArray();
                Assert.That(front.Length, Is.EqualTo(4), bone.ToString());
                Assert.That(front.Min(i => uvs[i].x) * 64, Is.EqualTo(u).Within(.001f));
                Assert.That(front.Max(i => uvs[i].x) * 64, Is.EqualTo(u + width).Within(.001f));
                Assert.That((1 - front.Max(i => uvs[i].y)) * 64, Is.EqualTo(v).Within(.001f));
            }
            CheckFront(HumanBodyBones.Head, 0, 8, 8, 8);
            CheckFront(HumanBodyBones.Head, 1, 40, 8, 8);
            CheckFront(HumanBodyBones.RightUpperArm, 0, 44, 20, armWidth);
            CheckFront(HumanBodyBones.LeftUpperArm, 1, 52, 52, armWidth);
            var arms = skin.GetComponent<CharacterArmSkin>().arms;
            Assert.That(arms.triangles.Length, Is.InRange(1, mesh.triangles.Length - 1));
            var bodyPoints = mesh.vertices;
            var armPoints = arms.vertices;
            var bindposes = mesh.bindposes;
            foreach (var i in arms.triangles.Distinct())
            {
                int index = weights[i].boneIndex0;
                var part = skin.bones[index];
                if (part == actor.GetBoneTransform(HumanBodyBones.LeftHand) || part == actor.GetBoneTransform(HumanBodyBones.RightHand))
                {
                    var wrist = bindposes[index].inverse.MultiplyPoint3x4(Vector3.zero);
                    Assert.That(armPoints[i].x - wrist.x, Is.EqualTo((bodyPoints[i].x - wrist.x) * .73f).Within(.00001f));
                    Assert.That(armPoints[i].z, Is.EqualTo(bodyPoints[i].z * .49f).Within(.00001f));
                }
                else
                {
                    Assert.That(armPoints[i].x, Is.EqualTo(bodyPoints[i].x).Within(.00001f));
                    Assert.That(Mathf.Abs(armPoints[i].z / bodyPoints[i].z), Is.InRange(.4899f, .6801f));
                }
                Assert.That(part.IsChildOf(actor.GetBoneTransform(HumanBodyBones.LeftUpperArm)) ||
                    part.IsChildOf(actor.GetBoneTransform(HumanBodyBones.RightUpperArm)), Is.True, part.name);
            }
        }
        finally
        {
            if (instance) Object.DestroyImmediate(instance);
            Object.DestroyImmediate(texture);
            if (generated != null && AssetDatabase.IsValidFolder(generated)) AssetDatabase.DeleteAsset(generated);
            AssetDatabase.DeleteAsset(input);
        }
    }
}
