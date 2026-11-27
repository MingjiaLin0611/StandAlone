using System;
using System.Collections;
using System.IO;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class BlockLocomotionCapture : GameInputFixture
{
    const int Width = 960, Height = 540;
    const int TicksPerSecond = 60, FramesPerSecond = 12;

    [UnityTest]
    public IEnumerator RecordEquippedWalkAndRunInBothPerspectives()
    {
        string output = Environment.GetEnvironmentVariable("NIGHTFALL_BLOCK_MOTION_FRAMES");
        if (string.IsNullOrWhiteSpace(output)) yield break;
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        var perspective = motor.GetComponent<PlayerPerspective>();
        var gun = motor.GetComponent<PlayerWeapon>();
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        var outside = new GameObject("Movement review camera").AddComponent<Camera>();
        outside.CopyFrom(motor.view);
        outside.enabled = false;
        outside.fieldOfView = 33f;
        outside.aspect = (float)Width / Height;
        float originalAspect = motor.view.aspect;
        float originalStep = Time.captureDeltaTime;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var target = RenderTexture.GetTemporary(Width, Height, 24);
        var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            // The runner may release the cursor. Step the actual controller once per tick, with the same held keys as gameplay.
            motor.view.aspect = (float)Width / Height;
            motor.enabled = false;
            motor.SetInputEnabled(true);
            gun.enabled = false;
            gun.m4.Play("base");
            gun.m4.Paused = false;
            yield return null;
            foreach (bool third in new[] { false, true })
            foreach (bool run in new[] { false, true })
            {
                string directory = Path.Combine(output, (third ? "third-" : "first-") + (run ? "run" : "walk"));
                Directory.CreateDirectory(directory);
                perspective.SetThirdPerson(third);
                Time.captureDeltaTime = 0;
                motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, run ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                InputSystem.Update();

                // Speed damping uses unscaled time. Warm up in the normal game clock, then switch
                // to the fixed simulation clock only for the sequence we will encode.
                float speed = MovementSpeed.Resolve(run, false);
                float deadline = Time.realtimeSinceStartup + 6f;
                int stable = 0;
                while (stable < 4 && Time.realtimeSinceStartup < deadline)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    yield return null;
                    stable = Mathf.Abs(actor.GetFloat("Speed") - speed) < .35f ? stable + 1 : 0;
                }
                Assert.That(stable, Is.EqualTo(4), $"{directory}: expected {speed:F1} m/s, actual {actor.GetFloat("Speed"):F2}, motor {motor.LocalVelocity.z:F2}");
                Time.captureDeltaTime = 1f / TicksPerSecond;
                motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
                Physics.SyncTransforms();
                yield return null;
                Vector3 start = motor.transform.position;
                int count = 0;
                for (int tick = 0; tick < TicksPerSecond; tick++)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    if (tick % (TicksPerSecond / FramesPerSecond) == 0)
                    {
                        observer.capture = () =>
                        {
                            if (third)
                            {
                                // Track alongside the open road. This angle keeps the grip, gait and both feet in view.
                                outside.transform.position = motor.transform.TransformPoint(new Vector3(2.2f, 1.28f, 2.72f));
                                outside.transform.LookAt(motor.transform.TransformPoint(new Vector3(0, .89f, .05f)));
                            }
                            SaveFrame(third ? outside : motor.view, target, pixels, Path.Combine(directory, count.ToString("D3") + ".png"));
                            count++;
                        };
                    }
                    yield return null;
                }
                Assert.That(count, Is.EqualTo(FramesPerSecond));
                Assert.That(motor.transform.position.z - start.z, Is.GreaterThan(.8f * MovementSpeed.Resolve(run, false)));
            }
        }
        finally
        {
            observer.capture = null;
            Time.captureDeltaTime = originalStep;
            motor.view.aspect = originalAspect;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            previousKeyboard?.MakeCurrent();
            previousMouse?.MakeCurrent();
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
            Object.Destroy(outside.gameObject);
            Object.Destroy(observer);
            gun.enabled = motor.enabled = true;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    internal static void SaveFrame(Camera camera, RenderTexture target, Texture2D pixels, string path)
    {
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
        }
    }
}
