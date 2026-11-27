using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CharacterRunTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator ThirdPersonSprintCarriesPropAcrossAndBelowChest()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        var perspective = motor.GetComponent<PlayerPerspective>();
        var animator = motor.GetComponent<CharacterPresentation>().Animator;
        var muzzle = motor.GetComponent<PlayerWeapon>().muzzle;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            // Use the open roadway; drive the production movement step directly because
            // the test runner releases cursor capture between frames in the editor.
            motor.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(4, .06f, -35), Quaternion.identity);
            motor.SetInputEnabled(true);
            perspective.SetThirdPerson(true);
            yield return null;
            Assert.IsTrue(perspective.IsThirdPerson);
            Vector3 idle = motor.transform.InverseTransformDirection(muzzle.forward);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            InputSystem.Update();
            float sampled = 0;
            float strideStart = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            for (float elapsed = 0; elapsed < 1.65f; elapsed += Time.deltaTime)
            {
                motor.SendMessage("MoveFromInput", Time.deltaTime);
                yield return null;
                if (elapsed < .70f) continue;
                Assert.Greater(animator.GetFloat("Speed"), 5.4f, "Expected running blend");
                Vector3 bore = motor.transform.InverseTransformDirection(muzzle.forward);
                Assert.Less(bore.x, Mathf.Min(-.18f, idle.x - .08f), "Barrel should turn left during a sprint");
                Assert.Less(bore.y, Mathf.Min(-.14f, idle.y - .08f), "Barrel should lower during a sprint");
                Vector3 shoulders = (left.position + right.position) * .5f;
                Vector3 tip = muzzle.position - shoulders;
                Assert.Less(Vector3.Dot(tip, (right.position - left.position).normalized), -.025f * animator.humanScale,
                    "Barrel tip should be on the left side of the animated torso");
                Assert.Less(Vector3.Dot(tip, motor.transform.up), -.04f * animator.humanScale,
                    "Barrel tip should stay below the shoulders");
                sampled += Time.deltaTime;
            }
            Assert.Greater(sampled, .60f, "Observe at least one complete sprint cycle");
            Assert.Greater(animator.GetCurrentAnimatorStateInfo(0).normalizedTime - strideStart, 1);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            previousKeyboard?.MakeCurrent();
            previousMouse?.MakeCurrent();
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
