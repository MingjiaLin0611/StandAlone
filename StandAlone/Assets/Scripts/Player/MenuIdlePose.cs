using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    // Shapes the menu silhouette on top of the selected avatar's breathing idle.
    // The display frame is normalized for facing even when the imported rig isn't.
    public sealed class MenuIdlePose : MonoBehaviour
    {
        Animator actor;
        Transform frame, hips, rightShoulder, leftShoulder;
        RelaxedHand rightHand, leftHand;
        float shoulderWidth, rightReach, leftReach, breathPhase;

        public void Initialize(Animator animator, Transform display)
        {
            actor = animator;
            frame = display;
            hips = Bone(HumanBodyBones.Hips);
            rightShoulder = Bone(HumanBodyBones.RightUpperArm);
            leftShoulder = Bone(HumanBodyBones.LeftUpperArm);
            shoulderWidth = Vector3.Distance(rightShoulder.position, leftShoulder.position);
            rightReach = Reach(rightShoulder, Bone(HumanBodyBones.RightLowerArm), Bone(HumanBodyBones.RightHand));
            leftReach = Reach(leftShoulder, Bone(HumanBodyBones.LeftLowerArm), Bone(HumanBodyBones.LeftHand));
            rightHand = new RelaxedHand(actor, true);
            leftHand = new RelaxedHand(actor, false);
        }

        Transform Bone(HumanBodyBones bone) => actor.GetBoneTransform(bone);

        static float Reach(Transform shoulder, Transform elbow, Transform wrist) =>
            Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, wrist.position);

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !frame) return;
            // Standing supplies the avatar's narrow stance and ankle height.
            // Only layer the torso shift and asymmetric arm pose over it.
            breathPhase = Mathf.Repeat(breathPhase + Time.unscaledDeltaTime * actor.speed * 1.42f, Mathf.PI * 2f);
            float breath = Mathf.Sin(breathPhase);
            actor.bodyPosition += frame.right * (shoulderWidth * -.062f) + frame.up * (shoulderWidth * (.007f * breath - .015f));
            actor.bodyRotation = Quaternion.AngleAxis(-1.7f, frame.forward) * actor.bodyRotation;

            // The right wrist settles at the outer front waist. The separate
            // outward elbow hint keeps the triangular gap visible from the front.
            var waist = hips.position + frame.right * (shoulderWidth * .61f) + frame.forward * (shoulderWidth * .27f);
            waist += frame.up * (Vector3.Dot(rightShoulder.position - waist, frame.up) - rightReach * .67f);
            SetHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, waist,
                rightShoulder.position + frame.TransformDirection(new Vector3(.83f, -.45f, -.22f)) * rightReach);

            var low = leftShoulder.position + frame.TransformDirection(new Vector3(-.14f, -.94f, .12f)) * leftReach;
            SetHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, low,
                leftShoulder.position + frame.TransformDirection(new Vector3(-.22f, -.52f, -.33f)) * leftReach);
        }

        void SetHand(AvatarIKGoal hand, AvatarIKHint elbow, Vector3 position, Vector3 hint)
        {
            actor.SetIKPositionWeight(hand, 1);
            actor.SetIKPosition(hand, position);
            actor.SetIKHintPositionWeight(elbow, 1);
            actor.SetIKHintPosition(elbow, hint);
        }

        void LateUpdate()
        {
            if (!frame) return;
            rightHand.Pose(frame, new Vector3(-.28f, -.89f, .28f), new Vector3(-.88f, .15f, -.35f));
            leftHand.Pose(frame, new Vector3(.10f, -.98f, .15f), new Vector3(.72f, .08f, .62f));
        }

        sealed class RelaxedHand
        {
            readonly Transform wrist;
            readonly Quaternion palmInWrist;
            readonly List<(Transform bone, Quaternion rotation)> fingers = new();
            readonly bool calibrated;

            public RelaxedHand(Animator animator, bool right)
            {
                wrist = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                int first = (int)(right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal);
                Transform Joint(int finger, int part) =>
                    animator.GetBoneTransform((HumanBodyBones)(first + finger * 3 + part));
                var index = Joint(1, 0);
                var little = Joint(4, 0);
                if (!index || !little) return;
                var forward = (index.position + little.position) * .5f - wrist.position;
                var palm = Vector3.Cross(forward, little.position - index.position) * (right ? -1 : 1);
                if (palm.sqrMagnitude < 1e-12f) return;
                palm.Normalize();
                palmInWrist = Quaternion.Inverse(wrist.rotation) * Quaternion.LookRotation(forward, palm);
                calibrated = true;

                for (int digit = 1; digit <= 4; digit++)
                for (int part = 0; part < 3; part++)
                {
                    var joint = Joint(digit, part);
                    if (!joint) continue;
                    var next = part < 2 ? Joint(digit, part + 1) : joint.childCount > 0 ? joint.GetChild(0) : null;
                    var direction = next ? next.position - joint.position : joint.position - joint.parent.position;
                    var axis = joint.InverseTransformDirection(Vector3.Cross(direction.normalized, palm));
                    if (axis.sqrMagnitude < .001f) continue;
                    float curl = (right ? 7 : 11) + digit * 2 + (part == 1 ? 5 : 0);
                    fingers.Add((joint, joint.localRotation * Quaternion.AngleAxis(curl, axis)));
                }
            }

            public void Pose(Transform display, Vector3 direction, Vector3 palm)
            {
                if (!calibrated) return;
                wrist.rotation = display.rotation * Quaternion.LookRotation(direction, palm) * Quaternion.Inverse(palmInWrist);
                foreach (var finger in fingers) finger.bone.localRotation = finger.rotation;
            }
        }
    }
}
