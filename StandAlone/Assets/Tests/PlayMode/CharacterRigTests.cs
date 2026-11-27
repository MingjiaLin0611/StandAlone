using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CharacterRigTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator MenuIdleHasGroundedFeetAndAsymmetricHands()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        var display = Object.FindFirstObjectByType<CharacterPresentation>();
        Assert.IsTrue(display.menuIdlePose);
        Assert.IsNull(display.weapon);
        var actor = display.Animator;
        Vector3 Joint(HumanBodyBones bone) =>
            display.transform.InverseTransformPoint(actor.GetBoneTransform(bone).position);
        float until = Time.unscaledTime + .45f;
        do
        {
            yield return null;
            foreach (var foot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                Assert.That(Joint(foot).y, Is.InRange(-.03f, .22f), "Menu ankle height on display plinth: " + foot);
            Assert.Greater(Joint(HumanBodyBones.RightHand).y - Joint(HumanBodyBones.LeftHand).y, .035f);
            Assert.Greater(Joint(HumanBodyBones.RightLowerArm).x, Joint(HumanBodyBones.RightHand).x);
        } while (Time.unscaledTime < until);
    }

    [UnityTest]
    public IEnumerator GripContactsTrackIdleAndRunningPoses()
    {
        UseDetailedSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var presenter = Object.FindFirstObjectByType<CharacterPresentation>();
        var actor = presenter.Animator;
        var left = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        var right = actor.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        if (!left || !right) Assert.Ignore("The selected avatar has no middle-finger mapping.");
        var wrist = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var elbow = actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var leftContact = presenter.weapon.Find("Left wrist/Palm contact");
        var rightContact = presenter.weapon.Find("Right wrist/Palm contact");
        Assert.IsNotNull(leftContact);
        Assert.IsNotNull(rightContact);

        // Control locomotion parameters directly to sample whole stride cycles;
        // the loaded Animator and the regular post-animation hand solver still run.
        presenter.enabled = false;
        actor.speed = 1;
        actor.SetFloat("MoveZ", 1);
        foreach (float speed in new[] { 0f, MovementSpeed.Resolve(true, false) })
        {
            actor.SetFloat("Speed", speed);
            yield return null;
            float until = Time.unscaledTime + .7f;
            do
            {
                yield return null;
                Assert.That(Vector3.Distance(left.position, leftContact.position), Is.LessThan(.018f), "Left hand lost contact at speed " + speed);
                Assert.That(Vector3.Distance(right.position, rightContact.position), Is.LessThan(.018f), "Right hand lost contact at speed " + speed);
                Assert.Less(Vector3.Angle(wrist.position - elbow.position, left.position - wrist.position),
                    48f, "The support wrist folds away from the forearm at speed " + speed);
            } while (Time.unscaledTime < until);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator SelectedBodyAndArmsFollowViewAndSearchState()
    {
        yield return SceneManager.LoadSceneAsync("Hideout"); yield return null;
        var hideout = Object.FindFirstObjectByType<HideoutCamera>();
        var presenter = hideout.player.GetComponent<CharacterPresentation>();
        var actor = presenter.Animator;
        Assert.IsTrue(actor.isHuman);
        var skin = actor.GetComponentsInChildren<CharacterArmSkin>().First();
        var renderer = skin.GetComponent<SkinnedMeshRenderer>();
        var fullBody = renderer.sharedMesh;
        hideout.SetFirstPerson(true); yield return null;
        Assert.AreSame(skin.arms, renderer.sharedMesh);
        Assert.IsTrue(renderer.enabled);
        hideout.SetFirstPerson(false); yield return null;
        Assert.AreSame(fullBody, renderer.sharedMesh);

        yield return SceneManager.LoadSceneAsync("TestMap"); yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        actor = view.player.GetComponent<CharacterPresentation>().Animator;
        var box = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).First(b => b.group == 0);
        view.player.enabled = false;
        view.player.transform.position = box.transform.position + new Vector3(0, -.4f, -2.15f);
        view.player.view.transform.LookAt(box.transform.position);
        view.player.SetInputEnabled(true);
        Physics.SyncTransforms();
        Assert.IsTrue(view.inventory.TryOpenFocusedContainer());
        yield return null;
        Assert.IsTrue(actor.GetBool("Searching"));
        view.inventory.Window.Tick(60); yield return null;
        Assert.IsFalse(actor.GetBool("Searching"));
        view.inventory.Close();
        view.inventory.OpenBackpack(); yield return null;
        Assert.IsFalse(actor.GetBool("Searching"));
        view.inventory.Close();
    }

    [UnityTest]
    public IEnumerator CrouchKeepsFeetPlantedAndPreventsStandingUnderCover()
    {
        yield return SceneManager.LoadSceneAsync("TestMap"); yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        var capsule = motor.GetComponent<CharacterController>();
        var standingHeight = capsule.height;
        var bottom = capsule.center.y - standingHeight / 2;
        Assert.IsTrue(motor.SetCrouched(true));
        // Posture transitions advance with deltaTime in the motor's regular Update.
        var deadline = Time.realtimeSinceStartup + 5f;
        while (capsule.height > standingHeight * .63f && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.Less(capsule.height, standingHeight * .64f);
        Assert.AreEqual(bottom, capsule.center.y - capsule.height / 2, .001f);
        var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ceiling.transform.localScale = new Vector3(2, .2f, 2);
        ceiling.transform.position = motor.transform.position + Vector3.up * 1.42f;
        Physics.SyncTransforms();
        Assert.IsFalse(motor.SetCrouched(false));
        Assert.IsTrue(motor.Crouched);
        Object.Destroy(ceiling); yield return null;
        Assert.IsTrue(motor.SetCrouched(false));
    }
}

