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
    public IEnumerator GuardWearsItsOwnUniformAndSharesThePlayerRifleAndMovementClips()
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
        var rifle = player.GetComponent<GcrView>();
        Assert.AreSame(rifle.clips.Single(c => c.name == "shoot"), view.firePose);
        Assert.AreSame(rifle.clips.Single(c => c.name == "base"), view.basePose);
        Assert.IsTrue(guard.muzzle.IsChildOf(view.receiver.transform));

        yield return new WaitForSeconds(.35f);
        Assert.Greater(animator.GetFloat("Speed"), .1f);
        AssertPalmNearRifle(animator, HumanBodyBones.RightHand, view.firingPalm);
        AssertPalmNearRifle(animator, HumanBodyBones.LeftHand, view.supportPalm);
        foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Spine, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerLeg })
        {
            var zone = animator.GetBoneTransform(bone).Find("Hit zone");
            Assert.IsTrue(zone && zone.GetComponent<BoxCollider>() && zone.GetComponent<BodyHitZone>(), bone.ToString());
        }
    }

    static void AssertPalmNearRifle(Animator animator, HumanBodyBones hand, Transform contact)
    {
        var wrist = animator.GetBoneTransform(hand);
        // Contacts sit at the end of a block mitten, beyond the wrist joint.
        Assert.Less(Vector3.Distance(wrist.position, contact.position), .16f, hand.ToString());
    }
}
