using System;
using System.Collections;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class ShotRecoilTests : GameInputFixture
{
    const int Hz = 60;

    [UnityTest] public IEnumerator FirstPersonSingleShot() => Measure(false, false);
    [UnityTest] public IEnumerator FirstPersonLastShot() => Measure(false, true);
    [UnityTest] public IEnumerator ThirdPersonSingleShot() => Measure(true, false);
    [UnityTest] public IEnumerator ThirdPersonLastShot() => Measure(true, true);

    [UnityTest]
    public IEnumerator RepeatedShotsContinueFromTheCurrentPoseAndPauseHoldsIt()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var view = gun.m4;
        var receiver = view.receiver.transform;
        float previousStep = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 120f;
            gun.enabled = false;
            view.Play("base");
            view.Paused = true;
            yield return null;
            var rest = receiver.localPosition;
            var neutral = receiver.localRotation;
            float peak = 0f;
            float minSide = float.PositiveInfinity, maxSide = float.NegativeInfinity;
            view.PlayShot(false);
            const int shots = 8;
            for (int shot = 0; shot < shots; shot++)
            {
                view.Paused = false;
                // Fifteen motion samples at 120 Hz place consecutive triggers exactly 125 ms apart.
                for (int tick = 0; tick < 15; tick++)
                {
                    yield return null;
                    peak = Mathf.Max(peak, Vector3.Distance(rest, receiver.localPosition));
                    if (tick == 3)
                    {
                        float side = receiver.localPosition.x - rest.x;
                        minSide = Mathf.Min(minSide, side);
                        maxSide = Mathf.Max(maxSide, side);
                    }
                }
                if (shot == shots - 1) break;
                var before = receiver.localPosition;
                var beforeTurn = receiver.localRotation;
                Assert.Greater(Vector3.Distance(rest, before), .002f, "Re-trigger during the returning stroke.");
                view.Paused = true;
                view.PlayShot(false);
                float clipTime = view.Elapsed;
                // Inspect the next rendered, zero-time pose as well as four more paused frames.
                for (int tick = 0; tick < 5; tick++)
                {
                    yield return null;
                    Assert.Less(Vector3.Distance(before, receiver.localPosition), .0005f);
                    Assert.Less(Quaternion.Angle(beforeTurn, receiver.localRotation), .08f);
                    Assert.AreEqual(clipTime, view.Elapsed);
                }
            }
            Assert.Greater(maxSide - minSide, .001f, "Successive hip shots take distinct paths.");
            Debug.Log($"HIP_RECOIL_PATH {shots} shots; lateral peak range {minSide:F4} to {maxSide:F4} m");
            Assert.That(peak, Is.InRange(.02f, .055f), "Re-triggered strokes remain within the single-shot envelope.");
            for (int tick = 0; tick < 30; tick++) yield return null;
            Assert.AreEqual("base", view.Motion);
            Assert.Less(Vector3.Distance(rest, receiver.localPosition), .0005f);
            Assert.Less(Quaternion.Angle(neutral, receiver.localRotation), .08f);
        }
        finally
        {
            gun.enabled = true;
            Time.captureDeltaTime = previousStep;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator AimedBurstKeepsTheRearApertureAtCenter()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var view = gun.m4;
        var eye = gun.motor.view;
        var sights = gun.GetComponent<PlayerPerspective>();
        var socket = view.receiver.GetComponentsInChildren<Transform>().Single(t => t.name == "SCOPE");
        // The receiver has its own sight marker. The fitted carry handle owns the rendered aperture.
        var aperture = socket.GetComponentsInChildren<Transform>().Single(t => t.name == "SIGHT_POSE");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        float previousStep = Time.captureDeltaTime;
        float priorAspect = eye.aspect;
        try
        {
            Time.captureDeltaTime = 1f / 120f;
            eye.aspect = 16f / 9f;
            sights.SetThirdPerson(false);
            // Latch ADS independently of desktop input focus. PerspectiveTests covers the actual input gesture.
            sights.enabled = false;
            typeof(PlayerPerspective).GetProperty(nameof(PlayerPerspective.SightsOpen)).SetValue(sights, true);
            for (int i = 0; i < 120; i++)
            {
                view.Paused = false;
                yield return null;
            }
            float maxX = 0, maxY = 0, minDepth = float.PositiveInfinity;
            float minX = float.PositiveInfinity, maxObservedX = float.NegativeInfinity;
            int frames = 0;
            // Eight pulses at game cadence followed by a complete return stroke.
            for (int i = 0; i < 8 * 15 + 24; i++)
            {
                if (i < 8 * 15 && i % 15 == 0) view.PlayShot(false);
                view.Paused = false;
                observer.capture = () =>
                {
                    var pin = eye.WorldToViewportPoint(aperture.position);
                    maxX = Mathf.Max(maxX, Mathf.Abs(pin.x - .5f));
                    maxY = Mathf.Max(maxY, Mathf.Abs(pin.y - .5f));
                    minX = Mathf.Min(minX, pin.x);
                    maxObservedX = Mathf.Max(maxObservedX, pin.x);
                    minDepth = Mathf.Min(minDepth, pin.z);
                    frames++;
                };
                yield return null;
            }
            Debug.Log($"ADS_APERTURE n={frames} max viewport offset={maxX:F4}/{maxY:F4}, min depth={minDepth:F3} m");
            Assert.AreEqual(144, frames);
            Assert.Greater(minDepth, eye.nearClipPlane + .03f, "The rear sight is in front of the near plane.");
            Assert.Less(maxX, .007f, "The aperture stays within 0.7% of screen width from center.");
            Assert.Less(maxY, .010f, "The aperture stays within 1% of screen height from center.");
            Assert.Greater(maxObservedX - minX, .0002f, "The sight still has a small visible recoil motion.");
        }
        finally
        {
            observer.capture = null;
            sights.enabled = true;
            sights.CancelAim();
            eye.aspect = priorAspect;
            Time.captureDeltaTime = previousStep;
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    readonly struct ShotFrame
    {
        public readonly Vector3 body, muzzle, gameplayMuzzle, leftHand, rightHand;
        public readonly float borePitch;

        public ShotFrame(Transform frame, PlayerWeapon gun, CharacterPresentation presentation, Transform left, Transform right)
        {
            body = frame.InverseTransformPoint(gun.m4.barrelSocket.position);
            muzzle = frame.InverseTransformPoint(gun.muzzle.position);
            gameplayMuzzle = frame.InverseTransformPoint(presentation.GameplayPoint(gun.m4.UnrecoiledPoint(gun.muzzle.position)));
            leftHand = frame.InverseTransformPoint(left.position);
            rightHand = frame.InverseTransformPoint(right.position);
            float up = frame.InverseTransformDirection(gun.muzzle.forward).y;
            borePitch = Mathf.Asin(Mathf.Clamp(up, -1f, 1f)) * Mathf.Rad2Deg;
        }
    }

    IEnumerator Measure(bool third, bool empty)
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var view = gun.m4;
        var presentation = gun.GetComponent<CharacterPresentation>();
        var actor = presentation.Animator;
        var left = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = actor.GetBoneTransform(HumanBodyBones.RightHand);
        var eye = motor.view;
        var frame = third ? motor.transform : eye.transform;
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        var name = (third ? "third-" : "first-") + (empty ? "last" : "single");
        var output = Environment.GetEnvironmentVariable("NIGHTFALL_SHOT_FRAMES");
        float previousStep = Time.captureDeltaTime, previousAspect = eye.aspect;
        Camera outside = null;
        RenderTexture target = null;
        Texture2D image = null;
        try
        {
            Time.captureDeltaTime = 1f / Hz;
            motor.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            motor.SetInputEnabled(true);
            gun.GetComponent<PlayerPerspective>().SetThirdPerson(third);
            eye.aspect = 16f / 9f;
            if (!string.IsNullOrEmpty(output))
            {
                output = Directory.CreateDirectory(Path.Combine(output, name)).FullName;
                target = RenderTexture.GetTemporary(960, 540, 24);
                image = new Texture2D(960, 540, TextureFormat.RGB24, false);
                if (third)
                {
                    outside = new GameObject("Shot review camera").AddComponent<Camera>();
                    outside.CopyFrom(eye);
                    outside.enabled = false;
                    outside.fieldOfView = 28f;
                    outside.transform.position = motor.transform.TransformPoint(new Vector3(1.5f, 1.35f, 1.95f));
                    outside.transform.LookAt(motor.transform.TransformPoint(new Vector3(0f, 1.18f, .15f)));
                }
            }
            void Save(int index)
            {
                if (target) BlockLocomotionCapture.SaveFrame(third ? outside : eye, target, image,
                    Path.Combine(output, index.ToString("D3") + ".png"));
            }

            if (empty)
            {
                // Spend the setup rounds without playing recoil. Advance the player's clock in
                // step with cadence so the measured last shot can use the normal fire command.
                yield return null;
                float step = Time.deltaTime;
                Assert.Greater(step, 0);
                int frames = Mathf.CeilToInt(gun.State.MagazineCapacity * (WeaponState.ShotInterval + step) / step);
                for (int i = 0; i < frames && gun.State.Rounds > 1; i++)
                {
                    gun.State.TryFire(i * step);
                    gun.SendMessage("UpdateWeapon", true);
                }
                Assert.AreEqual(1, gun.State.Rounds);
                for (int i = 0; i <= Mathf.CeilToInt(WeaponState.ShotInterval / step); i++)
                    gun.SendMessage("UpdateWeapon", true);
            }
            view.Play("base");
            for (int i = 0; i < 20; i++)
            {
                view.Paused = false;
                yield return null;
            }

            var nodes = view.receiver.GetComponentsInChildren<Transform>(true);
            var parts = new[] {"bolt", "bolt_release", "ammo", "shell"}
                .Select(nodeName => nodes.Single(n => n.name == nodeName)).ToArray();
            var poses = parts.Select(t => new Pose(t.localPosition, t.localRotation)).ToArray();
            var scales = parts.Select(t => t.localScale).ToArray();
            ShotFrame idle = default;
            observer.capture = () => { idle = new ShotFrame(frame, gun, presentation, left, right); Save(0); };
            yield return null;

            Assert.IsTrue(gun.TryShoot());
            Assert.AreEqual(empty ? "shoot_last" : "shoot", view.Motion);
            int rounds = empty ? 0 : WeaponState.Capacity - 1;
            Assert.AreEqual(rounds, gun.State.Rounds);
            float up = 0, down = 0, back = 0, rightAtPeak = 0, handTravel = 0, settledMuzzle = 0, settledHands = 0;
            float maxGameplayDrift = 0f;
            int captured = 0;
            for (int i = 1; i <= 30; i++)
            {
                int index = i;
                // Update still eases the physical mount and processes the normal weapon state.
                // Resume the view after Update so an unfocused editor can sample the same clip.
                view.Paused = false;
                observer.capture = () =>
                {
                    var shot = new ShotFrame(frame, gun, presentation, left, right);
                    var offset = shot.body - idle.body;
                    if (-offset.z > back) { back = -offset.z; rightAtPeak = offset.x; }
                    up = Mathf.Max(up, shot.borePitch - idle.borePitch);
                    down = Mathf.Max(down, idle.borePitch - shot.borePitch);
                    float hands = Mathf.Max(Vector3.Distance(shot.leftHand, idle.leftHand),
                        Vector3.Distance(shot.rightHand, idle.rightHand));
                    handTravel = Mathf.Max(handTravel, hands);
                    maxGameplayDrift = Mathf.Max(maxGameplayDrift, Vector3.Distance(shot.gameplayMuzzle, idle.gameplayMuzzle));
                    if (index > 20)
                    {
                        settledMuzzle = Mathf.Max(settledMuzzle, Vector3.Distance(shot.muzzle, idle.muzzle));
                        settledHands = Mathf.Max(settledHands, hands);
                    }
                    Save(index);
                    captured++;
                };
                yield return null;
            }
            Debug.Log($"SHOT_RECOIL {name} pitch={up:F2} deg, back={back:F4} m, rightAtPeak={rightAtPeak:F4} m, " +
                $"hand={handTravel:F4} m, settled muzzle/hands={settledMuzzle:F4}/{settledHands:F4} m");
            Assert.AreEqual(30, captured);
            Assert.Less(maxGameplayDrift, .004f, "Cosmetic recoil must leave the gameplay muzzle at its idle origin.");
            Assert.That(up, Is.InRange(.3f, 2.5f), "Visible barrel pitch on this single shot.");
            Assert.Less(down, 1f, "The return stroke should settle without tipping the muzzle downward.");
            Assert.That(back, Is.InRange(.012f, .065f), "Visible receiver movement toward the player.");
            Assert.Less(Mathf.Abs(rightAtPeak), .026f, "Either lateral direction stays within the visible hip-fire envelope.");
            Assert.Greater(handTravel, .007f, "The visible hands should travel with the item.");
            Assert.Less(settledMuzzle, .006f, "Muzzle returns to carry.");
            Assert.Less(settledHands, .012f, "Both hands return to carry.");
            Assert.AreEqual("base", view.Motion);
            for (int i = 0; i < parts.Length; i++)
            {
                Assert.Less(Vector3.Distance(poses[i].position, parts[i].localPosition), .0003f, parts[i].name);
                Assert.Less(Quaternion.Angle(poses[i].rotation, parts[i].localRotation), .1f, parts[i].name);
                var expectedScale = empty && parts[i].name == "ammo" ? Vector3.zero : scales[i];
                Assert.Less(Vector3.Distance(expectedScale, parts[i].localScale), .0003f, parts[i].name);
            }
            Assert.AreEqual(rounds, gun.State.Rounds);
            Assert.IsFalse(gun.State.IsReloading);
            if (empty)
            {
                Assert.IsFalse(gun.TryShoot());
                var magazineParts = view.magazine.GetComponentsInChildren<Transform>(true);
                for (int i = 1; i <= 4; i++)
                    Assert.AreEqual(Vector3.zero, magazineParts.Single(t => t.name == "ammo" + i).localScale);
            }
        }
        finally
        {
            observer.capture = null;
            Time.captureDeltaTime = previousStep;
            eye.aspect = previousAspect;
            if (target) RenderTexture.ReleaseTemporary(target);
            if (image) Object.Destroy(image);
            if (outside) Object.Destroy(outside.gameObject);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
