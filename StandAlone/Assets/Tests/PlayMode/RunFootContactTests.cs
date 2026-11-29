using System;
using System.Collections;
using System.IO;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class RunFootContactTests : GameInputFixture
{
    // Read one rigidly weighted outsole vertex from the rendered shoe. BlockSaki's
    // boot is part of the shin mesh, so its humanoid toe bone cannot measure slip.
    class Sole
    {
        Transform bone;
        Vector3 local;
        public Vector3 Point => bone.TransformPoint(local);

        public Sole(Animator actor, RunFootContacts.Shoe shoe)
        {
            Assert.IsNotNull(shoe.bone);
            float best = float.PositiveInfinity;
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || !skin.sharedMesh) continue;
                var bones = skin.bones;
                var mesh = skin.sharedMesh;
                var weights = mesh.boneWeights;
                var vertices = mesh.vertices;
                var bind = mesh.bindposes;
                for (int i = 0; i < weights.Length; i++)
                {
                    int index = weights[i].boneIndex0;
                    var joint = bones[index];
                    if (joint != shoe.bone || weights[i].weight0 < .99f) continue;
                    var candidate = bind[index].MultiplyPoint3x4(vertices[i]);
                    float score = Vector3.Distance(shoe.WorldPoint, joint.TransformPoint(candidate));
                    if (score >= best) continue;
                    best = score;
                    bone = joint;
                    local = candidate;
                }
            }
            Assert.IsNotNull(bone);
            Assert.Less(best, .0001f, "The landmark must coincide with a rendered outsole vertex.");
        }
    }

    [UnityTest] public IEnumerator DetailedRun() => Measure(false);
    [UnityTest] public IEnumerator BlockRun() => Measure(true);

    [UnityTest] public IEnumerator BlockStrafe() => Measure(true, Key.D);
    [UnityTest] public IEnumerator DetailedBackwardDiagonal() => Measure(false, Key.S, Key.A);

    IEnumerator Measure(bool block, Key key = Key.W, Key extra = Key.None)
    {
        if (block) UseBlockSaki(); else UseDetailedSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        motor.enabled = false;
        motor.SetInputEnabled(true);
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(true);
        yield return null;
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        var contacts = actor.GetComponentInParent<RunFootContacts>();
        Assert.IsNotNull(contacts);
        var soles = new[] { new Sole(actor, contacts.left), new Sole(actor, contacts.right) };
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        float originalScale = Time.timeScale;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        var originalDt = Time.captureDeltaTime;
        string output = Environment.GetEnvironmentVariable("NIGHTFALL_FOOT_FRAMES");
        var cam = new GameObject("Run side camera").AddComponent<Camera>();
        cam.CopyFrom(motor.view);
        cam.enabled = false;
        cam.fieldOfView = 32;
        var rt = RenderTexture.GetTemporary(640, 360, 24);
        var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = new Vector3(0, 49.5f, 0);
        floor.transform.localScale = new Vector3(64, 1, 96);
        int expectedSteps = 0;
        try
        {
            foreach (int fps in new[] { 30, 60, 120 })
            {
                float dt = 1f / fps;
                Time.captureDeltaTime = dt;
                // Empty flat strip above the port. Same floor and spawn for both models.
                if (!string.IsNullOrEmpty(output) && fps == 30)
                {
                    // Ground stripes at fixed world coordinates expose sliding in the side view.
                    for (int z = -18; z <= 0; z++)
                    {
                        var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Object.Destroy(stripe.GetComponent<Collider>());
                        stripe.transform.position = new Vector3(0, 50.003f, z);
                        stripe.transform.localScale = new Vector3(3, .006f, .04f);
                        stripe.transform.SetParent(floor.transform, true);
                        var props = new MaterialPropertyBlock();
                        props.SetColor("_BaseColor", Color.black);
                        stripe.GetComponent<Renderer>().SetPropertyBlock(props);
                    }
                }
                motor.transform.SetPositionAndRotation(new Vector3(0, 50.02f, -18), Quaternion.identity);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, (extra == Key.None ? new KeyboardState(Key.LeftShift, key) : new KeyboardState(Key.LeftShift, key, extra)));
                InputSystem.Update();
                for (int i = 0; i < fps; i++)
                {
                    motor.SendMessage("MoveFromInput", dt);
                    yield return null;
                }

                Assert.That(actor.GetFloat("Speed"), Is.EqualTo(6f).Within(.02f));
                var direction = motor.LocalVelocity.normalized;
                var stride = contacts.ForDirection(direction);
                Assert.Greater(stride.distance, .1f);
                Assert.AreEqual(6f * RunFootContacts.ClipPeriod / stride.distance, actor.speed, .012f);
                Assert.Greater(Vector3.Dot(direction, new Vector3(actor.GetFloat("MoveX"), 0, actor.GetFloat("MoveZ"))), .99f);
                actor.Play("Base Layer.Walk", 0, 0);
                actor.Update(0);
                var start = motor.transform.position;
                var anchors = new Vector3[2];
                var planted = new bool[2];
                float maxSlip = 0, low = float.PositiveInfinity, high = float.NegativeInfinity;
                int steps = 0;
                string dir = string.IsNullOrEmpty(output) ? null : Path.Combine(output, (block ? "block" : "saki") + "-" + key + extra + "-" + fps);
                if (dir != null) Directory.CreateDirectory(dir);
                using var csv = dir == null ? null : new StreamWriter(Path.Combine(dir, "track.csv"));
                csv?.WriteLine("tick,phase,rootZ,leftX,leftY,leftZ,rightX,rightY,rightZ");
                for (int frame = 0; frame < 2 * fps; frame++)
                {
                    motor.SendMessage("MoveFromInput", dt);
                    int tick = frame;
                    observer.capture = () =>
                    {
                        float phase = actor.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        Vector3 l = soles[0].Point, r = soles[1].Point;
                        csv?.WriteLine(FormattableString.Invariant($"{tick},{phase:F5},{motor.transform.position.z:F5},{l.x:F5},{l.y:F5},{l.z:F5},{r.x:F5},{r.y:F5},{r.z:F5}"));
                        for (int side = 0; side < 2; side++)
                        {
                            float p = Mathf.Repeat(phase + .5f * side, 1);
                            bool contact = p <= .26f;
                            var point = side == 0 ? l : r;
                            if (contact)
                            {
                                if (!planted[side]) anchors[side] = point;
                                else maxSlip = Mathf.Max(maxSlip, Vector3.Distance(anchors[side], point));
                                low = Mathf.Min(low, point.y - 50);
                                high = Mathf.Max(high, point.y - 50);
                            }
                            if (!contact && planted[side]) steps++;
                            planted[side] = contact;
                        }
                        if (dir != null && fps == 30 && tick < fps)
                        {
                            cam.transform.position = motor.transform.position + new Vector3(4.15f, 1.0f, 0);
                            cam.transform.LookAt(motor.transform.position + Vector3.up * .93f);
                            BlockLocomotionCapture.SaveFrame(cam, rt, image, Path.Combine(dir, tick.ToString("D3") + ".png"));
                        }
                    };
                    yield return null;
                }
                float distance = Vector3.Dot(motor.transform.position - start, direction);
                Debug.Log($"FOOT_CONTACT block={block} fps={fps} distance={distance:F4} steps={steps} maxSlip={maxSlip:F4} height={low:F4}..{high:F4}");
                Assert.AreEqual(12f, distance, .02f);
                Assert.Less(maxSlip, .01f, "Support point drift over one stance, metres.");
                Assert.Greater(low, -.01f);
                Assert.Less(high, .01f);
                Assert.AreEqual(2 * distance / stride.distance, steps, 1.1f, "Two landings per calibrated stride.");
                if (fps == 30) expectedSteps = steps;
                else Assert.AreEqual(expectedSteps, steps, "Complete steps in the same two-second run.");
            }

            Time.timeScale = 0;
            yield return null;
            float pausedPhase = actor.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return null;
            Assert.AreEqual(pausedPhase, actor.GetCurrentAnimatorStateInfo(0).normalizedTime, .0001f);
            Time.timeScale = originalScale;
            var perspective = motor.GetComponent<PlayerPerspective>();
            perspective.SetThirdPerson(false);
            yield return null;
            Assert.AreEqual(AnimatorUpdateMode.Normal, actor.updateMode);
            Assert.AreEqual(6f * RunFootContacts.ClipPeriod / contacts.ForDirection(motor.LocalVelocity.normalized).distance, actor.speed, .01f);
            perspective.SetThirdPerson(true);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            for (int tick = 0; tick < 30; tick++)
            {
                motor.SendMessage("MoveFromInput", Time.captureDeltaTime);
                yield return null;
            }
            Assert.AreEqual(1f, actor.speed);
            Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, actor.updateMode);
            Assert.Less(contacts.transform.localPosition.sqrMagnitude, .0001f, "Idle restores the prepared model origin.");
        }
        finally
        {
            Time.timeScale = originalScale;
            Time.captureDeltaTime = originalDt;
            observer.capture = null;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            previousKeyboard?.MakeCurrent();
            previousMouse?.MakeCurrent();
            Object.Destroy(floor);
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(image);
            Object.Destroy(cam.gameObject);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}