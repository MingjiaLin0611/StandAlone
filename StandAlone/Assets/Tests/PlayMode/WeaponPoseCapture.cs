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

[DefaultExecutionOrder(30000)]
public class PoseFrameObserver : MonoBehaviour
{
    public System.Action capture;
    void LateUpdate()
    {
        var action=capture;
        capture=null;
        action?.Invoke();
    }
}

public class WeaponPoseCapture : GameInputFixture
{
    static readonly string Output = "../staging/grip-review";
    internal static Color32[] Shot(Camera cam, string name, bool samplePixels=false)
    {
        var rt = RenderTexture.GetTemporary(640,360,24);
        var oldTarget = cam.targetTexture;
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest {destination = rt});
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        image.Apply();
        Directory.CreateDirectory(Output);
        File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        var pixels = samplePixels ? image.GetPixels32() : null;
        Object.Destroy(image);
        cam.targetTexture = oldTarget;
        RenderTexture.active = oldActive;
        RenderTexture.ReleaseTemporary(rt);
        return pixels;
    }

    // Render the same pose with only triangles weighted to one hand removed. This works
    // with Unity's per-frame skinning cache and measures occlusion by the actual rifle.
    static Mesh WithoutHand(SkinnedMeshRenderer skin, Transform hand)
    {
        var original = skin.sharedMesh;
        var mesh = Object.Instantiate(original);
        var weights = original.GetAllBoneWeights();
        var counts = original.GetBonesPerVertex();
        var belongs = skin.bones.Select(b => b && b.IsChildOf(hand)).ToArray();
        var hide = new bool[original.vertexCount];
        int cursor = 0;
        for (int v = 0; v < counts.Length; v++)
        {
            float weight = 0;
            for (int j = 0; j < counts[v]; j++)
            {
                var influence = weights[cursor++];
                if (belongs[influence.boneIndex]) weight += influence.weight;
            }
            hide[v] = weight > .5f;
        }
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            var indices = original.GetTriangles(sub);
            var kept = new System.Collections.Generic.List<int>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                if (hide[indices[i]] && hide[indices[i+1]] && hide[indices[i+2]]) continue;
                kept.Add(indices[i]); kept.Add(indices[i+1]); kept.Add(indices[i+2]);
            }
            mesh.SetTriangles(kept,sub,false);
        }
        return mesh;
    }

#if !UNITY_EDITOR
    [UnityTest]
    public IEnumerator WindowsPlayerLookAngles()
    {
        using var reloadAmmo = new ReloadAmmoFixture();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        motor.enabled = false;
        // A click from the desktop must not switch this fixed-angle capture into ADS.
        motor.GetComponent<PlayerPerspective>().enabled = false;
        var gun = motor.GetComponent<PlayerWeapon>();
        gun.enabled = false;
        gun.m4.Play("base");
        var pitch = typeof(FirstPersonMotor).GetField("pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        string folder = System.Environment.GetEnvironmentVariable("NIGHTFALL_POSE_OUTPUT") ??
            Path.Combine(Application.temporaryCachePath, "PortLookAngles");
        Directory.CreateDirectory(folder);
        int site = 0;
        foreach (var position in new[]{motor.transform.position, new Vector3(4,.06f,-35), new Vector3(-7,.06f,7)})
        {
            motor.transform.SetPositionAndRotation(position, Quaternion.Euler(0, site*106-20,0));
            foreach (int angle in new[]{0,-35,-60,-80,45,80})
            {
                pitch.SetValue(motor, (float)angle);
                for (int i=0;i<4;i++) yield return null;
                yield return new WaitForEndOfFrame();
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,$"site-{site}-{angle}.png"),frame.EncodeToPNG());
                Object.Destroy(frame);
            }
            site++;
        }
        // The warehouse shutters give the fingertips a continuous background.
        motor.transform.SetPositionAndRotation(new Vector3(4,.06f,-35), Quaternion.Euler(0,86,0));
        pitch.SetValue(motor, -15f);
        motor.SetInputEnabled(true);
        gun.m4.Paused = false;
        gun.enabled = true;
        const int frameRate = 60;
        const int leadIn = 30;
        bool record = System.Environment.GetEnvironmentVariable("NIGHTFALL_RECORD_RELOAD") == "1";
        string sequence = Path.Combine(folder, "sequence");
        if (record) Directory.CreateDirectory(sequence);
        var marks = new[]{.45f, .85f, 1.43f, 1.8f};
        float oldDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / frameRate;
        try
        {
            int totalFrames = leadIn + 1;
            int nextMark = 0;
            for (int i = 0; i < totalFrames; i++)
            {
                // Drive the normal fire and reload entry points. Leave some settled hip
                // frames at both ends to make the handoff back to idle visible.
                if (i == 4) Assert.IsTrue(gun.TryShoot());
                if (i == leadIn)
                {
                    Assert.IsTrue(gun.TryReload());
                    totalFrames += Mathf.CeilToInt((gun.m4.Duration + .5f) * frameRate);
                }
                yield return null;
                // The unattended Windows test can lose foreground focus between frames.
                gun.m4.Paused = false;
                yield return new WaitForEndOfFrame();
                bool marked = gun.m4.Motion == "mag_reload" && nextMark < marks.Length &&
                    gun.m4.Elapsed >= marks[nextMark];
                if (!record && !marked) continue;
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (record)
                    File.WriteAllBytes(Path.Combine(sequence, $"frame-{i:D4}.jpg"), frame.EncodeToJPG(92));
                if (marked)
                {
                    float mark = marks[nextMark++];
                    var muzzle = motor.view.WorldToViewportPoint(gun.muzzle.position);
                    Assert.That(muzzle.y, Is.InRange(.10f, .98f), $"Muzzle leaves the reload frame at {mark:F2}s");
                    File.WriteAllBytes(Path.Combine(folder,$"reload-{Mathf.RoundToInt(mark*100)}.png"), frame.EncodeToPNG());
                }
                Object.Destroy(frame);
            }
            Assert.AreEqual(marks.Length, nextMark);
            Assert.AreEqual("base", gun.m4.Motion);
        }
        finally
        {
            Time.captureDeltaTime = oldDelta;
        }

    }
#endif

    [UnityTest]
    public IEnumerator HandsAtPortLookAngles()
    {
        UseDetailedSaki();
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        motor.enabled = false;
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        var pitch = typeof(FirstPersonMotor).GetField("pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var meshes = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var arms = meshes.Where(s => s.enabled).Select(s => (skin:s, original:s.sharedMesh,
            left:WithoutHand(s,actor.GetBoneTransform(HumanBodyBones.LeftHand)),
            right:WithoutHand(s,actor.GetBoneTransform(HumanBodyBones.RightHand)))).ToArray();
        gun.m4.Play("base");
        var origin = motor.transform.position;
        int minimum = int.MaxValue;
        foreach (int site in new[]{0,1,2})
        {
            motor.transform.position = site==0 ? origin : site==1 ? new Vector3(4,.06f,-35) : new Vector3(-7,.06f,7);
            motor.transform.rotation = Quaternion.Euler(0,site * 106 - 20,0);
            foreach (int angle in new[]{0,-35,-60,-80,45,80})
            {
                pitch.SetValue(motor,(float)angle);
                yield return null;
                yield return null;
                observer.capture = () => {
                    string name = $"pitch-{site}-{angle}";
                    var full = Shot(motor.view,name,true);
                    foreach (var side in new[]{"left","right"})
                    {
                        foreach (var m in arms) m.skin.sharedMesh = side=="left" ? m.left : m.right;
                        var masked = Shot(motor.view,name+"-"+side,true);
                        foreach (var m in arms) m.skin.sharedMesh = m.original;
                        int visible = 0;
                        for (int i=0;i<full.Length;i++)
                            if (Mathf.Abs(full[i].r-masked[i].r)+Mathf.Abs(full[i].g-masked[i].g)+Mathf.Abs(full[i].b-masked[i].b)>75) visible++;
                        minimum = Mathf.Min(minimum,visible);
                        Debug.Log($"HAND VIEW {site} {angle} {side} {visible}");
                    }

                };
                yield return null;
            }
        }
        foreach (var m in arms) {Object.Destroy(m.left);Object.Destroy(m.right);}
        Assert.Greater(minimum,20);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator FirstPersonFramingAndPerspectiveRoundTrip()
    {
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var eye = gun.motor.view;
        var presenter = gun.GetComponent<CharacterPresentation>();
        var shoulder = presenter.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var perspective = gun.GetComponent<PlayerPerspective>();
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        var rifle = gun.m4;
        var receiver = rifle.receiver.GetComponentsInChildren<Transform>()
            .Single(t => t.name == "REAR_GRIP");
        var frontSight = rifle.receiver.GetComponentsInChildren<Transform>()
            .Single(t => t.name == "FARTHEST_SIGHT_Z");

        // Capture after animator, camera, weapon and IK have all evaluated the frame.
        // Use the dimensions of the reference regardless of editor Game view shape.
        float oldAspect = eye.aspect;
        float oldDelta = Time.captureDeltaTime;
        eye.aspect = 16f / 9f;
        Time.captureDeltaTime = 0;
        try
        {
            gun.enabled = false;
            rifle.Paused = false;
            rifle.Play("base");
            yield return new WaitForSecondsRealtime(.35f);

            Vector3 muzzle = default, sight = default, grip = default;
            float cant = 0f, heading = 0f;
            observer.capture = () => {
                var up = eye.transform.InverseTransformDirection(rifle.barrelSocket.up);
                var axis = eye.transform.InverseTransformDirection(gun.muzzle.forward);
                cant = Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
                heading = Mathf.Atan2(axis.x, axis.z) * Mathf.Rad2Deg;
                muzzle = eye.WorldToViewportPoint(gun.muzzle.position);
                sight = eye.WorldToViewportPoint(frontSight.position);
                grip = eye.WorldToViewportPoint(receiver.position);
                Shot(eye, "framing-hip");
            };
            yield return null;
            Debug.Log($"FP FRAME muzzle={muzzle:F3} frontSight={sight:F3} grip={grip:F3} cant={cant:F2} heading={heading:F2}");
            // Saki-M4A1 mounts the resting rifle directly in eye space.
            Vector3 eyeSpaceMount = eye.transform.InverseTransformPoint(gun.weaponRoot.position);
            Assert.That(Vector3.Distance(eyeSpaceMount, new Vector3(.135f, -.185f, .39f)), Is.LessThan(.001f),
                "Reference hip-fire mount position");
            Assert.That(Quaternion.Angle(eye.transform.rotation, gun.weaponRoot.rotation), Is.LessThan(.1f),
                "Reference hip-fire mount orientation");
            Assert.That(Mathf.Abs(cant), Is.LessThan(2f), "Front post stays upright in hip fire");
            Assert.That(Mathf.Abs(heading), Is.LessThan(2f), "Barrel points along the camera heading");
            Assert.Greater(muzzle.z, eye.nearClipPlane);
            Assert.That(muzzle.x, Is.EqualTo(.560f).Within(.006f), "Reference muzzle horizontal framing at 16:9");
            Assert.That(muzzle.y, Is.EqualTo(.404f).Within(.006f), "Reference muzzle vertical framing at 16:9");
            Assert.IsTrue(sight.x > .53f || sight.y < .46f, "Sight clears the hip-fire crosshair");
            Assert.Greater(grip.x, muzzle.x, "Receiver recedes toward the lower-right corner");
            Assert.Less(grip.y, muzzle.y, "Receiver sits lower than the muzzle");

            // Read the existing reload clip at removal and insertion. The player's
            // support hand may leave the screen while reaching for the next magazine.
            rifle.Play("mag_reload");
            foreach (var time in new[]{.45f, 1.43f, 1.80f})
            {
                yield return new WaitUntil(() => rifle.Elapsed >= time || rifle.Motion != "mag_reload");
                Assert.IsTrue(rifle.Motion == "mag_reload" && rifle.Elapsed >= time);
                Vector3 mag = default, rear = default;
                observer.capture = () => {
                    rear = eye.WorldToViewportPoint(receiver.position);
                    mag = eye.WorldToViewportPoint(rifle.magSocket.position);
                    Shot(eye, $"framing-reload-{Mathf.RoundToInt(time * 100)}");
                };
                yield return null;
                Debug.Log($"FP RELOAD {time:F2} receiver={rear:F3} magazine={mag:F3}");
                Assert.Greater(rear.z, eye.nearClipPlane);
                Assert.That(rear.x, Is.InRange(.3f, .99f), "Visible receiver during reload");
                if (time > 1)
                {
                    Assert.That(mag.x, Is.InRange(.02f, .98f), "Inserting magazine visible horizontally");
                    Assert.That(mag.y, Is.InRange(.02f, .95f), "Inserting magazine visible vertically");
                }
            }

            rifle.Play("base");
            perspective.SetThirdPerson(true);
            yield return new WaitForSecondsRealtime(.35f);
            float stockDistance = float.PositiveInfinity;
            observer.capture = () => stockDistance = Vector3.Distance(shoulder.position,
                gun.weaponRoot.TransformPoint(new Vector3(0, .008f, -.377f)));
            yield return null;
            Assert.Less(stockDistance, .08f, "Third-person stock returns to the shoulder");
            Assert.IsFalse(gun.weaponRoot.IsChildOf(eye.transform));

            perspective.SetThirdPerson(false);
            yield return new WaitForSecondsRealtime(.35f);
            Vector3 returned = default;
            observer.capture = () => returned = eye.WorldToViewportPoint(gun.muzzle.position);
            yield return null;
            Debug.Log($"FP ROUNDTRIP initial={muzzle:F3} returned={returned:F3}");
            Assert.Less(Vector2.Distance(muzzle, returned), .015f, "First-person framing restored after switching views");
        }
        finally
        {
            eye.aspect = oldAspect;
            Time.captureDeltaTime = oldDelta;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator FirstPersonSupportArmEntersFromLowerLeft()
    {
        UseDetailedSaki();
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var eye = motor.view;
        var actor = gun.GetComponent<CharacterPresentation>().Animator;
        var elbow = actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var wrist = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var knuckle = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        var contact = gun.m4.leftWrist.Find("Palm contact");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        var oldMouse = Mouse.current;
        var oldKeyboard = Keyboard.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        float oldAspect = eye.aspect, oldDelta = Time.captureDeltaTime;
        try
        {
            eye.aspect = 16f / 9f;
            // The production locomotion controller and its speed damping run on unscaled time.
            Time.captureDeltaTime = 0;
            // Step the gameplay motor directly so desktop focus cannot interrupt a walking sample.
            motor.enabled = gun.enabled = false;
            motor.SetInputEnabled(true);
            gun.m4.Paused = false;
            gun.m4.Play("base");
            motor.transform.SetPositionAndRotation(new Vector3(4, .06f, -35), Quaternion.identity);
            Physics.SyncTransforms();
            Pose RelativePose(Transform parent, Transform joint) => new Pose(
                parent.InverseTransformPoint(joint.position), Quaternion.Inverse(parent.rotation) * joint.rotation);
            var rifle = gun.weaponRoot;
            var joints = new[] { wrist, actor.GetBoneTransform(HumanBodyBones.RightHand), elbow, actor.GetBoneTransform(HumanBodyBones.RightLowerArm) };
            var idle = new Pose[joints.Length];
            var last = new Pose[joints.Length];
            Pose idleGun = default;
            var failures = new System.Collections.Generic.List<string>();
            foreach (string state in new[] { "idle", "walk", "sprint", "strafe", "stop" })
            {
                var keys = state switch {
                    "walk" => new KeyboardState(Key.W), "sprint" => new KeyboardState(Key.W, Key.LeftShift),
                    "strafe" => new KeyboardState(Key.D), _ => new KeyboardState()
                };
                InputSystem.QueueStateEvent(keyboard, keys);
                InputSystem.Update();
                bool moving = state == "walk" || state == "sprint" || state == "strafe";
                float expectedSpeed = moving ? MovementSpeed.Resolve(state == "sprint", false) : 0f;
                float deadline = Time.realtimeSinceStartup + 8f;
                float settledAt = -1f, startPhase = 0f, cycles = 0f;
                var turn = new float[joints.Length];
                var stepTurn = new float[joints.Length];
                int samples = 0;
                Pose strideStart = default;
                float strideTravel = 0, strideTurn = 0;
                float slide = 0, gunTurn = 0, gunTravel = 0, maxBend = 0, maxVisibleBend = 0, maxGap = 0;
                string clipped = null;
                int frame = 0;
                bool complete = false;
                while (!complete && Time.realtimeSinceStartup < deadline)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    observer.capture = () => {
                        // Sample the final skinned joints after IK, including twist about each forearm's long axis.
                        samples++;
                        var carry = RelativePose(eye.transform, rifle);
                        if (state == "idle") idleGun = carry;
                        float phase = actor.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        if (settledAt < 0f && Mathf.Abs(actor.GetFloat("Speed") - expectedSpeed) < .15f)
                        {
                            settledAt = Time.realtimeSinceStartup;
                            startPhase = phase;
                            strideStart = carry;
                        }
                        if (settledAt >= 0f)
                        {
                            cycles = phase - startPhase;
                            complete = samples >= 12 && (moving ? cycles >= 2f : Time.realtimeSinceStartup - settledAt >= .25f);
                            strideTravel = Mathf.Max(strideTravel, Vector3.Distance(strideStart.position, carry.position));
                            strideTurn = Mathf.Max(strideTurn, Quaternion.Angle(strideStart.rotation, carry.rotation));
                        }
                        if (state == "idle" && !complete) return;
                        gunTravel = Mathf.Max(gunTravel, Vector3.Distance(carry.position, idleGun.position));
                        gunTurn = Mathf.Max(gunTurn, Quaternion.Angle(carry.rotation, idleGun.rotation));
                        for (int i = 0; i < joints.Length; i++)
                        {
                            var current = RelativePose(rifle, joints[i]);
                            if (state == "idle") idle[i] = last[i] = current;
                            turn[i] = Mathf.Max(turn[i], Quaternion.Angle(idle[i].rotation, current.rotation));
                            stepTurn[i] = Mathf.Max(stepTurn[i], Quaternion.Angle(last[i].rotation, current.rotation));
                            if (i < 2) slide = Mathf.Max(slide, Vector3.Distance(current.position, idle[i].position));
                            last[i] = current;
                        }
                        var arm = eye.WorldToViewportPoint(elbow.position);
                        var hand = eye.WorldToViewportPoint(wrist.position);
                        var finger = eye.WorldToViewportPoint(knuckle.position);
                        Vector2 ScreenDirection(Vector3 delta) => new Vector2(delta.x * eye.aspect, delta.y);
                        var forearm = ScreenDirection(hand - arm);
                        float incline = Mathf.Atan2(forearm.y, forearm.x) * Mathf.Rad2Deg;
                        float bottomX = Mathf.Lerp(arm.x, hand.x, -arm.y / forearm.y);
                        if (clipped == null && (arm.z <= eye.nearClipPlane || arm.y >= 0 || hand.y < .05f || hand.y > .45f ||
                            bottomX < 0 || bottomX > (state == "idle" ? .51f : .54f) || incline < 30f || incline > 75f))
                            clipped = $"frame {frame} elbow={arm:F3} wrist={hand:F3} entry={bottomX:F3} incline={incline:F1}";
                        maxVisibleBend = Mathf.Max(maxVisibleBend, Vector2.Angle(forearm, ScreenDirection(finger - hand)));
                        maxBend = Mathf.Max(maxBend, Vector3.Angle(wrist.position - elbow.position, knuckle.position - wrist.position));
                        maxGap = Mathf.Max(maxGap, Vector3.Distance(knuckle.position, contact.position));
                        if (complete) Shot(eye, $"support-arm-{state}");
                    };
                    yield return null;
                    frame++;
                }
                string Turns(float[] angles) => string.Join("/", angles.Select(value => value.ToString("F2")));
                string summary = $"{state} samples={samples} cycles={cycles:F2} grip slide={slide:F4} m, joint rotation L/R wrist then L/R forearm={Turns(turn)} deg, " +
                    $"peak frame step={Turns(stepTurn)} deg, rifle={gunTravel:F4} m/{gunTurn:F2} deg, " +
                    $"stride={strideTravel:F4} m/{strideTurn:F2} deg, wrist bend={maxBend:F1} deg (screen {maxVisibleBend:F1}), grip gap={maxGap:F4} m";
                Debug.Log("FP CARRY " + summary);
                if (slide >= .003f || turn.Max() >= 3 || stepTurn.Max() >= 2 ||
                    gunTravel >= .009f || gunTurn >= 1 || maxBend >= 16 || maxVisibleBend >= 16 || maxGap >= .006f || clipped != null)
                    failures.Add(summary + (clipped == null ? "" : " | " + clipped));
                if (moving && strideTravel < .0003f && strideTurn < .06f)
                    failures.Add(state + ": no visible gait motion");
                if (!complete || samples != frame || Mathf.Abs(motor.LocalVelocity.magnitude - expectedSpeed) > .15f)
                    failures.Add($"{state} did not settle or complete the requested samples: {samples}/{frame}, " +
                        $"{cycles:F2} cycles, motor {motor.LocalVelocity.magnitude:F2}, animator {actor.GetFloat("Speed"):F2}");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
        finally
        {
            InputSystem.RemoveDevice(mouse); oldMouse?.MakeCurrent();
            InputSystem.RemoveDevice(keyboard); oldKeyboard?.MakeCurrent();
            eye.aspect = oldAspect;
            Time.captureDeltaTime = oldDelta;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator InspectCycle()
    {
        UseDetailedSaki();
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var observer = new GameObject("Final pose observer").AddComponent<PoseFrameObserver>();
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var view = gun.m4;
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        var skins = actor.transform.root.GetComponentsInChildren<CharacterArmSkin>(true).Select(s => s.GetComponent<SkinnedMeshRenderer>()).ToArray();
        var perspective = motor.GetComponent<PlayerPerspective>();
        var close = new GameObject("Grip inspection camera").AddComponent<Camera>();
        close.CopyFrom(motor.view);
        close.enabled=false;
        var rear = view.receiver.GetComponentsInChildren<Transform>().First(t=>t.name=="REAR_GRIP");
        var finger = actor.GetBoneTransform(HumanBodyBones.RightIndexDistal);
        var tip = finger.childCount>0 ? finger.GetChild(0) : finger;
        var left = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        var leftPalmTarget = view.leftWrist.Find("Palm contact");
        var reviewMeshes = skins.Where(s=>s.enabled).Select(s=>(skin:s, original:s.sharedMesh,
            left:WithoutHand(s,actor.GetBoneTransform(HumanBodyBones.LeftHand)),
            right:WithoutHand(s,actor.GetBoneTransform(HumanBodyBones.RightHand)))).ToArray();
        var oldKeyboard=Keyboard.current;
        var oldMouse=Mouse.current; var mouse=InputSystem.AddDevice<Mouse>();
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var oldDelta=Time.captureDeltaTime;
        Time.captureDeltaTime=1f/30;
        try
        {
            // Drive the normal motor and view animation on a fixed clock independent of editor focus.
            motor.enabled=false;
            gun.enabled=false;
            motor.SetInputEnabled(true);
            view.Paused=false;
            motor.transform.SetPositionAndRotation(new Vector3(4,.06f,-35),Quaternion.identity);
            for (int person=0;person<2;person++)
            {
                motor.transform.position=new Vector3(4,.06f,-35);
                Physics.SyncTransforms();
                perspective.SetThirdPerson(person==1);
                foreach(var state in new[]{"idle","reload","empty","charge","walk","run"})
                {
                    view.Play(state switch { "reload" => "mag_reload", "empty" => "mag_reload_empty", "charge" => "mag_reload_charge", _ => "base" });
                    InputSystem.QueueStateEvent(keyboard,state=="run"?new KeyboardState(Key.W,Key.LeftShift):state=="walk"?new KeyboardState(Key.W):new KeyboardState());
                    InputSystem.Update();
                    float lowFoot = 0, highFoot = 0, startPhase = actor.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    float maxTriggerError = 0, maxContactError = 0, minScreenMargin = 1;
                    if (state=="walk" || state=="run")
                    {
                        motor.transform.position = new Vector3(4,.06f,-35);
                        Physics.SyncTransforms();
                    }
                    float stockDistance = 0, sprintBoreX = -1, sprintBoreY = -1;
                    int frames = 0;
                    int count=state=="idle"?3:state=="reload"?86:state=="run" || state=="walk"?60:120;
                    for (int i=0;i<count;i++)
                    {
                        motor.SendMessage("MoveFromInput",Time.captureDeltaTime);
                        observer.capture = () => {
                            var root=gun.weaponRoot;
                            var cam=person==0?motor.view:Camera.main;
                            string id=$"{person}-{state}-{i:D2}";
                            var handScreen=cam.WorldToViewportPoint(tip.position);
                            var leftScreen=cam.WorldToViewportPoint(left.position);
                            Vector3 gripError=rear.InverseTransformPoint(tip.position);
                            var knee=actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                            Debug.Log($"POSE {id} index={gripError:F3} mag={view.magSocket.InverseTransformPoint(left.position):F3} rightScreen={handScreen:F3} leftScreen={leftScreen:F3} knee={knee.localRotation.eulerAngles:F1} phase={actor.GetCurrentAnimatorStateInfo(0).normalizedTime:F3}");
                            frames++;
                            maxTriggerError = Mathf.Max(maxTriggerError, Vector3.Distance(tip.position,
                                rear.TransformPoint(new Vector3(-.04f,.09f,-.325f))));
                            if (view.Elapsed > .44f && view.Elapsed < 2.1f && view.Motion.StartsWith("mag_reload"))
                                maxContactError = Mathf.Max(maxContactError, Vector3.Distance(left.position,
                                    person == 0 ? leftPalmTarget.position :
                                    view.magSocket.TransformPoint(new Vector3(.13f, -.53f, .06f))));
                            if (state=="run")
                            {
                                float footDelta = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y -
                                    actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y;
                                lowFoot = Mathf.Min(lowFoot, footDelta);
                                highFoot = Mathf.Max(highFoot, footDelta);
                                // Keep the front hand and muzzle visible throughout the first-person stride.
                                var rearOrMuzzle = person == 0 ? cam.WorldToViewportPoint(gun.muzzle.position) : handScreen;
                                foreach (var point in new[]{rearOrMuzzle,leftScreen})
                                    minScreenMargin = Mathf.Min(minScreenMargin, point.x, point.y, 1-point.x, 1-point.y);
                            }
                            if (person==1 && state=="walk" && i>20)
                                stockDistance = Mathf.Max(stockDistance,Vector3.Distance(
                                    root.TransformPoint(new Vector3(0,.008f,-.377f)),
                                    actor.GetBoneTransform(HumanBodyBones.RightUpperArm).position));
                            if (person == 1 && state=="run" && i>20)
                            {
                                var bore = motor.transform.InverseTransformDirection(gun.muzzle.forward);
                                sprintBoreX = Mathf.Max(sprintBoreX,bore.x);
                                sprintBoreY = Mathf.Max(sprintBoreY,bore.y);
                            }
                            if(state=="run" || (person==0 && state=="walk") || i%8==2)
                            {
                                Shot(cam,id);
                                if(person==0 && state=="run")
                                {
                                    foreach (var side in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand})
                                    {
                                        try
                                        {
                                            foreach (var m in reviewMeshes)
                                                m.skin.sharedMesh = side==HumanBodyBones.LeftHand ? m.left : m.right;
                                            Shot(cam, id + "-" + side);
                                        }
                                        finally { foreach (var m in reviewMeshes) m.skin.sharedMesh = m.original; }
                                    }
                                    var visible=skins.Where(s=>s.enabled).ToArray();
                                    foreach(var s in visible)s.enabled=false;
                                    Shot(cam,id+"-noarms");
                                    foreach(var s in visible)s.enabled=true;
                                }
                                if(i%8==2){
                                    var center=person==0 ? rear.position : actor.GetBoneTransform(HumanBodyBones.Chest).position;
                                    close.transform.position=center+root.TransformDirection(person==0?new Vector3(.52f,.10f,-.08f):new Vector3(1.8f,.15f,.8f));
                                    close.transform.LookAt(center);
                                    Shot(close,id+"-side");
                                }
                            }
                        };
                        yield return null;
                    }
                    if (state=="walk" && person==1)
                        Assert.Less(stockDistance,.08f,"Moving stock at the shoulder");
                    if (state=="run" && person==1)
                    {
                        Assert.Less(sprintBoreX,-.35f,"Muzzle points left");
                        Assert.Less(sprintBoreY,-.18f,"Muzzle points down");
                    }
                    Assert.AreEqual(count, frames, "Sample every rendered pose");
                    Assert.Less(maxTriggerError, .012f, $"Trigger fingertip, view {person}, {state}");
                    Assert.Less(maxContactError, .018f, $"Magazine contact, view {person}, {state}");
                    if (state=="run")
                    {
                        Assert.Greater(highFoot, .07f);
                        Assert.Less(lowFoot, -.07f);
                        Assert.Greater(actor.GetCurrentAnimatorStateInfo(0).normalizedTime-startPhase, 1);
                        Assert.Greater(minScreenMargin, .04f, "Running silhouette stays within the view");
                    }
                }
            }
        }
        finally
        {
            Time.captureDeltaTime=oldDelta;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse); oldMouse?.MakeCurrent(); oldKeyboard?.MakeCurrent();
            foreach (var m in reviewMeshes) { Object.Destroy(m.left); Object.Destroy(m.right); }
            Object.Destroy(close.gameObject);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}



