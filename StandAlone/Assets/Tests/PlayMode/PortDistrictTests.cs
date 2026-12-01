using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PortDistrictTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator EachDistrictHasGuardedCratesReachableFromSpawnAndExtraction()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.TestMap.Id);
        yield return null;
        var interaction = Object.FindFirstObjectByType<LootInteraction>();
        var player = interaction.view.player;
        Assert.IsTrue(NavMesh.SamplePosition(player.transform.position, out var spawn, 2f, NavMesh.AllAreas));
        Assert.IsTrue(NavMesh.SamplePosition(interaction.view.returnPoint.position, out var exit, 2f, NavMesh.AllAreas));
        var path = new NavMeshPath();
        Assert.IsTrue(NavMesh.CalculatePath(spawn.position, exit.position, NavMesh.AllAreas, path));
        Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "Extraction");
        Assert.IsEmpty(interaction.GetComponents<AudioSource>(), "Loot actions should be silent");
        var patrolPoints = Object.FindObjectsByType<HarborGuard>(FindObjectsSortMode.None)
            .SelectMany(guard => guard.patrol).ToArray();
        foreach (var container in Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None))
        {
            if (container.Contents.Humanoid != null) continue;
            var bounds = container.GetComponentInChildren<Collider>().bounds;
            Assert.IsTrue(patrolPoints.Any(point => Vector3.Distance(point, bounds.center) < 12f),
                container.name + " needs a patrol nearby");
        }
        player.enabled = interaction.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        player.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        var oldKeyboard = Keyboard.current;
        var keys = InputSystem.AddDevice<Keyboard>();
        try
        {
            foreach (var name in new[] { "Port offices", "Loading apron", "Bonded warehouse", "Fleet parking", "Supply depot" })
            {
                var district = GameObject.Find(name);
                Assert.IsNotNull(district, name);
                var guard = district.GetComponentInChildren<HarborGuard>();
                Assert.IsNotNull(guard, name);
                Assert.IsTrue(guard.GetComponent<NavMeshAgent>().isOnNavMesh, name);
                var crates = district.GetComponentsInChildren<LootContainer>();
                Assert.GreaterOrEqual(crates.Length, 2, name);
                foreach (var crate in crates)
                {
                    var bounds = crate.GetComponent<BoxCollider>().bounds;
                    Assert.IsTrue(guard.patrol.Any(point => Vector3.Distance(point, bounds.center) < 12f),
                        crate.name + " needs a guard patrolling nearby.");
                    Assert.IsNotEmpty(crate.Grid.Items, crate.name);
                    var lids = crate.GetComponentsInChildren<ContainerLidView>();
                    Assert.IsNotEmpty(lids, crate.name);
                    bool opened = false;
                    for (int angle = 0; angle < 360 && !opened; angle += 45)
                    {
                        Vector3 approach = bounds.center + Quaternion.Euler(0f, angle, 0f) * Vector3.back * 1.7f;
                        approach.y = bounds.min.y;
                        if (!NavMesh.SamplePosition(approach, out var floor, .65f, NavMesh.AllAreas) ||
                            !NavMesh.CalculatePath(spawn.position, floor.position, NavMesh.AllAreas, path) ||
                            path.status != NavMeshPathStatus.PathComplete) continue;
                        player.transform.position = floor.position;
                        player.view.transform.LookAt(bounds.center);
                        player.SetInputEnabled(true);
                        Physics.SyncTransforms();
                        var eye = player.view.transform.position;
                        if (!Physics.Raycast(eye, bounds.center - eye, out var hit, 2.8f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) ||
                            hit.collider.GetComponentInParent<LootContainer>() != crate) continue;
                        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F));
                        InputSystem.Update();
                        interaction.SendMessage("Update");
                        InputSystem.QueueStateEvent(keys, new KeyboardState());
                        InputSystem.Update();
                        opened = interaction.Window.Container == crate;
                    }
                    Assert.IsTrue(opened, "No connected approach with F interaction for " + crate.name);
                    yield return WaitForLids(lids, 1f, crate.name);
                    interaction.Close();
                    yield return WaitForLids(lids, 0f, crate.name);
                }
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            oldKeyboard?.MakeCurrent();
        }
    }

    static IEnumerator WaitForLids(ContainerLidView[] lids, float target, string crate)
    {
        float deadline = Time.realtimeSinceStartup + 3f;
        while (lids.Any(lid => lid.Openness != target) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.IsTrue(lids.All(lid => lid.Openness == target), crate + " lid did not reach " + target);
    }
}
