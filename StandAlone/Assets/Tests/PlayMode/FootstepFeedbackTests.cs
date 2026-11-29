using System.Collections;
using System.Collections.Generic;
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
    public IEnumerator ShoesSoundOnAnimatedContactsAndCameraSettlesAtRest()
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
        bool toggled = false;
        Button shoes = null;
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        try
        {
            Time.captureDeltaTime = 1f / 60;
            motor.transform.SetPositionAndRotation(new Vector3(2, .08f, -44), Quaternion.identity);
            Physics.SyncTransforms();
            view.SetPause(true);
            shoes = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "脚步音色");
            var label = shoes.GetComponentInChildren<Text>();
            view.SetPause(false);
            var animator = motor.GetComponent<CharacterPresentation>().Animator;
            var sources = motor.GetComponents<AudioSource>();
            float home = motor.view.transform.localPosition.y;
            for (int gait = 0; gait < 2; gait++)
            {
                if (gait == 1)
                {
                    view.SetPause(true);
                    shoes.onClick.Invoke();
                    toggled = true;
                    view.SetPause(false);
                }
                string prefix = label.text.Contains("高跟鞋") ? "Heel" : "Sole";
                var played = new HashSet<string>();
                var previous = sources.Select(s => s.clip).ToArray();
                float min = home, max = home;
                int contact = -1, offBeat = 0;
                void ObserveContact()
                {
                    int now = Mathf.FloorToInt(2 * animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
                    for (int i = 0; i < sources.Length; i++)
                    {
                        var clip = sources[i].clip;
                        if (clip != previous[i] && clip && clip.name.StartsWith(prefix))
                        {
                            played.Add(clip.name);
                            if (now == contact) offBeat++;
                        }
                        previous[i] = clip;
                    }
                    contact = now;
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
                Debug.Log($"FOOTSTEP_CAPTURE {prefix} variants={string.Join(",", played)} phase={animator.GetCurrentAnimatorStateInfo(0).normalizedTime:F2} contacts={contact} channels={sources.Length} speed={motor.LocalVelocity.magnitude:F2} pos={motor.transform.position} grounded={motor.GetComponent<CharacterController>().isGrounded} excursion={max-min:F4} m");
                Assert.AreEqual(4, played.Count, prefix);
                Assert.Zero(offBeat, "Every sound starts on a base-layer foot contact");
                Assert.That(max - min, Is.InRange(.006f, .07f), "Visible camera excursion, metres");
            }
            observer.capture = null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            var resting = sources.Select(s => s.clip).ToArray();
            for (int frame = 0; frame < 36; frame++)
            {
                motor.SendMessage("MoveFromInput", Time.captureDeltaTime);
                yield return null;
            }
            CollectionAssert.AreEqual(resting, sources.Select(s => s.clip).ToArray());
            Assert.AreEqual(home, motor.view.transform.localPosition.y, .001f);
        }
        finally
        {
            observer.capture = null;
            if (toggled) shoes.onClick.Invoke();
            Time.captureDeltaTime = captureBefore;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            keyboardBefore?.MakeCurrent();
            mouseBefore?.MakeCurrent();
        }
    }
}
