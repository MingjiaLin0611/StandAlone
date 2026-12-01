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
    static readonly int[] FrameRates = { 30, 60, 120 };

    [UnityTest]
    public IEnumerator MovementIsSilentAndCameraSettlesAtRest([ValueSource(nameof(FrameRates))] int fps)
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
            Time.captureDeltaTime = 1f / fps;
            motor.transform.SetPositionAndRotation(new Vector3(2, .08f, -44), Quaternion.identity);
            Physics.SyncTransforms();
            view.SetPause(true);
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "脚步音色"));
            view.SetPause(false);
            var guards = Object.FindObjectsByType<HarborGuardView>(FindObjectsSortMode.None);
            var sources = motor.GetComponents<AudioSource>().Concat(guards.SelectMany(g => g.GetComponents<AudioSource>())).ToArray();
            float home = motor.view.transform.localPosition.y;
            for (int gait = 0; gait < 2; gait++)
            {
                float min = home, max = home;
                var previous = motor.view.transform.localPosition;
                float peakSpeed = 0f;
                bool heardStep = false;
                void ObserveContact()
                {
                    heardStep |= sources.Any(s => s.clip && (s.clip.name.StartsWith("Sole") || s.clip.name.StartsWith("Heel")));
                    var position = motor.view.transform.localPosition;
                    peakSpeed = Mathf.Max(peakSpeed, Vector3.Distance(position, previous) * fps);
                    previous = position;
                    var height = position.y;
                    min = Mathf.Min(min, height);
                    max = Mathf.Max(max, height);
                }
                var input = gait == 0 ? new KeyboardState(Key.W) : new KeyboardState(Key.W, Key.LeftShift);
                InputSystem.QueueStateEvent(keyboard, input);
                InputSystem.Update();
                for (int frame = 0; frame < 2 * fps; frame++)
                {
                    observer.capture = ObserveContact;
                    motor.SetInputEnabled(true);
                    motor.SendMessage("MoveFromInput", Time.captureDeltaTime);
                    yield return null;
                }
                Assert.IsFalse(heardStep, "Walking and sprinting must leave footwear audio silent");
                Debug.Log($"CAMERA_GAIT fps={fps} gait={gait} range={(max - min) * 1000:F2} mm peak={peakSpeed:F3} m/s");
                Assert.That(max - min, Is.InRange(.003f, gait == 0 ? .010f : .015f), "Camera excursion, metres");
                Assert.Less(peakSpeed, gait == 0 ? .09f : .17f, "Peak camera bob speed, metres per second");
            }
            observer.capture = null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            for (int frame = 0; frame < fps / 2; frame++)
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
