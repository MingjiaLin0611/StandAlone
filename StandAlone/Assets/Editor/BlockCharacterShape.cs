using UnityEngine;
using Bone = UnityEngine.HumanBodyBones;
using Builder = BlockCharacterBuilder;

// Operates in atlas pixels in the T-pose. Use the same transform for the visible skin
// and its joints, so the mitten, knee, neck and palm contacts meet in both perspectives.
internal static class BlockCharacterShape
{
    const float HeadScale = .56f;
    const float BodyHeightScale = (32 - 8 * HeadScale) / 24;
    const float HeightScale = .978f;
    const float ShoulderHalfSpan = 2.28f;

    public static Vector3 Saki(Bone bone, Vector3 point, int armWidth)
    {
        if (bone == Bone.Head)
        {
            point.x *= HeadScale;
            point.z *= HeadScale;
            point.y = 24 * BodyHeightScale * HeightScale + (point.y - 24) * HeadScale;
            return point;
        }
        if ((bone >= Bone.LeftUpperArm && bone <= Bone.RightHand) ||
            (bone >= Bone.LeftThumbProximal && bone <= Bone.RightLittleDistal))
        {
            // The same square section runs through shoulder, elbow, wrist and palm.
            // Keep the joint chain at the scale used to fit the existing equipment.
            const float armSection = .42f;
            float shoulder = Builder.ShoulderX(armWidth);
            float wrist = shoulder + Builder.ArmPivotRow - Builder.WristRow;
            float x = Mathf.Abs(point.x);
            point.x = Mathf.Sign(point.x) * (ShoulderHalfSpan +
                (Mathf.Min(x, wrist) - shoulder) * .91f + Mathf.Max(0, x - wrist) * .73f);
            point.y = Builder.ShoulderY * BodyHeightScale * HeightScale + (point.y - Builder.ShoulderY) * armSection;
            point.z *= armSection;
            return point;
        }
        if ((bone >= Bone.LeftUpperLeg && bone <= Bone.RightFoot) || bone == Bone.LeftToes || bone == Bone.RightToes)
        {
            // A corner of either leg can lie on or across the centre line. Use the assigned side.
            bool right = bone == Bone.RightUpperLeg || bone == Bone.RightLowerLeg || bone == Bone.RightFoot || bone == Bone.RightToes;
            float axis = right ? 2 : -2;
            point.x = axis * .72f + (point.x - axis) * .70f;
            point.z *= .70f;
        }
        else
        {
            point.x *= .69f;
            point.z *= .80f;
        }
        point.y *= BodyHeightScale * HeightScale;
        return point;
    }

    public static Vector3 Arm(Vector3 point, int armWidth)
    {
        float shoulder = Builder.ShoulderX(armWidth);
        float elbow = shoulder + Builder.ArmPivotRow - Builder.ElbowRow;
        float wrist = shoulder + Builder.ArmPivotRow - Builder.WristRow;
        float x = Mathf.Abs(point.x);
        float upper = Mathf.InverseLerp(shoulder, elbow, x);
        float cuff = Mathf.InverseLerp(wrist - 1.1f, wrist, x);
        float depth = Mathf.Lerp(Mathf.Lerp(.68f, .60f, upper), .49f, cuff);
        float thickness = Mathf.Lerp(Mathf.Lerp(.70f, .60f, upper), .43f, cuff);
        point.y = Builder.ShoulderY + (point.y - Builder.ShoulderY) * thickness;
        point.z *= depth;
        if (x > wrist) point.x = Mathf.Sign(point.x) * (wrist + (x - wrist) * .73f);
        return point;
    }
}
