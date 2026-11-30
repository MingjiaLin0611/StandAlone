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
            "Workshop/AssemblyBench", "Workshop/ChemistryBench"
        }, slots.Select(slot => slot.parent.name + "/" + slot.name));

        var built = slots.Where(slot => slot.Find("Level 1")).ToArray();
        CollectionAssert.AreEquivalent(new[] { "Lighting", "Shelving", "Bed" }, built.Select(slot => slot.name));
        foreach (var slot in built)
            Assert.IsTrue(slot.Find("Level 1").GetComponentsInChildren<Renderer>()
                .Any(renderer => renderer.enabled), slot.name + " has no visible level-one model.");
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
