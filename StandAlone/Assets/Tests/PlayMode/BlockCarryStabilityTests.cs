using System.Collections;
using System.Collections.Generic;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class BlockCarryStabilityTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator FirstPersonSprintBobsThePropWithoutTwistingTheArms() => Measure(false);

    [UnityTest]
    public IEnumerator ThirdPersonSprintCarriesThePropWithTheTorso() => Measure(true);

    IEnumerator Measure(bool thirdPerson)
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var presentation = motor.GetComponent<CharacterPresentation>();
        var animator = presentation.Animator;
        var frame = thirdPerson ? motor.transform : motor.view.transform;
        var bones = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        var joints = System.Array.ConvertAll(bones, animator.GetBoneTransform);
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        float oldDelta = Time.captureDeltaTime;
        var failures = new List<string>();
        try
        {
            Time.captureDeltaTime = 0;
            motor.enabled = gun.enabled = false;
            motor.GetComponent<PlayerPerspective>().SetThirdPerson(thirdPerson);
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            Physics.SyncTransforms();
            motor.SetInputEnabled(true);
            gun.m4.Play("base");
            gun.m4.Paused = false;
            foreach (bool running in new[] { false, true })
            {
                InputSystem.QueueStateEvent(keyboard, running ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                InputSystem.Update();
                float speed = MovementSpeed.Resolve(running, false);
                float deadline = Time.realtimeSinceStartup + 8f;
                var first = new Quaternion[joints.Length];
                var previous = new Quaternion[joints.Length];
                var sweep = new float[joints.Length];
                var step = new float[joints.Length];
                int samples = 0;
                float settledTime = 0f, cycles = 0f, initialPhase = 0f;
                float minHeight = float.PositiveInfinity, maxHeight = float.NegativeInfinity;
                float minSide = float.PositiveInfinity, maxSide = float.NegativeInfinity;
                float minGameplayHeight = float.PositiveInfinity, maxGameplayHeight = float.NegativeInfinity;
                while ((cycles < 1.5f || samples < 12) && Time.realtimeSinceStartup < deadline)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    observer.capture = () =>
                    {
                        if (Mathf.Abs(animator.GetFloat("Speed") - speed) > .18f && samples == 0) return;
                        settledTime += Time.unscaledDeltaTime;
                        if (settledTime < .3f) return;
                        float phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        if (samples == 0) initialPhase = phase;
                        cycles = phase - initialPhase;
                        var carry = frame.InverseTransformPoint(gun.weaponRoot.position);
                        minHeight = Mathf.Min(minHeight, carry.y);
                        maxHeight = Mathf.Max(maxHeight, carry.y);
                        minSide = Mathf.Min(minSide, carry.x);
                        maxSide = Mathf.Max(maxSide, carry.x);
                        float gameplayY = frame.InverseTransformPoint(presentation.GameplayPoint(gun.weaponRoot.position)).y;
                        minGameplayHeight = Mathf.Min(minGameplayHeight, gameplayY);
                        maxGameplayHeight = Mathf.Max(maxGameplayHeight, gameplayY);
                        for (int i = 0; i < joints.Length; i++)
                        {
                            var rotation = Quaternion.Inverse(frame.rotation) * joints[i].rotation;
                            if (samples == 0) first[i] = previous[i] = rotation;
                            sweep[i] = Mathf.Max(sweep[i], Quaternion.Angle(first[i], rotation));
                            step[i] = Mathf.Max(step[i], Quaternion.Angle(previous[i], rotation));
                            previous[i] = rotation;
                        }
                        samples++;
                    };
                    yield return null;
                }
                Assert.GreaterOrEqual(cycles, 1.5f, $"Expected moving legs through a complete stride at speed {speed}.");
                float rise = maxHeight - minHeight, sway = maxSide - minSide;
                Debug.Log($"BLOCK CARRY RANGE third={thirdPerson} speed={speed:F1} rise={rise:F4} m sway={sway:F4} m");
                if (running)
                {
                    Assert.That(rise, Is.InRange(.014f, thirdPerson ? .20f : .020f), "Visible vertical travel during a stride.");
                    if (!thirdPerson) Assert.That(sway, Is.InRange(.008f, .012f), "Visible lateral travel during a stride.");
                }
                else if (!thirdPerson) Assert.Less(rise + sway, .002f, "Walking keeps the existing steady view.");
                if (!thirdPerson) Assert.Less(maxGameplayHeight - minGameplayHeight, .001f,
                    "The animated carry height must not change the gameplay reference.");
                for (int i = 0; i < joints.Length; i++)
                {
                    string result = $"{bones[i]} sweep={sweep[i]:F2}° frame={step[i]:F2}°";
                    Debug.Log($"BLOCK CARRY third={thirdPerson} speed={speed:F1} {result}");
                    if (sweep[i] > 1.5f || step[i] > .8f) failures.Add($"speed={speed:F1} {result}");
                }
            }
        }
        finally
        {
            Time.captureDeltaTime = oldDelta;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            oldMouse?.MakeCurrent();
            oldKeyboard?.MakeCurrent();
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
