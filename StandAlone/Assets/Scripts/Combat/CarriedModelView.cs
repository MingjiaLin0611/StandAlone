using UnityEngine;

namespace Nightfall
{
    // The imported static models share the calibrated weapon mount and wrist anchors.
    [DefaultExecutionOrder(60)]
    public sealed class CarriedModelView : EquipmentView
    {
        enum Motion { Idle, Holster, Draw, Reload, Strike }
        Motion motion;
        float elapsed, duration;
        Transform model, left, right;
        Pose leftRest, rightRest;
        bool twoHanded;
        public Transform Tip { get; private set; }
        public override bool Paused { get; set; }
        public override Vector3 SightPosition => new(0f, -.09f, .29f);
        public override float ReloadViewWeight => motion == Motion.Reload ? Mathf.Sin(Mathf.PI * Normalized) : 0f;
        float Normalized => duration > 0 ? Mathf.Clamp01(elapsed / duration) : 1f;

        public void Bind(GameObject asset, Transform mount, CarriedWeapon item)
        {
            twoHanded = item == CarriedWeapon.Akmn || item == CarriedWeapon.McxSpear;
            transform.SetParent(mount, false);
            model = Instantiate(asset, transform, false).transform;
            model.localPosition = new Vector3(0, -.015f, -.08f);
            left = mount.Find("Left wrist");
            right = mount.Find("Right wrist");
            leftRest = new Pose(left.localPosition, left.localRotation);
            rightRest = new Pose(right.localPosition, right.localRotation);
            Tip = new GameObject("Action point").transform;
            Tip.SetParent(model, false);
            float front = 0;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var bounds = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var corner = renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                    front = Mathf.Max(front, model.InverseTransformPoint(corner).z);
                }
            }
            Tip.localPosition = new Vector3(0, .06f, front);
        }

        float Begin(Motion next, float seconds)
        {
            motion = next;
            duration = seconds;
            elapsed = 0;
            Sample();
            return seconds;
        }
        public override float PlayHolster() => Begin(Motion.Holster, .21f);
        public override float PlayDraw() => Begin(Motion.Draw, .29f);
        public override float PlayFirstDraw() => Begin(Motion.Draw, .4f);
        public override float ReloadDuration(bool empty) => WeaponState.ReloadSeconds;
        public override void PlayReload(bool empty) => Begin(Motion.Reload, ReloadDuration(empty));
        public override void PlayShot(bool lastRound) { }
        public void Strike() => Begin(Motion.Strike, .32f);

        void LateUpdate()
        {
            if (!Paused) elapsed += Time.deltaTime;
            Sample();
        }
        void Sample()
        {
            float progress = Mathf.SmoothStep(0, 1, Normalized);
            float lower = motion == Motion.Holster ? progress : motion == Motion.Draw ? 1 - progress : 0;
            lower += ReloadViewWeight * .6f;
            float strike = motion == Motion.Strike ? Mathf.Sin(progress * Mathf.PI) : 0;
            transform.SetLocalPositionAndRotation(new Vector3(.02f * lower, -.26f * lower, .12f * strike),
                Quaternion.Euler(46 * lower, -25 * strike, -18 * lower));
            left.SetPositionAndRotation(transform.TransformPoint(twoHanded ? leftRest.position :
                new Vector3(-.11f, -.09f, -.04f)), transform.rotation * leftRest.rotation);
            right.SetPositionAndRotation(transform.TransformPoint(rightRest.position), transform.rotation * rightRest.rotation);
        }
    }
}
