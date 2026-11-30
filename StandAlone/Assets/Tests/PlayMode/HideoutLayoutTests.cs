using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HideoutLayoutTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator OnlyTheLampCabinetAndMattressAreBuiltOnArrival()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;

        var facilities = GameObject.Find("/Facilities");
        Assert.IsNotNull(facilities, "The basement needs facility anchors for future levels.");
        var slots = facilities.transform.Cast<Transform>().SelectMany(room => room.Cast<Transform>()).ToArray();
        CollectionAssert.AreEquivalent(new[]
        {
            "Power/Lighting", "Storage/WeaponRack", "Storage/Shelving", "Storage/Freezer",
            "Rest/Bed", "Rest/Seating", "Rest/Rug", "Rest/Table", "Workshop/WeaponBench",
            "Workshop/AssemblyBench", "Workshop/SalvageBench", "Workshop/ChemistryBench"
        }, slots.Select(slot => slot.parent.name + "/" + slot.name));

        var views = slots.Select(slot => slot.GetComponent<HideoutFacilityView>()).ToArray();
        Assert.IsTrue(views.All(view => view));
        CollectionAssert.AreEquivalent(new[] { "Lighting", "Shelving", "Bed" },
            views.Where(view => view.Level == 1).Select(view => view.name));
        Assert.AreEqual(9, views.Count(view => view.Level == 0 && view.VisibleLevel == 0));
        var lighting = views.Single(view => view.name == "Lighting");
        Assert.AreEqual(3, lighting.VisibleLevel);
        var leds = lighting.GetComponentsInChildren<Light>();
        Assert.GreaterOrEqual(leds.Length, 2);
        foreach (var led in leds)
        {
            Assert.IsTrue(led.isActiveAndEnabled && led.useColorTemperature);
            Assert.AreEqual(5500f, led.colorTemperature, 25f);
            Assert.AreEqual(LightType.Spot, led.type);
            Assert.Less(Vector3.Angle(led.transform.forward, Vector3.down), 1f);
            Assert.That(led.spotAngle, Is.InRange(118f, 135f));
            Assert.Less(led.innerSpotAngle, led.spotAngle);
        }
    }

    [UnityTest]
    public IEnumerator EachFacilityHasThreeDistinctModelsAndSwitchesAsAUnit()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var camera = Object.FindFirstObjectByType<HideoutCamera>();
        camera.SetFirstPerson(true);
        var views = Object.FindObjectsByType<HideoutFacilityView>(FindObjectsSortMode.None);
        Assert.AreEqual(12, views.Length);
        foreach (var view in views)
        {
            int start = view.Level;
            int appearance = view.VisibleLevel;
            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            for (int level = 0; level <= 3; level++)
            {
                view.SetLevel(level);
                Assert.AreEqual(level, view.Level);
                var active = view.transform.Cast<Transform>().Single(child => child.gameObject.activeSelf);
                Assert.AreEqual(level == 0 ? "Footprint" : "Level " + level, active.name);
                Assert.IsTrue(active.GetComponentsInChildren<MeshRenderer>()
                    .All(renderer => renderer.enabled && renderer.sharedMaterials.All(material => material)));
                var filters = active.GetComponentsInChildren<MeshFilter>();
                Assert.IsNotEmpty(filters, view.name + " tier " + level);
                if (level == 0)
                    Assert.IsEmpty(active.GetComponentsInChildren<Collider>());
                else
                    Assert.IsTrue(filters.Select(filter => filter.sharedMesh).Any(mesh => mesh && meshes.Add(mesh)),
                        view.name + " needs a distinct model for tier " + level);
            }
            view.RestoreStartingAppearance();
            Assert.AreEqual(start, view.Level);
            Assert.AreEqual(appearance, view.VisibleLevel);
        }
    }

    [UnityTest]
    public IEnumerator PlayerCanSeeAndWalkDirectlyBetweenOpenZones()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;

        var room = Object.FindFirstObjectByType<HideoutCamera>();
        room.SetFirstPerson(true);
        var controller = room.player.GetComponent<CharacterController>();
        Physics.SyncTransforms();
        Vector3 entry = controller.transform.position;
        Assert.Less(entry.z, -3.5f, "The player should arrive at the entrance.");
        // Cross the old side partitions away from their doorways, then cut
        // diagonally through the former workshop wall into the work area.
        var storage = new Vector2(-4, -4);
        var rest = new Vector2(4, -4);
        var workshop = new Vector2(-4, 4);
        AssertOpenSightline(storage, rest, room.player.view.transform.position.y);
        AssertOpenSightline(storage, workshop, room.player.view.transform.position.y);
        WalkTo(controller, storage);
        WalkTo(controller, rest);
        WalkTo(controller, workshop);
        WalkTo(controller, new Vector2(entry.x, entry.z));
        foreach (var facility in Object.FindObjectsByType<HideoutFacilityView>(FindObjectsSortMode.None))
            facility.SetLevel(3);
        Physics.SyncTransforms();
        WalkTo(controller, storage);
        WalkTo(controller, rest);
        WalkTo(controller, workshop);
        WalkTo(controller, new Vector2(entry.x, entry.z));
    }

    static void AssertOpenSightline(Vector2 start, Vector2 end, float eyeHeight)
    {
        var from = new Vector3(start.x, eyeHeight, start.y);
        var to = new Vector3(end.x, eyeHeight, end.y);
        Assert.IsFalse(Physics.Linecast(from, to, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
            $"A partition blocks the view from {start} to {end}.");
    }

    static void WalkTo(CharacterController controller, Vector2 destination)
    {
        Vector2 Position() => new(controller.transform.position.x, controller.transform.position.z);
        var offset = destination - Position();
        int steps = Mathf.CeilToInt(offset.magnitude / .12f);
        if (steps == 0) return;
        var step = new Vector3(offset.x / steps, -.03f, offset.y / steps);
        for (int i = 0; i < steps; i++)
            controller.Move(step);

        Assert.Less(Vector2.Distance(Position(), destination), .15f, $"Blocked on the way to {destination}.");
        Assert.IsTrue(controller.isGrounded, $"Missing floor near {destination}.");
    }

    [UnityTest]
    public IEnumerator BasementShellReturnsWhenEnteringFirstPerson()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;

        var room = Object.FindFirstObjectByType<HideoutCamera>();
        Assert.IsFalse(room.IsFirstPerson);
        Assert.IsNotEmpty(room.cutawayWalls);
        Assert.IsTrue(room.cutawayWalls.All(wall => wall && !wall.enabled));

        room.SetFirstPerson(true);
        Assert.IsTrue(room.cutawayWalls.All(wall => wall.enabled));
        var eye = room.player.view.transform.position;
        Assert.IsTrue(Physics.Raycast(eye, Vector3.up, out var ceiling, 5f),
            "The first-person player needs a ceiling above the entrance.");
        CollectionAssert.Contains(room.cutawayWalls, ceiling.collider.GetComponent<Renderer>());

        room.SetFirstPerson(false);
        Assert.IsTrue(room.cutawayWalls.All(wall => !wall.enabled));
    }
}
