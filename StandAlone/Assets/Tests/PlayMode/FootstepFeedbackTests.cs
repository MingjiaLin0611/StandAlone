using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FootstepFeedbackTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator MovementIsSilentAndCameraSettlesAtRest()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        var motor = view.player;
        motor.enabled = false;
        var keyboardBefore = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouseBefore = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var captureBefore = Time.captureDeltaTime;
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        try
        {
            Time.captureDeltaTime = 1f / 60;
            motor.transform.SetPositionAndRotation(new Vector3(2, .08f, -44), Quaternion.identity);
            Physics.SyncTransforms();
            view.SetPause(true);
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "脚步音色"));
            view.SetPause(false);
            var guard = Object.FindFirstObjectByType<HarborGuardView>();
            var sources = motor.GetComponents<AudioSource>().Concat(guard.GetComponents<AudioSource>()).ToArray();
            float home = motor.view.transform.localPosition.y;
            for (int gait = 0; gait < 2; gait++)
            {
                float min = home, max = home;
                bool heardStep = false;
                void ObserveContact()
                {
                    heardStep |= sources.Any(s => s.clip && (s.clip.name.StartsWith("Sole") || s.clip.name.StartsWith("Heel")));
                    var height = motor.view.transform.localPosition.y;
                    min = Mathf.Min(min, height);
                    max = Mathf.Max(max, height);
                }
                var input = gait == 0 ? new KeyboardState(Key.W) : new KeyboardState(Key.W, Key.LeftShift);
                InputSystem.QueueStateEvent(keyboard, input);
                InputSystem.Update();
                for (int frame = 0; frame < 150; frame++)
                {
                    observer.capture = ObserveContact;
                    motor.SetInputEnabled(true);
                    motor.SendMessage("MoveFromInput", Time.captureDeltaTime);
                    yield return null;
                }
                Assert.IsFalse(heardStep, "Walking and sprinting must leave footwear audio silent");
                Assert.That(max - min, Is.InRange(.006f, .07f), "Visible camera excursion, metres");
            }
            observer.capture = null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            for (int frame = 0; frame < 36; frame++)
            {
                motor.SendMessage("MoveFromInput", Time.captureDeltaTime);
                yield return null;
            }
            Assert.AreEqual(home, motor.view.transform.localPosition.y, .001f);
        }
        finally
        {
            observer.capture = null;
            Time.captureDeltaTime = captureBefore;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            keyboardBefore?.MakeCurrent();
            mouseBefore?.MakeCurrent();
        }
    }
}
