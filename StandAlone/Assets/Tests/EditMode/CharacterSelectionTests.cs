using System;
using System.Linq;
using System.Reflection;
using Nightfall;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class CharacterSelectionTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void RestoresControllerOnCachedPrefabWithoutReplacingItsMeshes(bool ensureCurrent)
    {
        var setup = Type.GetType("CharacterSetup, Assembly-CSharp-Editor", true);
        var current = Resources.Load<CharacterProfile>("ActiveCharacter");
        var original = EditorJsonUtility.ToJson(current);
        var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(
            "Assets/Generated/Characters", "ControllerRepairTest_" + Guid.NewGuid().ToString("N")));
        string path = folder + "/Character.prefab";
        try
        {
            Assert.IsTrue(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(current.prefab), path));
            var copy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var animator = copy.GetComponentInChildren<Animator>(true);
            var controller = animator.runtimeAnimatorController;
            var avatar = animator.avatar;
            var meshes = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh).ToArray();
            Assert.IsNotNull(controller);
            Assert.IsNotEmpty(meshes);
            animator.runtimeAnimatorController = null;
            EditorUtility.SetDirty(animator);
            PrefabUtility.SavePrefabAsset(copy, out bool saved);
            Assert.IsTrue(saved);

            current.prefab = copy;
            current.controller = null;
            var result = ensureCurrent
                ? (CharacterProfile)setup.GetMethod("EnsureDefault").Invoke(null, null)
                : (CharacterProfile)setup.GetMethod("PrepareAndSelect").Invoke(null, new object[] {copy});
            Assert.AreEqual(copy, result.prefab);
            Assert.AreEqual(controller, result.controller);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            copy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            animator = copy.GetComponentInChildren<Animator>(true);
            Assert.AreEqual(controller, animator.runtimeAnimatorController);
            Assert.AreEqual(avatar, animator.avatar);
            CollectionAssert.AreEqual(meshes, copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Select(s => s.sharedMesh).ToArray());
            var mounts = animator.GetComponent<CharacterWearables>();
            Assert.IsTrue(mounts && mounts.HasMounts);
            setup.GetMethod("Prepare").Invoke(null, new object[] { copy, null });
            foreach (WearableSlot slot in Enum.GetValues(typeof(WearableSlot)))
            {
                var mount = mounts.MountFor(slot);
                Assert.AreEqual(1, animator.GetComponentsInChildren<Transform>(true).Count(t => t.name == mount.name));
            }
        }
        finally
        {
            EditorJsonUtility.FromJsonOverwrite(original, current);
            EditorUtility.SetDirty(current);
            AssetDatabase.SaveAssetIfDirty(current);
            AssetDatabase.DeleteAsset(folder);
        }
    }

    [Test]
    public void MissingLeftHandReportsTheJointAndPreservesActiveCharacter()
    {
        var setup = Type.GetType("CharacterSetup, Assembly-CSharp-Editor", true);
        var select = setup.GetMethod("PrepareAndSelect", BindingFlags.Public | BindingFlags.Static);
        Assert.That(select, Is.Not.Null);
        var current = Resources.Load<CharacterProfile>("ActiveCharacter");
        Assert.That(current, Is.Not.Null);
        string original = EditorJsonUtility.ToJson(current);
        var folder = AssetDatabase.GUIDToAssetPath(
            AssetDatabase.CreateFolder("Assets", "NightfallSelectionTest_" + Guid.NewGuid().ToString("N")));
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var shino = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Character/Shino.glb");
            var copy = Object.Instantiate(shino);
            SceneManager.MoveGameObjectToScene(copy, scene);
            var hand = copy.GetComponentsInChildren<Transform>(true).Single(t => t.name == "J_Bip_L_Hand");
            hand.name = "UnmappedWrist";
            var candidate = PrefabUtility.SaveAsPrefabAsset(copy, folder + "/MissingHand.prefab");
            Assert.That(candidate, Is.Not.Null);
            var failure = Assert.Throws<TargetInvocationException>(() => select.Invoke(null, new object[] {candidate}));
            Assert.That(failure.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(failure.InnerException.Message, Does.Contain("LeftHand"));
            Assert.That(EditorJsonUtility.ToJson(Resources.Load<CharacterProfile>("ActiveCharacter")), Is.EqualTo(original));
        }
        finally
        {
            if (EditorJsonUtility.ToJson(current) != original)
            {
                EditorJsonUtility.FromJsonOverwrite(original, current);
                EditorUtility.SetDirty(current);
                AssetDatabase.SaveAssetIfDirty(current);
            }
            EditorSceneManager.ClosePreviewScene(scene);
            AssetDatabase.DeleteAsset(folder);
        }
    }
}
