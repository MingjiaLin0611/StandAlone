using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HarborGuardTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator PlayerRifleHitsTheGuardsHeadChestArmsAndLegs()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var guard = Object.FindFirstObjectByType<HarborGuard>();
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        guard.enabled = false;
        guard.GetComponent<NavMeshAgent>().isStopped = true;
        var motor = gun.motor;
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        var controller = motor.GetComponent<CharacterController>();
        controller.enabled = false;
        motor.transform.SetPositionAndRotation(guard.transform.position - guard.transform.forward * 5f, guard.transform.rotation);
        controller.enabled = true;
        motor.SetInputEnabled(true);
        var hits = new[] {
            (new Vector3(0, 1.55f, 0), 40f),
            (new Vector3(0, 1.14f, 0), 24f),
            (new Vector3(.26f, 1.05f, .07f), 16f),
            (new Vector3(-.13f, .48f, 0), 16f)
        };
        foreach (var (point, damage) in hits)
        {
            motor.view.transform.LookAt(guard.transform.TransformPoint(point));
            Physics.SyncTransforms();
            float before = guard.Current;
            for (int i = 0; i < Mathf.CeilToInt(.2f / Time.deltaTime); i++)
                gun.SendMessage("UpdateWeapon", true);
            Assert.IsTrue(gun.TryShoot(), $"Shot failed at {point}");
            Assert.AreEqual(before - damage, guard.Current, $"Hit at {point}");
        }
    }

    [UnityTest]
    public IEnumerator GuardUsesSightAndSearchesOnlyTheLastSeenPosition()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var guard = Object.FindFirstObjectByType<HarborGuard>();
        var agent = guard.GetComponent<NavMeshAgent>();
        Assert.IsTrue(agent.isOnNavMesh);
        foreach (var point in guard.patrol)
        {
            var path = new NavMeshPath();
            Assert.IsTrue(agent.CalculatePath(point, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
        }

        var player = guard.target;
        player.GetComponent<FirstPersonMotor>().SetInputEnabled(false);
        void Move(Vector3 pos)
        {
            player.enabled = false;
            player.transform.position = pos;
            player.enabled = true;
            Physics.SyncTransforms();
        }
        var start = guard.transform.position;
        Move(start - Vector3.forward * 3f);
        yield return new WaitForSeconds(.6f);
        Assert.AreEqual(GuardState.Patrol, guard.Brain.State);
        Assert.Greater(Vector3.Distance(start, guard.transform.position), .1f);

        // Face the west loading door from inside the south shed.
        Assert.IsTrue(agent.Warp(new Vector3(27, .1f, -39)));
        guard.transform.rotation = Quaternion.LookRotation(Vector3.left);
        Move(new Vector3(19.5f, .12f, -39));
        var health = player.GetComponent<HitPoints>();
        float before = health.Current;
        Assert.AreEqual(10000f, before);
        Assert.AreEqual(100f, guard.Current);
        // Keep patrol heading facing the door while the player is being acquired.
        agent.updateRotation = false;
        var cover = new GameObject("Muzzle-height cover").AddComponent<BoxCollider>();
        cover.transform.SetParent(guard.transform, false);
        cover.transform.position = guard.muzzle.position + guard.transform.forward * .3f;
        cover.size = new Vector3(1f, .18f, .08f);
        yield return new WaitForSeconds(.85f);
        Assert.AreEqual(GuardState.Engage, guard.Brain.State);
        Assert.AreEqual(before, health.Current, "The guard sees over the cover but the muzzle is blocked.");
        cover.enabled = false;
        yield return new WaitForSeconds(.25f);
        Assert.Less(health.Current, before);
        var last = guard.Brain.LastSeen;
        float after = health.Current;
        Move(new Vector3(19.5f, .12f, -34.5f));
        yield return null;
        yield return null;
        Assert.AreEqual(GuardState.Investigate, guard.Brain.State);
        Move(new Vector3(-7f, .12f, -38f));
        yield return new WaitForSeconds(1.3f);
        Assert.AreEqual(last, guard.Brain.LastSeen);
        Assert.AreEqual(after, health.Current);
        float deadline = Time.time + 12f;
        while (guard.Brain.State != GuardState.Patrol && Time.time < deadline) yield return null;
        Assert.AreEqual(GuardState.Patrol, guard.Brain.State);
        Assert.Less(Vector3.Distance(guard.transform.position, last), .8f);

        guard.ApplyHit(1000f, 6);
        yield return null;
        yield return null;
        Assert.IsFalse(agent.enabled);
        var drop = guard.GetComponentInChildren<LootContainer>();
        Assert.AreEqual(1, drop.Grid.Items.Count);
        Assert.AreEqual("weapon_m4a1", drop.Grid.Items[0].Data.Id);
        Assert.IsFalse(drop.Grid.Items[0].Revealed);
        var magazine = drop.Grid.Items[0].Magazine;
        Assert.AreEqual(AmmoFamily.Nato556, magazine.Family);
        Assert.Less(magazine.Rounds, magazine.MagazineCapacity);
        if (InventorySession.Equipment.Get(WearableSlot.Armor) == null)
            Assert.AreEqual((magazine.MagazineCapacity - magazine.Rounds) * 24f, before - after);
        Assert.IsFalse(guard.enabled);
    }
}
