using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ReloadRecoveryTests : GameInputFixture
{
    struct Frame
    {
        public Vector3 muzzle, left, right, elbow;
        public Quaternion rotation;
        public bool shellVisible;

        public float MaxDisplacement(Frame other) => Mathf.Max(Vector3.Distance(muzzle, other.muzzle),
            Mathf.Max(Vector3.Distance(left, other.left), Vector3.Distance(right, other.right)));
    }

    [UnityTest]
    public IEnumerator FirstPersonSupportWristFollowsAuthoredHandDuringControlContact()
    {
        UseDetailedSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var view = gun.m4;
        var palm = view.leftWrist.Find("Palm contact");
        var knuckle = gun.GetComponent<CharacterPresentation>().Animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        float oldStep = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            gun.motor.enabled = gun.enabled = false;
            view.Paused = false;
            foreach (bool charging in new[] { false, true })
            {
                string motion = charging ? "mag_reload_charge" : "mag_reload_empty";
                var control = view.receiver.GetComponentsInChildren<Transform>()
                    .Single(t => t.name == (charging ? "charge" : "bolt_release"));
                var contact = charging ? new Vector3(.20f, .20f, .98f) : new Vector3(.03f, .08f, 0);
                float begin = charging ? 2.75f : 3f;
                float end = charging ? 3.29f : 3.24f;
                int samples = 0;
                Quaternion initialWrist = Quaternion.identity;
                float drift = 0, gap = 0, knuckleGap = 0;
                void SampleContact()
                {
                    if (view.Elapsed < begin || view.Elapsed > end) return;
                    var wrist = Quaternion.Inverse(view.support.rotation) * view.leftWrist.rotation;
                    if (samples++ == 0) initialWrist = wrist;
                    drift = Mathf.Max(drift, Quaternion.Angle(initialWrist, wrist));
                    var target = control.TransformPoint(contact);
                    gap = Mathf.Max(gap, Vector3.Distance(palm.position, target));
                    knuckleGap = Mathf.Max(knuckleGap, Vector3.Distance(knuckle.position, target));
                }
                view.Play(motion);
                while (view.Motion == motion && view.Elapsed < end)
                {
                    observer.capture = SampleContact;
                    yield return null;
                }
                Debug.Log($"FP control contact {motion}: {samples} frames, wrist drift {drift:F2} degrees, palm target gap {gap:F4} m, knuckle gap {knuckleGap:F4} m");
                Assert.Greater(samples, 10, motion);
                Assert.Less(drift, 1f, $"{motion} loses the authored support-wrist rotation at the control");
                Assert.Less(gap, .001f, $"{motion} loses palm contact with the control");
                Assert.Less(knuckleGap, .018f, $"{motion} support-hand knuckle misses the control");
            }
        }
        finally { Time.captureDeltaTime = oldStep; }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator FirstPersonSettlesBeforeReloadFinishes()
    {
        UseDetailedSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var eye = gun.motor.view.transform;
        var actor = gun.GetComponent<CharacterPresentation>().Animator;
        var left = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
        var elbow = actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var right = actor.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        var shell = gun.m4.receiver.GetComponentsInChildren<Transform>().Single(t => t.name == "shell");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        Frame ReadPose() => new Frame {
            muzzle = eye.InverseTransformPoint(gun.muzzle.position),
            rotation = Quaternion.Inverse(eye.rotation) * gun.muzzle.rotation,
            left = eye.InverseTransformPoint(left.position),
            elbow = eye.InverseTransformPoint(elbow.position),
            right = eye.InverseTransformPoint(right.position),
            shellVisible = shell.localScale.sqrMagnitude > .0001f
        };

        float oldStep = Time.captureDeltaTime;
        const float step = 1f / 60f;
        try
        {
            Time.captureDeltaTime = step;
            gun.motor.enabled = gun.enabled = false;
            gun.m4.Paused = false;
            gun.m4.Play("base");
            Frame idle = default;
            observer.capture = () => idle = ReadPose();
            yield return null;
            foreach (string motion in new[] {"mag_reload", "mag_reload_empty", "mag_reload_charge"})
            {
                gun.m4.Play(motion);
                int clipFrames = Mathf.CeilToInt(gun.m4.Duration / step);
                var poses = new List<Frame>();
                for (int i = 0; i < clipFrames + 12; i++)
                {
                    observer.capture = () => poses.Add(ReadPose());
                    yield return null;
                }
                Assert.AreEqual("base", gun.m4.Motion);
                // At 60 Hz a sudden switch to the opposite IK bend would move the elbow
                // a substantial fraction of an arm length between two adjacent samples.
                for (int i = 0; i < poses.Count; i++)
                {
                    if (i * step > .32f && i < clipFrames - 36) continue;
                    var previous = i == 0 ? idle : poses[i - 1];
                    Assert.Less(Vector3.Distance(previous.elbow, poses[i].elbow), .065f,
                        $"{motion}: support elbow jumped at the carry transition, frame {i}");
                }
                float maxMove = 0, maxTurn = 0, postMove = 0;
                // Include the last three frames, the transition frame and 200 ms of idle.
                for (int i = clipFrames - 3; i < poses.Count; i++)
                {
                    maxMove = Mathf.Max(maxMove, poses[i].MaxDisplacement(poses[i - 1]));
                    maxTurn = Mathf.Max(maxTurn, Quaternion.Angle(poses[i].rotation, poses[i - 1].rotation));
                    if (i >= clipFrames) postMove = Mathf.Max(postMove, poses[i].MaxDisplacement(idle));
                    Assert.IsFalse(poses[i].shellVisible, $"{motion}: ejected shell visible at frame {i}");
                }
                Debug.Log($"RELOAD RECOVERY {motion} peakStep={maxMove:F4} m peakTurn={maxTurn:F2} deg idleError={postMove:F4} m");
                Assert.Less(maxMove, .012f, motion + " jumps at completion");
                Assert.Less(maxTurn, 1.2f, motion + " rotates abruptly at completion");
                Assert.Less(postMove, .012f, motion + " starts a second recovery after completion");
            }
        }
        finally { Time.captureDeltaTime = oldStep; }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
