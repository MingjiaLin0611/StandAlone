using UnityEngine;

namespace Nightfall
{
    // A single centre-screen destination drives both the tracer and the surface mark.
    internal readonly struct ShotPath
    {
        const float Range = 100f;
        const float ContactTolerance = .002f;

        public readonly Vector3 point;
        public readonly RaycastHit hit;
        public readonly bool blocked;

        ShotPath(Vector3 point, RaycastHit hit, bool blocked)
        {
            this.point = point;
            this.hit = hit;
            this.blocked = blocked;
        }

        public static ShotPath Resolve(Camera camera, Transform eye, Vector3 muzzle)
        {
            var screenRay = camera.ViewportPointToRay(new Vector3(.5f, .5f));
            // Perspective rays converge at the camera. Start there to include geometry inside the near clip.
            var ray = new Ray(camera.transform.position, screenRay.direction);
            bool hasTarget = Physics.Raycast(ray, out var hit, Range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var point = hasTarget ? hit.point : ray.GetPoint(Range);
            bool blocked = Vector3.Dot(point - eye.position, eye.forward) <= 0f ||
                Obstructed(eye.position, muzzle, hit) || Obstructed(muzzle, point, hit);
            return new ShotPath(point, hit, blocked);
        }

        static bool Obstructed(Vector3 start, Vector3 end, RaycastHit target)
        {
            var path = end - start;
            float length = path.magnitude;
            if (length <= ContactTolerance || !Physics.Raycast(start, path / length, out var obstacle,
                length - ContactTolerance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;

            // If the view model clips the near wall under the reticle, the shot can still mark its front face.
            return obstacle.collider != target.collider || Vector3.Dot(obstacle.normal, target.normal) < .998f ||
                Mathf.Abs(Vector3.Dot(obstacle.point - target.point, target.normal)) > ContactTolerance;
        }
    }
}
