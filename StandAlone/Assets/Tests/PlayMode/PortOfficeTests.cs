using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PortOfficeTests
{
    [UnityTest]
    public IEnumerator PlayerCanWalkFromReceptionToDesksArchiveAndConferenceTable()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.TestMap.Id);
        yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        motor.enabled = false;
        foreach (var guard in Object.FindObjectsByType<HarborGuard>(FindObjectsSortMode.None))
            guard.gameObject.SetActive(false);
        var controller = motor.GetComponent<CharacterController>();
        controller.enabled = false;
        controller.transform.position = new Vector3(78, .12f, -50);
        controller.enabled = true;
        Physics.SyncTransforms();

        WalkTo(78, -48, "Office entrance");
        WalkTo(80.1f, -45.7f, "Reception");
        WalkTo(71.3f, -39, "Workstations");
        WalkTo(71.4f, -37.6f, "Archive doorway");
        WalkTo(72, -35.9f, "Archive and printing");
        WalkTo(84.85f, -38.4f, "Conference doorway");
        WalkTo(82.2f, -36.1f, "Side of conference table");
        WalkTo(81.6f, -32.95f, "Behind the west meeting chairs");
        WalkTo(88.0f, -32.95f, "Along the whiteboard wall");
        WalkTo(88.0f, -37.45f, "Behind the east meeting chairs");
        WalkTo(84.85f, -37.45f, "Return to the conference doorway");
        WalkTo(78, -50, "Return outdoors");

        void WalkTo(float x, float z, string destination)
        {
            var requested = new Vector3(x, .1f, z);
            Assert.IsTrue(NavMesh.SamplePosition(requested, out var floor, .55f, NavMesh.AllAreas), destination);
            Assert.Less(Mathf.Abs(floor.position.y - requested.y), .3f, destination);
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(controller.transform.position, floor.position, NavMesh.AllAreas, path), destination);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, destination);
            foreach (var corner in path.corners)
            {
                Vector3 horizontal = Vector3.ProjectOnPlane(corner - controller.transform.position, Vector3.up);
                int steps = Mathf.CeilToInt(horizontal.magnitude / .12f) + 12;
                while (horizontal.magnitude > .09f && steps-- > 0)
                {
                    controller.Move(Vector3.ClampMagnitude(horizontal, .12f) + Vector3.down * .045f);
                    horizontal = Vector3.ProjectOnPlane(corner - controller.transform.position, Vector3.up);
                }
                Assert.Less(horizontal.magnitude, .23f, destination + " blocked near " + corner);
            }
        }
    }
}
