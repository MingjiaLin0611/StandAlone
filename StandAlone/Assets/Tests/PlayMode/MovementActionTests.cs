using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MovementActionTests : GameInputFixture
{
    Keyboard keyboard, previousKeyboard;
    Mouse mouse, previousMouse;
    FirstPersonMotor motor;
    const float Dt = 1f / 60f;

    public IEnumerator LoadPort()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        previousKeyboard = Keyboard.current;
        previousMouse = Mouse.current;
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        motor.SetInputEnabled(true);
    }

    [TearDown]
    public void RemoveDevices()
    {
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        previousKeyboard?.MakeCurrent();
        previousMouse?.MakeCurrent();
    }

    void Move(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        InputSystem.Update();
        motor.SendMessage("MoveFromInput", Dt);
    }

    [UnityTest]
    public IEnumerator FireAndHoldAimInterruptSprintUntilShiftIsReleased()
    {
        yield return LoadPort();
        var weapon = motor.GetComponent<PlayerWeapon>();
        var perspective = motor.GetComponent<PlayerPerspective>();
        void Frame(bool sprint, bool left = false, bool right = false, double time = -1)
        {
            var buttons = new MouseState().WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right);
            InputSystem.QueueStateEvent(mouse, buttons, time);
            Move(sprint ? new[] { Key.W, Key.LeftShift } : new[] { Key.W });
            perspective.SendMessage("ReadGameplayInput");
            weapon.SendMessage("UpdateWeapon", true);
        }

        Frame(true);
        Assert.AreEqual(6f, motor.CurrentSpeed);
        Frame(true, left: true);
        Assert.AreEqual(WeaponState.Capacity - 1, weapon.State.Rounds);
        Assert.AreEqual(3.5f, motor.CurrentSpeed);
        Frame(true);
        Assert.AreEqual(WeaponState.Capacity - 1, weapon.State.Rounds);
        Assert.AreEqual(3.5f, motor.CurrentSpeed);
        Frame(false);
        Frame(true);
        Assert.AreEqual(6f, motor.CurrentSpeed);

        // Age the press on a fresh device, following the perspective fixture.
        InputSystem.RemoveDevice(mouse);
        mouse = InputSystem.AddDevice<Mouse>();
        Frame(true, right: true, time: InputState.currentTime - .35);
        Assert.IsTrue(weapon.IsAiming);
        Assert.AreEqual(3.5f, motor.CurrentSpeed);
        Frame(true, right: true);
        Assert.IsTrue(weapon.IsAiming);
        Frame(true);
        Assert.IsFalse(weapon.IsAiming);
        Assert.AreEqual(3.5f, motor.CurrentSpeed);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator JumpHeightDistanceAndObstacleClearance()
    {
        yield return LoadPort();
        var controller = motor.GetComponent<CharacterController>();
        float h = controller.height;
        Vector3 start = new Vector3(0f, 50f, 0f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = start + Vector3.down * .5f;
        floor.transform.localScale = new Vector3(10, 1, 12);
        var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            void ResetRun()
            {
                motor.transform.SetPositionAndRotation(start + Vector3.up * (.08f + h * .5f - controller.center.y), Quaternion.identity);
                Physics.SyncTransforms();
                controller.Move(Vector3.down * .3f);
                Move();
                Assert.IsTrue(controller.isGrounded);
            }
            barrier.SetActive(false);
            foreach (var mode in new[] { "standing", "walking", "running" })
            {
                ResetRun();
                var origin = motor.transform.position;
                var travel = mode == "running" ? new[] { Key.W, Key.LeftShift } :
                    mode == "walking" ? new[] { Key.W } : new Key[0];
                var jump = new Key[travel.Length + 1];
                travel.CopyTo(jump, 0);
                jump[travel.Length] = Key.Space;
                float peak = 0;
                int tick = 0;
                do
                {
                    // Press a second time in mid-air to check the same arc is retained.
                    Move(tick == 0 || tick == 11 ? jump : travel);
                    peak = Mathf.Max(peak, motor.transform.position.y - origin.y);
                    tick++;
                }
                while (!controller.isGrounded && tick < 90);
                Assert.That(peak, Is.InRange(h / 3f, h * .44f));
                Assert.That(tick * Dt, Is.InRange(.44f, .60f));
                float distance = motor.transform.position.z - origin.z;
                float speed = mode == "running" ? 6f : mode == "walking" ? 3.5f : 0f;
                Assert.AreEqual(speed * tick * Dt, distance, .04f);
                Debug.Log($"PORT_JUMP {mode} apex={peak:F3}m range={distance:F3}m airtime={tick * Dt:F3}s");
            }
            barrier.SetActive(true);
            foreach (float height in new[] { h / 3f, h / 2f })
            {
                float depth = height < h * .4f ? .18f : 2f;
                barrier.transform.localScale = new Vector3(3, height, depth);
                barrier.transform.position = start + new Vector3(0, height * .5f, 1.51f + depth * .5f);
                ResetRun();
                Move(Key.Space, Key.W, Key.LeftShift);
                for (int i = 0; i < 39; i++) Move(Key.W, Key.LeftShift);
                if (height < h * .4f) Assert.Greater(motor.transform.position.z, start.z + 2.2f);
                else Assert.Less(motor.transform.position.z, start.z + 1.6f);
            }
        }
        finally
        {
            Object.Destroy(barrier);
            Object.Destroy(floor);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
