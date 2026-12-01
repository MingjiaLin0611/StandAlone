using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ContainerAnimationTests : HideoutWorkshopFixture
{
    [UnityTest]
    public IEnumerator HideoutStorageOpensTheCurrentAppearanceAndClosesWithTheWindow()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        var shelves = Facility("Shelving");
        var freezer = Facility("Freezer");
        foreach (var facility in new[] { shelves, freezer })
        {
            for (int level = 1; level <= 3; level++)
            {
                facility.SetLevel(level);
                var lids = facility.GetComponentsInChildren<ContainerLidView>();
                if (facility == shelves && level == 2)
                    Assert.IsEmpty(lids, "The open shelving has no moving front.");
                else
                    Assert.IsNotEmpty(lids, facility.name + " level " + level);
                var pose = new ModelPose(facility.transform, lids);
                yield return OpenStation(facility.FacilityId, storage: true);
                var page = GameObject.Find("Backpack and container").GetComponent<CanvasGroup>();
                if (facility == freezer && level == 1 &&
                    !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("NIGHTFALL_STATION_CAPTURES")))
                {
                    float deadline = Time.realtimeSinceStartup + 3f;
                    while (lids[0].Openness < .45f && Time.realtimeSinceStartup < deadline) yield return null;
                    CaptureStation("freezer-opening");
                }
                yield return WaitForPose(lids, 1f);
                yield return null;
                Assert.AreEqual(1f, page.alpha, .001f);
                Assert.IsTrue(page.interactable);
                pose.AssertOpen();
                Assert.IsTrue(Object.FindObjectsByType<ContainerLidView>(FindObjectsSortMode.None)
                    .Except(lids).All(other => other.Openness == 0f), "Another station opened.");

                if (level == 1)
                    yield return KeyPress(Key.Escape);
                else if (level == 2)
                    yield return KeyPress(Key.Tab);
                else
                    page.GetComponentsInChildren<Button>().Single(button => button.name == "关闭 [Tab]").onClick.Invoke();
                Assert.IsFalse(view.inventory.IsOpen);
                yield return WaitForPose(lids, 0f);
                pose.AssertClosed();

                // Sample the very same storage-open operation synchronously, before any
                // animation frame. A slow test runner could miss the start during KeyPress.
                Assert.IsTrue(view.inventory.TryOpenHideoutStorage(facility));
                Assert.AreEqual(lids.Length == 0 ? 1f : 0f, page.alpha, .001f);
                Assert.AreEqual(lids.Length == 0, page.interactable);
                view.inventory.Close();
                Assert.IsFalse(view.inventory.IsOpen);
            }
        }
    }

    [UnityTest]
    public IEnumerator PortAndRangeAnimateOnlyTheSearchedCrate()
    {
        foreach (var scene in new[] { SceneCatalog.TestMap, SceneCatalog.Range })
        {
            yield return SceneManager.LoadSceneAsync(scene.Id);
            yield return null;
            var view = Object.FindFirstObjectByType<SceneView>();
            var motor = view.player;
            motor.enabled = false;
            motor.GetComponent<FirstPersonLean>().enabled = false;
            motor.GetComponent<CharacterController>().enabled = false;
            motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
            string[] names = scene == SceneCatalog.TestMap
                ? new[] { "Loot crate 1", "Wearable supply crate" }
                : new[] { "AmmunitionCrate", "WeaponCrate" };
            foreach (string name in names)
            {
                var crate = GameObject.Find(name).GetComponent<LootContainer>();
                var lids = crate.GetComponentsInChildren<ContainerLidView>();
                Assert.IsNotEmpty(lids, name);
                var pose = new ModelPose(crate.transform, lids);
                var center = crate.GetComponent<Collider>().bounds.center;
                motor.transform.position = new Vector3(center.x, .09f, center.z - 1.3f);
                motor.view.transform.LookAt(center);
                motor.SetInputEnabled(true);
                Physics.SyncTransforms();
                yield return KeyPress(Key.F);
                Assert.AreSame(crate, view.inventory.Window.Container);
                Assert.IsTrue(view.inventory.IsOpen);
                yield return WaitForPose(lids, 1f);
                pose.AssertOpen();
                Assert.IsTrue(Object.FindObjectsByType<ContainerLidView>(FindObjectsSortMode.None)
                    .Except(lids).All(other => other.Openness == 0f), "A second crate opened.");
                yield return KeyPress(Key.Tab);
                Assert.IsFalse(view.inventory.IsOpen);
                yield return WaitForPose(lids, 0f);
                pose.AssertClosed();
            }
        }
    }

    [UnityTest]
    public IEnumerator ReversingAMovingLidContinuesFromItsCurrentPose()
    {
        var pivot = new GameObject("Lid test hinge");
        try
        {
            pivot.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            var lid = pivot.AddComponent<ContainerLidView>();
            lid.Configure(new Vector3(-80f, 0f, 0f), new Vector3(0f, 0f, -.25f));
            var closed = pivot.transform.localRotation;
            yield return null;
            lid.SetOpen(true);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (lid.Openness < .4f && Time.realtimeSinceStartup < deadline) yield return null;
            float partial = lid.Openness;
            Assert.That(partial, Is.InRange(.4f, .9999f), "Opening should travel through intermediate poses.");
            var rotation = pivot.transform.localRotation;
            var position = pivot.transform.localPosition;
            lid.SetOpen(false);
            Assert.AreEqual(partial, lid.Openness);
            Assert.That(Quaternion.Angle(rotation, pivot.transform.localRotation), Is.LessThan(.05f));
            Assert.That(Vector3.Distance(position, pivot.transform.localPosition), Is.LessThan(.0001f));
            yield return null;
            Assert.Less(lid.Openness, partial);
            float reversing = lid.Openness;
            lid.SetOpen(true);
            Assert.AreEqual(reversing, lid.Openness);
            yield return WaitForPose(new[] { lid }, 1f);
            lid.SetOpen(false);
            yield return WaitForPose(new[] { lid }, 0f);
            Assert.That(Quaternion.Angle(closed, pivot.transform.localRotation), Is.LessThan(.05f));
            Assert.That(pivot.transform.localPosition.magnitude, Is.LessThan(.0001f));
        }
        finally { Object.Destroy(pivot); }
    }

    static IEnumerator WaitForPose(ContainerLidView[] lids, float expected)
    {
        float deadline = Time.realtimeSinceStartup + 3f;
        // MoveTowards reaches the exact endpoint. Before that frame a scaled lid can
        // still have a measurable world-space rotation even very close to zero openness.
        while (lids.Any(lid => lid.Openness != expected) &&
               Time.realtimeSinceStartup < deadline) yield return null;
        foreach (var lid in lids) Assert.AreEqual(expected, lid.Openness, lid.name);
    }

    sealed class ModelPose
    {
        readonly Transform[] moving, fixedParts;
        readonly Matrix4x4[] closed, stationary;

        public ModelPose(Transform root, ContainerLidView[] lids)
        {
            var meshParts = root.GetComponentsInChildren<MeshRenderer>().Select(renderer => renderer.transform).ToArray();
            moving = meshParts.Where(part => lids.Any(lid => part.IsChildOf(lid.transform))).ToArray();
            fixedParts = meshParts.Except(moving).Append(root).ToArray();
            if (lids.Length > 0) Assert.IsNotEmpty(moving, root.name + " needs visible hardware on its pivot.");
            Assert.Greater(fixedParts.Length, 1, root.name + " needs a stationary body.");
            closed = moving.Select(part => part.localToWorldMatrix).ToArray();
            stationary = fixedParts.Select(part => part.localToWorldMatrix).ToArray();
        }

        public void AssertOpen()
        {
            for (int i = 0; i < moving.Length; i++)
                Assert.IsFalse(closed[i] == moving[i].localToWorldMatrix, moving[i].name + " should move.");
            AssertBodyIsFixed();
        }

        public void AssertClosed()
        {
            for (int i = 0; i < moving.Length; i++)
                Assert.IsTrue(closed[i] == moving[i].localToWorldMatrix, $"{moving[i].root.name}/{moving[i].name} should return to rest.");
            AssertBodyIsFixed();
        }

        void AssertBodyIsFixed()
        {
            for (int i = 0; i < fixedParts.Length; i++)
                Assert.IsTrue(stationary[i] == fixedParts[i].localToWorldMatrix, fixedParts[i].name + " should stay fixed.");
        }
    }
}
