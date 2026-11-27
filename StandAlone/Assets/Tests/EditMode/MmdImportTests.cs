using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class MmdImportTests
{
    [TestCase("pmx")]
    [TestCase("pmd")]
    public void ModelImportsWithTextureJapaneseSkeletonAndSortedSkinWeights(string extension)
    {
        var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "NightfallMmdTest_" + Guid.NewGuid().ToString("N")));
        var modelPath = folder + "/Arm." + extension;
        var texturePath = folder + "/albedo.png";
        var texture = new Texture2D(2, 2);
        try
        {
            File.WriteAllBytes(texturePath, texture.EncodeToPNG());
            File.Copy("Assets/Tests/EditMode/Fixtures~/Mmd/Arm." + extension, modelPath);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            Assert.That(model, Is.Not.Null);
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(renderer.bones.Length, Is.EqualTo(2));
            Assert.That(renderer.bones[1].name, Is.EqualTo("左手首"));
            Assert.That(renderer.bones[1].parent, Is.EqualTo(renderer.bones[0]));
            Assert.That(renderer.bones[1].position.y, Is.EqualTo(.16f).Within(.00001f));
            Assert.That(renderer.sharedMesh.triangles, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(renderer.sharedMesh.uv[0].y, Is.EqualTo(1f));
            Assert.That(renderer.sharedMesh.bindposes.Length, Is.EqualTo(2));
            var influence = renderer.sharedMesh.boneWeights[0];
            Assert.That(influence.boneIndex0, Is.EqualTo(1));
            Assert.That(influence.weight0, Is.EqualTo(.75f).Within(.0001f));
            Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"), Is.EqualTo(AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.DeleteAsset(folder);
        }
    }
}
