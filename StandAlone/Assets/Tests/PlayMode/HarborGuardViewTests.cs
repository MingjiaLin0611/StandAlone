using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HarborGuardViewTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator GuardsWearTheirOwnUniformAndDisplayTheFirearmTheyCarry()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var guard = GameObject.Find("南仓巡逻守卫").GetComponent<HarborGuard>();
        var player = Object.FindFirstObjectByType<PlayerWeapon>();
        var view = guard.model.GetComponent<HarborGuardView>();
        var animator = guard.model.GetComponent<Animator>();
        var source = Resources.Load<CharacterProfile>("ActiveCharacter").prefab;
        var body = guard.model.GetComponentInChildren<CharacterArmSkin>().GetComponent<SkinnedMeshRenderer>();
        var playerBody = source.GetComponentInChildren<CharacterArmSkin>().GetComponent<SkinnedMeshRenderer>();
        Assert.AreSame(playerBody.sharedMesh, body.sharedMesh);
        Assert.AreSame(source.GetComponent<Animator>().avatar, animator.avatar);
        Assert.AreSame(player.GetComponent<CharacterPresentation>().Animator.runtimeAnimatorController, animator.runtimeAnimatorController);
        Assert.AreNotSame(playerBody.sharedMaterial.mainTexture, body.sharedMaterial.mainTexture);
        Assert.AreEqual("HarborUniform", body.sharedMaterial.mainTexture.name);
        Assert.AreEqual(guard.HeldWeapon.Data.Weapon.ToString(), view.mount.name);

        yield return new WaitForSeconds(.35f);
        Assert.Greater(animator.GetFloat("Speed"), .1f);
        AssertPalmNearContact(animator, HumanBodyBones.RightHand, view.firingPalm);
        AssertPalmNearContact(animator, HumanBodyBones.LeftHand, view.supportPalm);
        foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Spine, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerLeg })
        {
            var zone = animator.GetBoneTransform(bone).Find("Hit zone");
            Assert.IsTrue(zone && zone.GetComponent<BoxCollider>() && zone.GetComponent<BodyHitZone>(), bone.ToString());
        }
    }

    [UnityTest]
    public IEnumerator EachFirearmHasItsOwnModelForwardMuzzleAndReachablePalmContacts()
    {
        UseBlockSaki();
        var firearmIds = new[] { "weapon_m4a1", "weapon_akmn", "weapon_mcx_spear", "weapon_sidearm" };
        HarborGuard[] guards = null;
        // sceneLoaded runs after the views have awakened and before the guards roll their loadouts.
        void ReserveGuards(Scene scene, LoadSceneMode mode)
        {
            guards = Object.FindObjectsByType<HarborGuard>(FindObjectsSortMode.None)
                .Where(guard => guard.gameObject.scene == scene).Take(firearmIds.Length).ToArray();
            foreach (var guard in guards) guard.enabled = false;
        }
        SceneManager.sceneLoaded += ReserveGuards;
        try { yield return SceneManager.LoadSceneAsync("TestMap"); }
        finally { SceneManager.sceneLoaded -= ReserveGuards; }
        Assert.AreEqual(firearmIds.Length, guards.Length);
        for (int i = 0; i < guards.Length; i++)
        {
            Assert.IsNull(guards[i].HeldWeapon);
            guards[i].SendMessage("EquipLoadout", ItemCatalog.Get(firearmIds[i]));
        }

        yield return new WaitForSeconds(.35f);
        var playerRifle = Object.FindFirstObjectByType<PlayerWeapon>().GetComponent<GcrView>();
        for (int i = 0; i < guards.Length; i++)
        {
            var guard = guards[i];
            Assert.AreEqual(firearmIds[i], guard.HeldWeapon.Data.Id);
            var held = guard.HeldWeapon.Data.Weapon;
            var rig = guard.model.GetComponent<HarborGuardView>();
            Assert.AreEqual(held.ToString(), rig.mount.name);
            Assert.IsTrue(rig.receiver.activeInHierarchy);
            Assert.IsTrue(guard.muzzle.gameObject.activeInHierarchy);
            Assert.IsTrue(guard.muzzle.IsChildOf(rig.mount));
            Assert.Greater(Vector3.Dot(guard.muzzle.forward, guard.transform.forward), .95f, held.ToString());
            Assert.Greater(Vector3.Dot(guard.muzzle.position - rig.firingPalm.position, guard.transform.forward),
                .10f, held + " muzzle must be in front of the firing hand.");
            if (held == CarriedWeapon.M4A1)
            {
                Assert.AreSame(playerRifle.receiver.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh,
                    rig.receiver.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh);
                Assert.AreSame(playerRifle.clips.Single(c => c.name == "shoot"), rig.firePose);
                Assert.AreSame(playerRifle.clips.Single(c => c.name == "base"), rig.basePose);
            }
            else
            {
                var path = "Phase2Weapons/" + held;
                var asset = Resources.Load<GameObject>(path);
                Assert.AreSame(asset.GetComponentInChildren<MeshFilter>().sharedMesh,
                    rig.receiver.GetComponentInChildren<MeshFilter>().sharedMesh);
                Assert.AreSame(Resources.LoadAll<AnimationClip>(path).SingleOrDefault(c => c.name == "shoot"),
                    rig.firePose);
            }
            var animator = guard.model.GetComponent<Animator>();
            AssertPalmNearContact(animator, HumanBodyBones.RightHand, rig.firingPalm);
            AssertPalmNearContact(animator, HumanBodyBones.LeftHand, rig.supportPalm);
        }
    }

    static void AssertPalmNearContact(Animator animator, HumanBodyBones hand, Transform contact)
    {
        var wrist = animator.GetBoneTransform(hand);
        // Contacts sit at the end of a block mitten, beyond the wrist joint.
        Assert.Less(Vector3.Distance(wrist.position, contact.position), .16f, hand.ToString());
    }
}
