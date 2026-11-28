using System;
using System.Collections;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class BlockFirstPersonTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator BlockHandsCarryFireReloadAndReturnToIdle()
    {
        using var reloadAmmo = new ReloadAmmoFixture();
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var eye = motor.view;
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        Assert.IsNotNull(actor.GetComponent<BlockCharacterRig>());
        var left = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = actor.GetBoneTransform(HumanBodyBones.RightHand);
        var view = gun.m4;
        var root = gun.weaponRoot;
        var perspective = motor.GetComponent<PlayerPerspective>();
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        float previousDelta = Time.captureDeltaTime;
        float previousAspect = eye.aspect;
        Quaternion EyeRotation() => Quaternion.Inverse(eye.transform.rotation) * root.rotation;
        try
        {
            Time.captureDeltaTime = 0;
            eye.aspect = 16f / 9f;
            // Step the gameplay motor directly so desktop focus cannot interrupt a stride.
            motor.enabled = gun.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            motor.SetInputEnabled(true);
            view.Play("base");
            view.Paused = false;
            var idleSupport = Vector3.zero;
            float leftGap = float.PositiveInfinity, rightGap = float.PositiveInfinity;
            observer.capture = () =>
            {
                Capture(eye, "idle");
                idleSupport = root.InverseTransformPoint(left.position);
                leftGap = Vector3.Distance(left.position, view.leftWrist.position);
                rightGap = Vector3.Distance(right.position, view.rightWrist.position);
            };
            yield return null;
            var idle = EyeRotation();
            Assert.Less(leftGap, .22f);
            Assert.Less(rightGap, .22f);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            InputSystem.Update();
            float deadline = Time.realtimeSinceStartup + 6f;
            while ((actor.GetFloat("Speed") < 5.5f || Quaternion.Angle(idle, EyeRotation()) < 14f)
                && Time.realtimeSinceStartup < deadline)
            {
                motor.SendMessage("MoveFromInput", Time.deltaTime);
                yield return null;
            }
            observer.capture = () => Capture(eye, "run");
            yield return null;
            Assert.Greater(actor.GetFloat("Speed"), 5f);
            Assert.Greater(Quaternion.Angle(idle, EyeRotation()), 12f, "Sprint lowers and turns the carried prop.");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            deadline = Time.realtimeSinceStartup + 4f;
            while ((actor.GetFloat("Speed") > .1f || Quaternion.Angle(idle, EyeRotation()) > .5f)
                && Time.realtimeSinceStartup < deadline)
            {
                motor.SendMessage("MoveFromInput", Time.deltaTime);
                yield return null;
            }
            Assert.Less(Quaternion.Angle(idle, EyeRotation()), 1f);
            Time.captureDeltaTime = 1f / 60f;
            Assert.IsTrue(gun.TryShoot());
            yield return null;
            observer.capture = () => Capture(eye, "shot");
            yield return null;
            Assert.AreEqual(WeaponState.Capacity - 1, gun.State.Rounds);

            // Allow the normal equipment update to retire the muzzle flash and tracer.
            gun.enabled = true;
            for (int i = 0; i < 16; i++) yield return null;
            gun.enabled = false;
            view.Paused = false;
            Assert.IsTrue(gun.TryReload());
            float maxSupportTravel = 0;
            bool captured = false;
            int frames = Mathf.CeilToInt((view.Duration + .25f) / Time.captureDeltaTime);
            for (int i = 0; i < frames; i++)
            {
                observer.capture = () =>
                {
                    if (!captured && view.Elapsed >= 1.4f)
                    {
                        Capture(eye, "reload");
                        captured = true;
                    }
                    maxSupportTravel = Mathf.Max(maxSupportTravel,
                        Vector3.Distance(idleSupport, root.InverseTransformPoint(left.position)));
                };
                yield return null;
            }
            Assert.IsTrue(captured);
            Assert.Greater(maxSupportTravel, .14f, "The support arm visibly leaves its carry position.");
            Assert.AreEqual("base", view.Motion);
            Assert.Less(Quaternion.Angle(idle, EyeRotation()), 1f);

            perspective.SetThirdPerson(true);
            yield return null;
            Assert.IsFalse(root.IsChildOf(eye.transform));
            perspective.SetThirdPerson(false);
            yield return null;
            Assert.IsTrue(root.IsChildOf(eye.transform));
            // The Animator can overwrite hand rotations between Update and the grip's LateUpdate.
            // Read the returned pose on the same final-frame observer as the idle reference.
            rightGap = float.PositiveInfinity;
            observer.capture = () => rightGap = Vector3.Distance(right.position, view.rightWrist.position);
            yield return null;
            Assert.Less(rightGap, .22f);
        }
        finally
        {
            Time.captureDeltaTime = previousDelta;
            eye.aspect = previousAspect;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            previousMouse?.MakeCurrent();
            previousKeyboard?.MakeCurrent();
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator SwitchingViewMidReloadRestoresBodyShouldersAndKeepsTheMovingHand()
    {
        using var reloadAmmo = new ReloadAmmoFixture();
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var actor = gun.GetComponent<CharacterPresentation>().Animator;
        var prefabActor = Resources.Load<CharacterProfile>("ActiveCharacter").prefab.GetComponentInChildren<Animator>();
        var perspective = gun.GetComponent<PlayerPerspective>();
        var upper = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var elbow = actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var wrist = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var refLeft = prefabActor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var refRight = prefabActor.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var pin = gun.m4.support.GetComponentsInChildren<Transform>(true).Single(t => t.name == "L_MALE");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            gun.enabled = gun.motor.enabled = false;
            gun.motor.SetInputEnabled(true);
            gun.m4.Paused = false;
            Assert.IsTrue(gun.TryShoot());
            Assert.IsTrue(gun.TryReload());
            for (int i = 0; i < 75 && gun.m4.Elapsed < .75f && gun.m4.Motion == "mag_reload"; i++)
                yield return null;
            Assert.AreEqual("mag_reload", gun.m4.Motion);
            Assert.GreaterOrEqual(gun.m4.Elapsed, .75f);
            // Enter third person for the first time in the middle of an authored reach.
            float palmLength = 0;
            observer.capture = () => palmLength = Vector3.Distance(wrist.position, pin.position);
            yield return null;
            perspective.SetThirdPerson(true);
            yield return null;
            float worstSocket = 0f, worstTarget = 0f;
            for (int i = 0; i < 24; i++)
            {
                observer.capture = () =>
                {
                    worstSocket = Mathf.Max(worstSocket, Vector3.Distance(upper.localPosition, refLeft.localPosition),
                        Vector3.Distance(right.localPosition, refRight.localPosition));
                    float length = Vector3.Distance(upper.position, elbow.position) +
                        Vector3.Distance(elbow.position, wrist.position) + palmLength;
                    var goal = upper.position + Vector3.ClampMagnitude(pin.position - upper.position, length);
                    var palm = wrist.position + (wrist.position - elbow.position).normalized * palmLength;
                    worstTarget = Mathf.Max(worstTarget, Vector3.Distance(palm, goal));
                };
                yield return null;
            }
            Assert.Less(worstSocket, .015f, "Both shoulders return to their full-body sockets.");
            Assert.Less(worstTarget, .08f, "The moving source palm stays bound upon switching views.");

            perspective.SetThirdPerson(false);
            yield return null;
            float bend = 180f;
            observer.capture = () => bend = Vector3.Angle(elbow.position - upper.position, wrist.position - elbow.position);
            yield return null;
            Assert.Less(bend, 1f, "The first-person arm resumes the source's rigid silhouette.");
        }
        finally
        {
            observer.capture = null;
            Time.captureDeltaTime = previousDelta;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    internal static void Capture(Camera camera, string state)
    {
        var directory = Environment.GetEnvironmentVariable("NIGHTFALL_BLOCK_CAPTURES");
        if (string.IsNullOrEmpty(directory)) return;
        Directory.CreateDirectory(directory);
        const int width = 960, height = 540;
        var target = RenderTexture.GetTemporary(width, height, 24);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(directory, state + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }
    }
}
