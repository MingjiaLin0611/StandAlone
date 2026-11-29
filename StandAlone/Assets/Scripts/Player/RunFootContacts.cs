using UnityEngine;

namespace Nightfall
{
    // Baked contact landmarks are rigidly weighted vertices of the actual shoe mesh.
    // Retargeting can give two avatars quite different travel on the same humanoid clip.
    public sealed class RunFootContacts : MonoBehaviour
    {
        [System.Serializable]
        public struct Shoe
        {
            public Transform bone;
            public Vector3 localPoint;
            public Vector3 landing;
            public Vector3 WorldPoint => bone.TransformPoint(localPoint);
        }

        [System.Serializable]
        public struct Stride
        {
            public Vector3 leftLanding, rightLanding;
            public float distance;
        }

        // Clockwise from forward, sampled on the actual retargeted directional blend tree.
        public Stride[] directions;
        public Stride ForDirection(Vector3 direction)
        {
            if (directions == null || directions.Length != 8)
                return new Stride { leftLanding = left.landing, rightLanding = right.landing, distance = cycleDistance };
            float sector = Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) / (Mathf.PI * .25f), 8);
            int index = Mathf.FloorToInt(sector) % 8;
            var a = directions[index];
            var b = directions[(index + 1) % 8];
            float blend = sector - Mathf.Floor(sector);
            return new Stride { leftLanding = Vector3.Lerp(a.leftLanding, b.leftLanding, blend),
                rightLanding = Vector3.Lerp(a.rightLanding, b.rightLanding, blend), distance = Mathf.Lerp(a.distance, b.distance, blend) };
        }

        public Shoe left, right;
        public float cycleDistance;
        public const float ClipPeriod = .60f;
        public const float SupportEnd = .26f;

        public Vector3 GroundOffset(float phase, Transform travelFrame, Vector3 direction, Stride stride, float strength)
        {
            if (strength <= 0 || cycleDistance <= 0) return Vector3.zero;
            // Either foot takes over in the middle of flight. Approach the next
            // contact smoothly and release after the end of the authored stance.
            phase = Mathf.Repeat(phase + .10f, 1);
            var shoe = phase < .5f ? left : right;
            if (!shoe.bone) return Vector3.zero;
            float p = Mathf.Repeat(phase, .5f) - .10f;
            float weight = p < 0 ? Mathf.InverseLerp(-.10f, 0, p) : Mathf.InverseLerp(.40f, SupportEnd, p);
            var landing = phase < .5f ? stride.leftLanding : stride.rightLanding;
            var target = travelFrame.TransformPoint(landing - direction * (stride.distance * p));
            if (!Physics.Raycast(target + Vector3.up * .45f, Vector3.down, out var hit, .85f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return Vector3.zero;
            target.y = hit.point.y;
            return (target - shoe.WorldPoint) * (strength * Mathf.SmoothStep(0, 1, weight));
        }
    }
}