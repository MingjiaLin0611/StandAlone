using UnityEngine;

namespace Nightfall
{
    [DefaultExecutionOrder(100)]
    public sealed class CharacterGrip : MonoBehaviour
    {
        public Transform leftWrist, rightWrist;
        public Vector3 leftOffset, rightOffset;
        public bool searching;
        public Quaternion magazinePalm;
        public Quaternion magazineFrame;
        public float magazineGrip;
        [System.NonSerialized] public float firstPersonCarry;
        internal bool blockFirstPerson;

        Hand left, right;
        float support = 1;

        void Awake()
        {
            var animator = GetComponent<Animator>();
            // Capture each avatar's axes before its first animated frame.
            left = new Hand(animator, false);
            right = new Hand(animator, true);
        }

        void LateUpdate()
        {
            if (!rightWrist) return;
            // Apply after the search overlay and locomotion have both sampled.
            support = Mathf.MoveTowards(support, searching ? 0 : 1, Time.unscaledDeltaTime / .22f);
            right.Fit(rightWrist, rightOffset, 1, viewCarry: firstPersonCarry);
            if (leftWrist) left.Fit(leftWrist, leftOffset, Mathf.SmoothStep(0, 1, support),
                magazinePalm, magazineGrip, magazineFrame, firstPersonCarry);
        }

        // Equipment samples its moving wrist anchors before this component's LateUpdate.
        public void SetBlockArmTrack(bool right, Pose sourceFrame)
        {
            (right ? this.right : left)?.SetBlockTrack(sourceFrame, blockFirstPerson);
        }

        internal void RestoreBlockShoulders()
        {
            left?.RestoreShoulder();
            right?.RestoreShoulder();
        }

        void OnDisable() => RestoreBlockShoulders();

        // Also used by the character preview, after evaluating its playable.
        public sealed class Hand
        {
            // The support palm travels diagonally along the prop. Pointing it
            // straight across forces the wrist to bend sideways against the forearm.
            static readonly Quaternion SupportPalm = Quaternion.LookRotation(
                new Vector3(.60f, .28f, .75f), new Vector3(.22f, .97f, 0));
            readonly Transform upper, forearm, wrist;
            readonly bool right;
            readonly Quaternion palmInWrist;
            readonly Vector3 knuckleInWrist, palmNormalInForearm;
            readonly bool hasPalm;
            readonly Digit[] digits;
            readonly bool blockHand;
            readonly float blockPalmLength;
            readonly Quaternion blockWristRest;
            readonly Quaternion blockUpperRest, blockForearmRest;
            readonly Quaternion upperFromShaft, forearmFromShaft, wristFromShaft;
            readonly float wristToPalmEnd;
            Transform lastAnchor, contact;
            Pose sourceFrame;
            int trackFrameNumber = -1;
            bool trackFirstPerson, shoulderMoved;
            Vector3 shoulderLocalPosition;
            Transform previousCarry;
            Vector3 previousBendInCarry;
            float previousFlex;

            public Hand(Animator animator, bool right)
            {
                this.right = right;
                upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                forearm = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                wrist = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                if (!upper || !forearm || !wrist) return;
                blockHand = animator.GetComponent<BlockCharacterRig>();
                if (blockHand)
                {
                    var knuckle = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
                    blockPalmLength = knuckle ? Vector3.Distance(wrist.position, knuckle.position) : 0;
                    blockWristRest = wrist.localRotation;
                    var shoulders = animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position -
                        animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
                    var up = animator.GetBoneTransform(HumanBodyBones.Head).position - animator.GetBoneTransform(HumanBodyBones.Hips).position;
                    var facing = Vector3.Cross(shoulders, up);
                    var restBasis = Quaternion.Inverse(Quaternion.LookRotation(facing, up));
                    blockUpperRest = restBasis * upper.rotation;
                    blockForearmRest = restBasis * forearm.rotation;
                    var upperBasis = Quaternion.LookRotation(forearm.position - upper.position, facing);
                    var forearmBasis = Quaternion.LookRotation(wrist.position - forearm.position, facing);
                    upperFromShaft = Quaternion.Inverse(upperBasis) * upper.rotation;
                    forearmFromShaft = Quaternion.Inverse(forearmBasis) * forearm.rotation;
                    wristFromShaft = Quaternion.Inverse(forearmBasis) * wrist.rotation;
                    var tip = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleDistal : HumanBodyBones.LeftMiddleDistal);
                    wristToPalmEnd = tip ? Mathf.Max(0, Vector3.Dot(tip.position - wrist.position,
                        (wrist.position - forearm.position).normalized)) : .35f * Vector3.Distance(forearm.position, wrist.position);
                    return;
                }
                int first = (int)(right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal);
                Transform Finger(int index, int joint) =>
                    animator.GetBoneTransform((HumanBodyBones)(first + index * 3 + joint));
                var indexBone = Finger(1, 0);
                var middle = Finger(2, 0);
                var little = Finger(4, 0);
                if (!indexBone || !little) return;
                var center = middle ? middle.position : (indexBone.position + little.position) * .5f;
                var forward = center - wrist.position;
                var palm = Vector3.Cross(forward, little.position - indexBone.position) * (right ? -1 : 1);
                if (palm.sqrMagnitude < 1e-12f) return;
                palmInWrist = Quaternion.Inverse(wrist.rotation) * Quaternion.LookRotation(forward, palm);
                knuckleInWrist = wrist.InverseTransformPoint(center);
                palmNormalInForearm = forearm.InverseTransformDirection(palm.normalized);
                hasPalm = true;
                digits = new Digit[5];
                for (int i = 0; i < digits.Length; i++)
                    digits[i] = new Digit(Finger(i, 0), Finger(i, 1), Finger(i, 2));
            }

            internal void SetBlockTrack(Pose frame, bool firstPerson)
            {
                if (!blockHand) return;
                sourceFrame = frame;
                trackFirstPerson = firstPerson;
                trackFrameNumber = Time.frameCount;
            }

            internal void RestoreShoulder()
            {
                if (!shoulderMoved) return;
                upper.localPosition = shoulderLocalPosition;
                shoulderMoved = false;
            }

            public void Fit(Transform anchor, Vector3 offset, float weight, Quaternion magazinePalm = default,
                float magazineGrip = 0, Quaternion magazineFrame = default, float viewCarry = 0)
            {
                if (!anchor || !upper || !forearm || !wrist) return;
                if (anchor != lastAnchor)
                {
                    lastAnchor = anchor;
                    contact = anchor.Find("Palm contact");
                }
                var upperPose = upper.localRotation;
                var lowerPose = forearm.localRotation;
                var wristPose = wrist.localRotation;
                if (blockHand)
                {
                    if (weight > 0) FitBlock(anchor, weight, upperPose, lowerPose, wristPose);
                    return;
                }
                var palm = (right
                    ? Quaternion.LookRotation(anchor.forward + .25f * anchor.up, -anchor.right)
                    : anchor.rotation * SupportPalm) * Quaternion.Euler(offset);
                var goal = anchor.position;
                if (hasPalm && contact)
                {
                    // Pin the knuckle instead of assuming all avatars have the same palm length.
                    var measured = Quaternion.Inverse(wrist.rotation) * wrist.TransformVector(knuckleInWrist);
                    goal = contact.position - palm * Quaternion.Inverse(palmInWrist) * measured;
                }

                if (weight > 0)
                {
                    // Orient the support forearm up from below the first-person view while keeping the knuckle on the fore-end.
                    var forearmDirection = Vector3.Lerp(new Vector3(.76f, .43f, .48f),
                        new Vector3(.53f, .70f, .57f), viewCarry).normalized;
                    SolveArm(anchor, goal, magazineFrame, magazineGrip, forearmDirection);
                    if (!right && hasPalm && contact)
                    {
                        // Keep the knuckle on the grip while limiting wrist bend as the torso moves.
                        var forearmAxis = (wrist.position - forearm.position).normalized;
                        var desired = palm * Vector3.forward;
                        float bendLimit = Mathf.Lerp(32f, 18f, viewCarry) * Mathf.Deg2Rad;
                        var natural = Vector3.RotateTowards(forearmAxis, desired, bendLimit, 0);
                        palm = Quaternion.FromToRotation(desired, natural) * palm;
                        // At full magazine contact its side and edge determine the wrist orientation.
                        if (magazineGrip > 0) palm = Quaternion.Slerp(palm, magazinePalm, magazineGrip);
                        var knuckle = Quaternion.Inverse(wrist.rotation) * wrist.TransformVector(knuckleInWrist);
                        SolveArm(anchor, contact.position - palm * Quaternion.Inverse(palmInWrist) * knuckle,
                            magazineFrame, magazineGrip, forearmDirection);
                    }
                    if (hasPalm)
                    {
                        var axis = (wrist.position - forearm.position).normalized;
                        var from = Vector3.ProjectOnPlane(forearm.TransformDirection(palmNormalInForearm), axis);
                        var to = Vector3.ProjectOnPlane(palm * Vector3.up, axis);
                        if (from.sqrMagnitude > .001f && to.sqrMagnitude > .001f)
                        {
                            float roll = Vector3.SignedAngle(from, to, axis);
                            float animatedRoll = .70f * Mathf.Clamp(roll, -100, 100);
                            // When the hand is planted on the first-person rifle, use its palm plane
                            // to resolve the forearm twist left undetermined by the elbow and wrist positions.
                            float appliedRoll = Mathf.Lerp(animatedRoll, roll, viewCarry);
                            forearm.rotation = Quaternion.AngleAxis(appliedRoll, axis) * forearm.rotation;
                        }
                        wrist.rotation = palm * Quaternion.Inverse(palmInWrist);
                    }
                    // Blend local rotations so reaching out/returning does not shorten either arm bone.
                    upper.localRotation = Quaternion.Slerp(upperPose, upper.localRotation, weight);
                    forearm.localRotation = Quaternion.Slerp(lowerPose, forearm.localRotation, weight);
                    wrist.localRotation = Quaternion.Slerp(wristPose, wrist.localRotation, weight);
                }

                if (!hasPalm) return;
                var handFrame = wrist.rotation * palmInWrist;
                if (!right) handFrame *= Quaternion.Inverse(SupportPalm);
                for (int i = 0; i < digits.Length; i++)
                    digits[i].Pose(handFrame, i, right, weight, magazineFrame, magazineGrip);
            }

            void FitBlock(Transform anchor, float weight, Quaternion upperPose, Quaternion lowerPose, Quaternion wristPose)
            {
                bool currentTrack = trackFrameNumber == Time.frameCount;
                if (trackFirstPerson && currentTrack)
                {
                    // Source MALE local +Y runs from the palm end to the shoulder.
                    // Only the isolated view mesh can move its shoulder to fit the original solid arm.
                    var shaft = sourceFrame.rotation * Quaternion.Euler(90f, 0f, 0f);
                    shoulderLocalPosition = upper.localPosition;
                    shoulderMoved = true;
                    upper.rotation = shaft * upperFromShaft;
                    forearm.rotation = shaft * forearmFromShaft;
                    wrist.rotation = shaft * wristFromShaft;
                    var wristTarget = sourceFrame.position + sourceFrame.up * wristToPalmEnd;
                    upper.position += wristTarget - wrist.position;
                    upper.localPosition = Vector3.Lerp(shoulderLocalPosition, upper.localPosition, weight);
                    upper.localRotation = Quaternion.Slerp(upperPose, upper.localRotation, weight);
                    forearm.localRotation = Quaternion.Slerp(lowerPose, forearm.localRotation, weight);
                    wrist.localRotation = Quaternion.Slerp(wristPose, wrist.localRotation, weight);
                    previousCarry = null;
                    return;
                }
                // A two-bone positional solve leaves roll about each segment unconstrained.
                // Seed it from the carried prop's frame, independent of the gait's sampled twist.
                var carry = anchor.parent ? anchor.parent : anchor;
                upper.rotation = carry.rotation * blockUpperRest;
                forearm.rotation = carry.rotation * blockForearmRest;
                if (currentTrack) SolveBlockPalm(carry);
                else
                {
                    // Other equipment and the editor preview provide wrist sockets without a solid-arm track.
                    var direction = right ? new Vector3(-.36f, .32f, .88f) : new Vector3(.50f, .50f, .71f);
                    var edge = new Vector3(right ? .018f : -.036f, -.052f, 0f);
                    var target = contact ? contact.position + anchor.TransformDirection(edge - direction * blockPalmLength)
                        : anchor.position;
                    SolveArm(anchor, target, Quaternion.identity, 0, direction);
                    previousCarry = null;
                }
                wrist.localRotation = blockWristRest;
                upper.localRotation = Quaternion.Slerp(upperPose, upper.localRotation, weight);
                forearm.localRotation = Quaternion.Slerp(lowerPose, forearm.localRotation, weight);
                wrist.localRotation = Quaternion.Slerp(wristPose, wrist.localRotation, weight);
            }

            // Full-body shoulders stay attached to the torso. Solve the entire lower block
            // (forearm + hand) as one link, targeting the visible tip of the palm.
            void SolveBlockPalm(Transform carry)
            {
                var root = upper.position;
                float a = Vector3.Distance(root, forearm.position);
                float b = Vector3.Distance(forearm.position, wrist.position) + wristToPalmEnd;
                var ray = sourceFrame.position - root;
                float distance = ray.magnitude;
                if (distance < .0001f || a < .0001f || b < .0001f) return;
                var axis = ray / distance;
                float cosFlex = Mathf.Clamp((distance * distance - a*a - b*b) / (2*a*b), -1f, 1f);
                // Preserve a readable block elbow even when the source palm passes very near the shoulder.
                float flex = Mathf.Min(110f, Mathf.Acos(cosFlex) * Mathf.Rad2Deg);
                float maxArc = 1080f * Time.deltaTime;
                if (previousCarry == carry) flex = Mathf.MoveTowards(previousFlex, flex, maxArc);
                float d = Mathf.Sqrt(a*a + b*b + 2*a*b*Mathf.Cos(flex*Mathf.Deg2Rad));
                float along = (a*a - b*b + d*d) / (2*d);
                var bend = Vector3.ProjectOnPlane(sourceFrame.up, axis);
                if (previousCarry == carry)
                {
                    // At the axis crossing, continue around the IK circle from the last rendered elbow.
                    var previous = Vector3.ProjectOnPlane(carry.TransformDirection(previousBendInCarry), axis);
                    if (previous.sqrMagnitude > .0001f)
                    {
                        float arc = bend.sqrMagnitude > .0001f ? Vector3.SignedAngle(previous, bend, axis) : 0;
                        bend = Quaternion.AngleAxis(Mathf.Clamp(arc, -maxArc, maxArc), axis) * previous;
                    }
                }
                if (bend.sqrMagnitude < .0001f) bend = Vector3.ProjectOnPlane(sourceFrame.rotation * Vector3.forward, axis);
                previousCarry = carry;
                previousFlex = flex;
                previousBendInCarry = carry.InverseTransformDirection(bend.normalized);
                var elbow = root + axis * along + bend.normalized * Mathf.Sqrt(Mathf.Max(0, a*a-along*along));
                upper.rotation = Quaternion.FromToRotation(forearm.position - root, elbow - root) * upper.rotation;
                var align = Quaternion.FromToRotation(-sourceFrame.up, root + axis * d - forearm.position);
                forearm.rotation = align * sourceFrame.rotation * Quaternion.Euler(90f, 0f, 0f) * forearmFromShaft;
            }

            void SolveArm(Transform anchor, Vector3 target, Quaternion magazineFrame, float magazineGrip, Vector3 forearmDirection)
            {
                var root = upper.position;
                float a = Vector3.Distance(root, forearm.position);
                float b = Vector3.Distance(forearm.position, wrist.position);
                var reach = target - root;
                float distance = reach.magnitude;
                if (distance < .0001f || a < .0001f || b < .0001f) return;
                var axis = reach / distance;
                float d = Mathf.Clamp(distance, Mathf.Abs(a-b) + .00001f, a+b - .00001f);
                float along = (a*a - b*b + d*d) / (2*d);
                // Choose the support elbow on the IK circle nearest a smooth
                // continuation of the wrist line, even as the torso runs underneath it.
                var pole = right
                    ? -anchor.up + anchor.right * .55f - .12f * anchor.forward
                    : target - root - b * anchor.TransformDirection(forearmDirection);
                if (magazineGrip > 0)
                    pole = Vector3.Slerp(pole.normalized, magazineFrame * new Vector3(1f, -.5f, .15f).normalized, magazineGrip);
                var bend = Vector3.ProjectOnPlane(pole, axis);
                if (bend.sqrMagnitude < .0001f) bend = Vector3.ProjectOnPlane(forearm.position-root, axis);
                var elbow = root + axis * along + bend.normalized * Mathf.Sqrt(Mathf.Max(0, a*a-along*along));
                upper.rotation = Quaternion.FromToRotation(forearm.position-root, elbow-root) * upper.rotation;
                forearm.rotation = Quaternion.FromToRotation(wrist.position-forearm.position,
                    root + axis*d - forearm.position) * forearm.rotation;
            }
        }

        sealed class Digit
        {
            readonly Transform[] joints;
            readonly Vector3[] axes = new Vector3[3];
            readonly Quaternion[] rest = new Quaternion[3];

            public Digit(Transform proximal, Transform intermediate, Transform distal)
            {
                joints = new[] { proximal, intermediate, distal };
                for (int j = 0; j < joints.Length; j++)
                {
                    var joint = joints[j];
                    if (!joint) continue;
                    rest[j] = joint.localRotation;
                    Transform next = j < 2 ? joints[j + 1] : (joint.childCount > 0 ? joint.GetChild(0) : null);
                    Vector3 direction = next ? next.position - joint.position :
                        j > 0 && joints[j - 1] ? joint.position - joints[j - 1].position : Vector3.zero;
                    axes[j] = joint.InverseTransformDirection(direction.normalized);
                }
            }

            static Vector3 Direction(int finger, int joint, bool right)
            {
                if (!right)
                {
                    // Across and up the visible far edge. These directions are in
                    // the tilted hand's prop frame so thumb and fingers can approach
                    // opposite sides without turning the entire palm sideways.
                    if (finger == 0)
                        return joint switch {
                            0 => new Vector3(.14f, .59f, .80f),
                            1 => new Vector3(.13f, .34f, .93f),
                            _ => new Vector3(.09f, .08f, .99f)
                        };
                    float bend = (joint switch { 0 => 29, 1 => 87, _ => 140 }) + (finger - 2) * 4;
                    float radians = bend * Mathf.Deg2Rad;
                    return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), .25f - (finger - 2) * .06f);
                }
                if (finger == 0)
                {
                    return joint switch {
                        0 => new Vector3(.35f, .45f, .82f),
                        1 => new Vector3(.06f, .84f, .56f),
                        _ => new Vector3(-.53f, .65f, .48f)
                    };
                }

                // Phalanx headings in the measured palm frame. The shorter outer
                // digits turn earlier. Each finger retains a little lateral separation.
                float flex;
                if (finger == 1)
                    flex = joint switch { 0 => -2, 1 => 3, _ => 10 };
                else
                    flex = (joint switch { 0 => 36, 1 => 95, _ => 148 }) + (finger - 2) * 3;
                var curl = Quaternion.AngleAxis(-flex, Vector3.right) * Vector3.forward;
                curl.x = (finger - 2.5f) * .035f;
                return curl;
            }

            // Proximal, middle and distal headings in magazine space. The thumb rests on
            // its near side; the four shorter chains curl around the edge onto the far side.
            static readonly Vector3[,] MagazineCurl = {
                { new(-.610f, .702f, -.367f), new(-.442f, .287f, -.850f), new(.121f, .080f, -.989f) }, // Thumb
                { new(-.923f, .025f, -.385f), new(-.765f, .025f, .644f), new(-.052f, .025f, .998f) }, // Index
                { new(-.935f, .025f, -.354f), new(-.750f, .025f, .661f), new(.063f, .025f, .998f) },  // Middle
                { new(-.895f, .025f, -.445f), new(-.806f, .025f, .592f), new(-.067f, .025f, .997f) }, // Ring
                { new(-.877f, .025f, -.480f), new(-1.00f, .025f, .013f), new(-.486f, .025f, .873f) }  // Little
            };

            public void Pose(Quaternion palm, int finger, bool right, float weight, Quaternion magazineFrame, float magazineGrip)
            {
                for (int j = 0; j < joints.Length; j++)
                {
                    var joint = joints[j];
                    if (!joint || axes[j].sqrMagnitude < .5f) continue;
                    // Generated movement clips do not key digits. Restore the neutral
                    // transform first so partially releasing a hand never accumulates curl.
                    joint.localRotation = rest[j];
                    if (weight <= 0) continue;
                    var direction = palm * Direction(finger, j, right);
                    if (magazineGrip > 0)
                        direction = Vector3.Slerp(direction.normalized, magazineFrame * MagazineCurl[finger, j], magazineGrip);
                    var turn = Quaternion.FromToRotation(joint.TransformDirection(axes[j]), direction);
                    joint.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * joint.rotation;
                }
            }
        }
    }
}
