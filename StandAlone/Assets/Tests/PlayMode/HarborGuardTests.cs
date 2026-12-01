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
        var guard = GameObject.Find("南仓巡逻守卫").GetComponent<HarborGuard>();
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
        var actor = guard.model.GetComponent<Animator>();
        var marker = GameObject.Find("Hit marker").GetComponent<CanvasGroup>();
        Assert.AreEqual("RangeHit", gun.GetComponent<RangeHitFeedback>().hitClick.name);
        var hits = new[] {
            (HumanBodyBones.Head, 40f),
            (HumanBodyBones.Spine, 24f),
            (HumanBodyBones.RightUpperArm, 16f),
            (HumanBodyBones.LeftLowerLeg, 16f)
        };
        foreach (var (bone, damage) in hits)
        {
            var box = actor.GetBoneTransform(bone).Find("Hit zone").GetComponent<BoxCollider>();
            var point = box.transform.TransformPoint(box.center);
            if (bone == HumanBodyBones.RightUpperArm)
            {
                // The torso overlaps the raised arm from behind. Approach its exposed side.
                controller.enabled = false;
                motor.transform.position = guard.transform.position + guard.transform.right * 4f;
                controller.enabled = true;
            }
            motor.view.transform.LookAt(point);
            Physics.SyncTransforms();
            float before = guard.Current;
            for (int i = 0; i < Mathf.CeilToInt(.2f / Time.deltaTime); i++)
                gun.SendMessage("UpdateWeapon", true);
            marker.alpha = 0;
            Assert.IsTrue(gun.TryShoot(), $"Shot failed at {point}");
            Assert.AreEqual(1f, marker.alpha, "The guard hit zone triggers the shared X");
            var strokes = marker.GetComponentsInChildren<UnityEngine.UI.Image>();
            Assert.AreEqual(bone == HumanBodyBones.Head ? 8 : 4, strokes.Length);
            if (bone == HumanBodyBones.Head)
            {
                for (int i = 0; i < 4; i++)
                {
                    var a = strokes[2 * i].rectTransform;
                    var b = strokes[2 * i + 1].rectTransform;
                    var rotation = Quaternion.Euler(0, 0, 45 + 90 * i);
                    Assert.Less(Quaternion.Angle(a.localRotation, rotation), .1f);
                    Assert.Less(Quaternion.Angle(a.localRotation, b.localRotation), .1f);
                    Vector2 gap = Quaternion.Inverse(rotation) * (b.anchoredPosition - a.anchoredPosition);
                    Assert.AreEqual(0f, gap.x, .01f);
                    Assert.Greater(Mathf.Abs(gap.y), a.sizeDelta.y);
                }
            }
            Assert.IsNull(GameObject.Find("Impact audio"), "A guard hit should only play the confirmation cue");
            Assert.AreEqual(before - damage, guard.Current, $"Hit at {point}");
        }
    }

    [UnityTest]
    public IEnumerator GuardUsesSightAndSearchesOnlyTheLastSeenPosition()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var guard = GameObject.Find("南仓巡逻守卫").GetComponent<HarborGuard>();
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
        int shots = 0;
        guard.ShotFired += () => shots++;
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
        float burstDeadline = Time.time + 1f;
        while (shots < 3 && Time.time < burstDeadline) yield return null;
        Assert.AreEqual(3, shots);
        yield return new WaitForSeconds(.38f);
        Assert.AreEqual(3, shots, "There must be a break after a short burst.");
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
        Assert.IsFalse(guard.model.gameObject.activeSelf);
        var box = drop.GetComponent<BoxCollider>();
        Assert.IsTrue(box.isTrigger);
        Assert.IsEmpty(drop.Grid.Items);
        var weapons = drop.Contents.Humanoid.Weapon(CarrySlot.Primary).Items;
        Assert.AreEqual(1, weapons.Count);
        Assert.AreEqual("weapon_m4a1", weapons[0].Data.Id);
        Assert.IsFalse(weapons[0].Revealed);
        var magazine = weapons[0].Magazine;
        Assert.AreEqual(AmmoFamily.Nato556, magazine.Family);
        Assert.Less(magazine.Rounds, magazine.MagazineCapacity);
        if (InventorySession.Equipment.Get(WearableSlot.Armor) == null)
            Assert.AreEqual((magazine.MagazineCapacity - magazine.Rounds) * 24f, before - after);
        Assert.IsFalse(guard.enabled);

        var center = box.bounds.center;
        Move(new Vector3(center.x, guard.transform.position.y, center.z - 1.25f));
        var motor = player.GetComponent<FirstPersonMotor>();
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        motor.SetInputEnabled(true);
        motor.view.transform.LookAt(center);
        Physics.SyncTransforms();
        var loot = guard.scene.inventory;
        var lid = drop.GetComponentInChildren<ContainerLidView>();
        Assert.IsNotNull(lid);
        Assert.AreSame(drop.GetComponent<MeshRenderer>().sharedMaterial,
            lid.GetComponent<MeshRenderer>().sharedMaterial, "The cover should match the olive timber body.");
        var closed = lid.transform.localRotation;
        Assert.IsTrue(loot.TryOpenFocusedContainer(), "Aim at the non-solid crate.");
        Assert.AreSame(drop, loot.Window.Container);
        yield return new WaitForSecondsRealtime(.55f);
        Assert.Greater(Quaternion.Angle(closed, lid.transform.localRotation), 75f);
        loot.Close();
        yield return new WaitForSecondsRealtime(.55f);
        Assert.Less(Quaternion.Angle(closed, lid.transform.localRotation), .1f);
        player.Move(Vector3.forward * 2.6f);
        Assert.Greater(player.bounds.min.z, box.bounds.max.z, "The character can cross the crate.");
    }
}
