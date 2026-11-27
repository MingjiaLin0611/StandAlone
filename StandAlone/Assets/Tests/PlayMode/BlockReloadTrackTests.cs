using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class BlockReloadTrackTests : GameInputFixture
{
    const int Hz = 60;
    const int CaptureHz = 12;

    // Source model c_left_arm control keys. Positions and rotations are interpolated before applying the neutral wrist offset.
    static float LeftTrackWeight(string clip, float time)
    {
        float enter = clip == "mag_reload_charge" ? .30f : .37f;
        float release = clip == "mag_reload" ? 2.2f : clip == "mag_reload_empty" ? 3.25f : 3.30f;
        float end = clip == "mag_reload" ? 2.5f : clip == "mag_reload_empty" ? 3.65f : 3.61f;
        return Mathf.Min(Mathf.Clamp01(time / enter), 1f - Mathf.InverseLerp(release, end, time));
    }

    sealed class Body
    {
        readonly Transform chest, head;
        readonly Vector3 localCrown, localBack;
        readonly Transform rigChest, rigHead, hips, leftShoulder, rightShoulder, eye;
        public Vector3 Crown => head.TransformPoint(localCrown);
        public Vector3 Back => chest.TransformPoint(localBack);

        public Body(Animator actor, FirstPersonMotor motor, bool third)
        {
            eye = motor.view.transform;
            rigHead = actor.GetBoneTransform(HumanBodyBones.Head);
            rigChest = actor.GetBoneTransform(HumanBodyBones.Chest);
            hips = actor.GetBoneTransform(HumanBodyBones.Hips);
            leftShoulder = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightShoulder = actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (!third)
            {
                // In first person the displayed skeleton is moved in front of the camera. The player's
                // actual standing volume is the gameplay collider, independent of the isolated view arms.
                var capsule = motor.GetComponent<CharacterController>();
                head = chest = capsule.transform;
                localCrown = capsule.center + Vector3.up * (capsule.height * .5f);
                localBack = capsule.center - Vector3.forward * capsule.radius;
                return;
            }
            head = rigHead;
            chest = rigChest;
            var upperChest = actor.GetBoneTransform(HumanBodyBones.UpperChest);
            var spine = actor.GetBoneTransform(HumanBodyBones.Spine);
            float top = float.NegativeInfinity, back = float.PositiveInfinity;
            Vector3 crownPoint = default, backPoint = default;
            var baked = new Mesh();
            try
            {
                foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh) continue;
                    skin.BakeMesh(baked, true);
                    var vertices = baked.vertices;
                    var weights = skin.sharedMesh.boneWeights;
                    var bones = skin.bones;
                    for (int i = 0; i < vertices.Length; ++i)
                    {
                        var owner = bones[weights[i].boneIndex0];
                        if (owner != head && owner != chest && owner != spine && owner != upperChest) continue;
                        Vector3 world = skin.transform.TransformPoint(vertices[i]);
                        float elevation = Vector3.Dot(world, motor.transform.up), depth = Vector3.Dot(world, motor.transform.forward);
                        if (owner == head && elevation > top) { top = elevation; crownPoint = world; }
                        if (owner != head && depth < back) { back = depth; backPoint = world; }
                    }
                }
            }
            finally { Object.Destroy(baked); }
            Assert.IsTrue(!float.IsInfinity(top) && !float.IsInfinity(back), "Missing full-body head or torso geometry.");
            localCrown = head.InverseTransformPoint(crownPoint);
            localBack = chest.InverseTransformPoint(backPoint);
        }

        public Vector2 Depths(Vector3 point)
        {
            var modelForward = Vector3.Cross(rightShoulder.position - leftShoulder.position, rigHead.position - hips.position).normalized;
            return new Vector2(eye.InverseTransformPoint(point).z, Vector3.Dot(point - rigChest.position, modelForward));
        }
    }

    // Measure an actual opaque cuboid's two end faces. Each point has one rigid influence in the block skin.
    sealed class Segment
    {
        readonly Transform bone;
        readonly Vector3 proximal, distal;
        public Vector3 End => bone.TransformPoint(distal);
        public Vector3 Axis => bone.TransformVector(distal - proximal).normalized;

        public Segment(Transform node, Transform[] bones, Matrix4x4[] binds, Vector3[] vertices, BoneWeight[] weights,
            int[] opaque, Vector3 bindAxis)
        {
            bone = node;
            int slot = Array.IndexOf(bones, node);
            var points = opaque.Where(i => weights[i].boneIndex0 == slot && weights[i].weight0 > .999f)
                .Select(i => vertices[i]).Distinct().ToArray();
            Assert.IsNotEmpty(points, "No opaque vertices on " + node.name);
            float low = points.Min(v => Vector3.Dot(v, bindAxis)), high = points.Max(v => Vector3.Dot(v, bindAxis));
            Vector3 Face(float level)
            {
                var face = points.Where(v => Mathf.Abs(Vector3.Dot(v, bindAxis) - level) < .0002f).ToArray();
                return binds[slot].MultiplyPoint3x4(face.Aggregate(Vector3.zero, (sum, v) => sum + v) / face.Length);
            }
            proximal = Face(low);
            distal = Face(high);
        }
    }

    sealed class Arm
    {
        readonly Transform carryTrack, clipTrack, shoulder, elbow, wrist, mount;
        readonly Vector3 offset, idleWrist, idleElbow;
        readonly Quaternion angle, idleWristAngle, idleElbowAngle;
        readonly float reach, palmLength, nearPalm, farPalm;
        readonly bool firstPerson;
        readonly Segment upperMesh, lowerMesh, handMesh;
        readonly Vector3 shoulderLocal, idlePalm, idleSourcePoint;
        readonly Quaternion handInForearm;
        float bend, bendChange, bendChangeTime, previousBend, palmBend, localHandTurn, shoulderGap, sourceAxisAngle;
        readonly List<float> palmErrors = new List<float>(), directionDots = new List<float>();
        float palmPeakTime, palmPeak;
        Vector3 lastWrist, lastElbow, lastSource;
        Quaternion lastWristAngle, lastElbowAngle, lastSourceAngle;
        public float positionError, rotationError, wristStep, elbowStep, excessStep, aboveCrown, behindBack;
        public float finalWrist, finalElbow, finalAngle, travel;
        float excessWristTurn, elbowTurn, finalElbowAngle;
        readonly List<float> positions = new List<float>(), rotations = new List<float>();
        float maxPositionTime, maxRotationTime, maxUnreachable;
        (float depth, float time, Vector2 reference) wristBack = (float.NegativeInfinity, 0, default);
        (float depth, float time, Vector2 reference) elbowBack = (float.NegativeInfinity, 0, default);

        public Arm(Animator actor, bool right, Transform carry, Transform clip, Transform equipment, bool first)
        {
            firstPerson = first;
            carryTrack = carry;
            clipTrack = clip;
            mount = equipment;
            shoulder = actor.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            elbow = actor.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            wrist = actor.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled && Array.IndexOf(s.bones, wrist) >= 0);
            var mesh = skin.sharedMesh;
            var bones = skin.bones;
            var binds = mesh.bindposes;
            var opaque = mesh.GetTriangles(0);
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            Vector3 Bind(Transform joint) => binds[Array.IndexOf(bones, joint)].inverse.MultiplyPoint3x4(Vector3.zero);
            Segment Span(Transform joint, Vector3 axis) => new Segment(joint, bones, binds, vertices, weights, opaque, axis.normalized);
            upperMesh = Span(shoulder, Bind(elbow) - Bind(shoulder));
            lowerMesh = Span(elbow, Bind(wrist) - Bind(elbow));
            handMesh = Span(wrist, Bind(wrist) - Bind(elbow));
            previousBend = Vector3.Angle(upperMesh.Axis, lowerMesh.Axis);
            handInForearm = Quaternion.Inverse(elbow.rotation) * wrist.rotation;
            shoulderLocal = shoulder.localPosition;
            idlePalm = mount.InverseTransformPoint(handMesh.End);
            idleSourcePoint = mount.InverseTransformPoint(carry.position);
            palmLength = Vector3.Distance(handMesh.End, wrist.position);
            float upperLength = Vector3.Distance(shoulder.position, elbow.position);
            float lowerAndPalm = Vector3.Distance(elbow.position, handMesh.End);
            nearPalm = Mathf.Abs(upperLength - lowerAndPalm);
            farPalm = upperLength + lowerAndPalm;
            // Infer the offset from the final, rendered idle pose independently of the adapter.
            offset = Quaternion.Inverse(carry.rotation) * (wrist.position - carry.position);
            angle = Quaternion.Inverse(carry.rotation) * wrist.rotation;
            reach = Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, wrist.position);
            idleWrist = mount.InverseTransformPoint(wrist.position);
            idleElbow = mount.InverseTransformPoint(elbow.position);
            idleWristAngle = Quaternion.Inverse(mount.rotation) * wrist.rotation;
            idleElbowAngle = Quaternion.Inverse(mount.rotation) * elbow.rotation;
            lastWrist = lastSource = wrist.position;
            lastElbow = elbow.position;
            lastWristAngle = wrist.rotation;
            lastElbowAngle = elbow.rotation;
            lastSourceAngle = carry.rotation;
        }

        public void Sample(float time, float weight, bool track, bool settled, Body body, Transform player)
        {
            Vector3 actual = wrist.position;
            Vector3 forward = player.forward, up = player.up;
            Quaternion sourceAngle = Quaternion.Lerp(carryTrack.rotation, clipTrack.rotation, weight);
            Vector3 sourcePoint = Vector3.Lerp(carryTrack.position, clipTrack.position, weight);
            Vector3 reference = sourcePoint + sourceAngle * offset;
            float currentBend = Vector3.Angle(upperMesh.Axis, lowerMesh.Axis);
            bend = Mathf.Max(bend, currentBend);
            float change = Mathf.Abs(currentBend - previousBend);
            if (change > bendChange) { bendChange = change; bendChangeTime = time; }
            previousBend = currentBend;
            palmBend = Mathf.Max(palmBend, Vector3.Angle(lowerMesh.Axis, handMesh.Axis));
            localHandTurn = Mathf.Max(localHandTurn, Quaternion.Angle(handInForearm, Quaternion.Inverse(elbow.rotation) * wrist.rotation));
            shoulderGap = Mathf.Max(shoulderGap, Vector3.Distance(shoulder.position, shoulder.parent.TransformPoint(shoulderLocal)));
            sourceAxisAngle = Mathf.Max(sourceAxisAngle, Vector3.Angle(handMesh.Axis, -(sourceAngle * Vector3.up)));
            float step = Vector3.Distance(actual, lastWrist);
            wristStep = Mathf.Max(wristStep, step);
            elbowStep = Mathf.Max(elbowStep, Vector3.Distance(elbow.position, lastElbow));
            excessStep = Mathf.Max(excessStep, step - Vector3.Distance(reference, lastSource));
            excessWristTurn = Mathf.Max(excessWristTurn,
                Quaternion.Angle(wrist.rotation, lastWristAngle) - Quaternion.Angle(sourceAngle, lastSourceAngle));
            elbowTurn = Mathf.Max(elbowTurn, Quaternion.Angle(elbow.rotation, lastElbowAngle));
            lastWristAngle = wrist.rotation;
            lastElbowAngle = elbow.rotation;
            lastSourceAngle = sourceAngle;
            lastWrist = actual;
            lastElbow = elbow.position;
            lastSource = reference;
            aboveCrown = Mathf.Max(aboveCrown, Vector3.Dot(actual - body.Crown, up), Vector3.Dot(elbow.position - body.Crown, up));
            float wristDepth = Vector3.Dot(body.Back - actual, forward), elbowDepth = Vector3.Dot(body.Back - elbow.position, forward);
            if (wristDepth > wristBack.depth) wristBack = (wristDepth, time, body.Depths(actual));
            if (elbowDepth > elbowBack.depth) elbowBack = (elbowDepth, time, body.Depths(elbow.position));
            behindBack = Mathf.Max(behindBack, wristDepth, elbowDepth);
            var localWrist = mount.InverseTransformPoint(actual);
            travel = Mathf.Max(travel, Vector3.Distance(localWrist, idleWrist));
            if (track)
            {
                // A source key can be outside a character's reach. The closest anatomical endpoint is on the shoulder sphere.
                Vector3 reachable = shoulder.position + Vector3.ClampMagnitude(reference - shoulder.position, reach);
                Vector3 palmLine = sourcePoint - shoulder.position;
                Vector3 wantedPalm = firstPerson ? sourcePoint :
                    shoulder.position + palmLine.normalized * Mathf.Clamp(palmLine.magnitude, nearPalm, farPalm);
                float palmGap = Vector3.Distance(handMesh.End, wantedPalm);
                palmErrors.Add(palmGap);
                if (palmGap > palmPeak) { palmPeak = palmGap; palmPeakTime = time; }
                var sourceMotion = mount.InverseTransformPoint(sourcePoint) - idleSourcePoint;
                var palmMotion = mount.InverseTransformPoint(handMesh.End) - idlePalm;
                if (sourceMotion.magnitude > palmLength)
                    directionDots.Add(Vector3.Dot(sourceMotion.normalized, palmMotion.normalized));
                maxUnreachable = Mathf.Max(maxUnreachable, Vector3.Distance(reachable, reference));
                float pos = Vector3.Distance(actual, reachable), rot = Quaternion.Angle(wrist.rotation, sourceAngle * angle);
                positions.Add(pos); rotations.Add(rot);
                if (pos > positionError) { positionError = pos; maxPositionTime = time; }
                if (rot > rotationError) { rotationError = rot; maxRotationTime = time; }
            }
            if (settled)
            {
                finalWrist = Mathf.Max(finalWrist, Vector3.Distance(localWrist, idleWrist));
                finalElbow = Mathf.Max(finalElbow, Vector3.Distance(mount.InverseTransformPoint(elbow.position), idleElbow));
                finalAngle = Mathf.Max(finalAngle, Quaternion.Angle(Quaternion.Inverse(mount.rotation) * wrist.rotation, idleWristAngle));
                finalElbowAngle = Mathf.Max(finalElbowAngle, Quaternion.Angle(Quaternion.Inverse(mount.rotation) * elbow.rotation, idleElbowAngle));
            }
        }

        public void Verify(string id, List<string> errors)
        {
            string Distribution(List<float> values, float maxTime)
            {
                if (values.Count == 0) return "no samples";
                values.Sort();
                return $"{values[values.Count / 2]:F3}/{values[Mathf.FloorToInt(.95f * (values.Count - 1))]:F3}/{values[values.Count - 1]:F3}@{maxTime:F3}s";
            }
            string Depth((float depth, float time, Vector2 reference) sample) =>
                $"{sample.depth:F3}@{sample.time:F3}s (eye={sample.reference.x:F3}, model={sample.reference.y:F3})";
            Debug.Log($"BLOCK_RELOAD_LIMB {id} P50/P95/max position(m)={Distribution(positions, maxPositionTime)} turn(deg)={Distribution(rotations, maxRotationTime)} " +
                $"tip(m)={Distribution(palmErrors, palmPeakTime)} source overreach(m)={maxUnreachable:F3}, signed behind plane(m): wrist={Depth(wristBack)}, elbow={Depth(elbowBack)} " +
                $"visible elbow/palm bend={bend:F1}/{palmBend:F1} deg, max elbow change={bendChange:F1}@{bendChangeTime:F3}s, source axis={sourceAxisAngle:F1}, shoulder drift={shoulderGap:F4} m");
            // Source and Humanoid are independently sampled. Allow centimetres for the IK solve and a small wrist-axis tolerance.
            void Limit(string name, float value, float maximum)
            {
                if (!(value <= maximum)) errors.Add($"{id} {name} {value:F3} > {maximum:F3}");
            }
            Limit("visible forearm to mitten bend (deg)", palmBend, 5f);
            Limit("mitten relative rotation change (deg)", localHandTurn, 2f);
            if (firstPerson)
            {
                Limit("visible upper/forearm bend (deg)", bend, 5f);
                Limit("visible arm direction relative to source (deg)", sourceAxisAngle, 8f);
                Limit("source to visible palm tip gap (m)", palmPeak, .035f);
                Limit("source wrist rotation (deg)", rotationError, 12f);
            }
            else
            {
                Limit("shoulder attachment drift (m)", shoulderGap, .012f);
                Limit("single-frame elbow bend change (deg)", bendChange, 30f);
                if (palmErrors.Count > 0)
                    Limit("reachable palm tip error p95 (m)", palmErrors[Mathf.FloorToInt(.95f * (palmErrors.Count - 1))], palmLength);
                if (directionDots.Count > 0)
                {
                    directionDots.Sort();
                    if (directionDots[directionDots.Count / 10] <= 0)
                        errors.Add(id + " visible palm moves opposite the source on over 10% of substantial excursions");
                }
            }
            Limit("single-frame wrist travel (m)", wristStep, .22f);
            Limit("single-frame elbow travel (m)", elbowStep, .16f);
            Limit("wrist step beyond source movement (m)", excessStep, .10f);
            Limit("wrist turn beyond source movement (deg/frame)", excessWristTurn, 45f);
            Limit("single-frame forearm turn (deg)", elbowTurn, 75f);
            Limit("above head crown (m)", aboveCrown, .025f);
            Limit("behind back (m)", behindBack, .035f);
            Limit("idle wrist drift (m)", finalWrist, .025f);
            Limit("idle elbow drift (m)", finalElbow, .035f);
            Limit("idle wrist rotation (deg)", finalAngle, 6f);
            Limit("idle forearm rotation (deg)", finalElbowAngle, 9f);
        }
    }

    [UnityTest]
    public IEnumerator BothBlockWristsFollowTheAuthoredTracksAndReturnToCarry()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var actor = motor.GetComponent<CharacterPresentation>().Animator;
        var perspective = motor.GetComponent<PlayerPerspective>();
        var view = gun.m4;
        Transform Pin(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
        var carryPin = Pin(view.barrelSocket, "L_MALE");
        var leftPin = Pin(view.support, "L_MALE");
        var rightPin = Pin(view.rightGrip, "R_MALE");
        var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
        string output = Environment.GetEnvironmentVariable("NIGHTFALL_BLOCK_RELOAD_FRAMES");
        bool record = !string.IsNullOrWhiteSpace(output);
        var errors = new List<string>();
        float previousStep = Time.captureDeltaTime, previousAspect = motor.view.aspect;
        Camera outside = null;
        RenderTexture target = null;
        Texture2D pixels = null;
        try
        {
            Time.captureDeltaTime = 1f / Hz;
            motor.enabled = gun.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            motor.SetInputEnabled(true);
            motor.view.aspect = 16f / 9f;
            view.Paused = false;
            if (record)
            {
                target = RenderTexture.GetTemporary(960, 540, 24);
                pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
                outside = new GameObject("Reload review camera").AddComponent<Camera>();
                outside.CopyFrom(motor.view);
                outside.enabled = false;
                outside.fieldOfView = 33f;
                outside.transform.position = motor.transform.TransformPoint(new Vector3(2.2f, 1.28f, 2.72f));
                outside.transform.LookAt(motor.transform.TransformPoint(new Vector3(0, .89f, .05f)));
            }
            foreach (bool third in new[] {false, true})
            {
                perspective.SetThirdPerson(third);
                Body body = null;
                foreach (string clip in new[] {"mag_reload", "mag_reload_empty", "mag_reload_charge"})
                {
                    string id = (third ? "third-" : "first-") + clip;
                    string directory = record ? Directory.CreateDirectory(Path.Combine(output, id)).FullName : null;
                    view.Play("base");
                    for (int i = 0; i < 15; i++) yield return null;
                    Arm left = null, right = null;
                    observer.capture = () =>
                    {
                        body ??= new Body(actor, motor, third);
                        left = new Arm(actor, false, carryPin, leftPin, gun.weaponRoot, !third);
                        right = new Arm(actor, true, rightPin, rightPin, gun.weaponRoot, !third);
                        if (record) BlockLocomotionCapture.SaveFrame(third ? outside : motor.view, target, pixels, Path.Combine(directory, "000.png"));
                    };
                    yield return null;
                    view.Play(clip);
                    float duration = view.Duration;
                    int clipTicks = Mathf.CeilToInt(duration * Hz);
                    int tracked = 0, settled = 0, frame = 1, mark = 0;
                    float[] keys = clip == "mag_reload" ? new[] {.45f, .85f, 1.43f, 1.80f} : new[] {.45f, .85f, 1.43f, 1.80f, 3.1f};
                    for (int tick = 0; tick < clipTicks + 18; tick++)
                    {
                        int index = tick;
                        observer.capture = () =>
                        {
                            bool active = view.Motion == clip;
                            bool middle = active;
                            bool idle = view.Motion == "base" && index >= clipTicks + 6;
                            if (middle) tracked++;
                            if (idle) settled++;
                            if (active && mark < keys.Length && Mathf.Abs(view.Elapsed - keys[mark]) <= 1f / Hz) mark++;
                            float weight = active ? LeftTrackWeight(clip, view.Elapsed) : 0;
                            float time = active ? view.Elapsed : (index + 1f) / Hz;
                            left.Sample(time, weight, middle, idle, body, motor.transform);
                            right.Sample(time, 1f, middle, idle, body, motor.transform);
                            if (record && (index + 1) % (Hz / CaptureHz) == 0)
                                BlockLocomotionCapture.SaveFrame(third ? outside : motor.view, target, pixels,
                                    Path.Combine(directory, (frame++).ToString("D3") + ".png"));
                        };
                        yield return null;
                    }
                    if (mark != keys.Length || tracked < clipTicks - 2 || settled < 8 || view.Motion != "base")
                        errors.Add($"{id} sampled {mark}/{keys.Length} key poses, {tracked} middle frames, {settled} settled frames; final clip {view.Motion}");
                    if (left.travel < .12f) errors.Add($"{id} support wrist travel only {left.travel:F3} m");
                    left.Verify(id + " left", errors);
                    right.Verify(id + " right", errors);
                    Debug.Log($"BLOCK_RELOAD_TRACK {id} n={tracked} keys={mark} left/right wrist error={left.positionError:F3}/{right.positionError:F3} m turn={left.rotationError:F1}/{right.rotationError:F1} deg");
                }
            }
        }
        finally
        {
            observer.capture = null;
            Time.captureDeltaTime = previousStep;
            motor.view.aspect = previousAspect;
            view.Play("base");
            gun.enabled = motor.enabled = true;
            if (target) RenderTexture.ReleaseTemporary(target);
            if (pixels) Object.Destroy(pixels);
            if (outside) Object.Destroy(outside.gameObject);
            Object.Destroy(observer);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
        Assert.That(errors, Is.Empty, string.Join("\n", errors));
    }
}
