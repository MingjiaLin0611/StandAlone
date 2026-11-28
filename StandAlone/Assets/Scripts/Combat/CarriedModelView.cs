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
        Transform modelMount, left, right, leftContact, rightContact;
        CharacterPresentation actor;
        CharacterGrip grip;
        Vector3 supportPalm, firingPalm;
        static readonly Quaternion SupportArm = ArmRotation(new Vector3(-.37f, -.45f, -.81f));
        static readonly Quaternion FiringArm = ArmRotation(new Vector3(.23f, -.50f, -.84f));

        // The block avatar's palm frame has local +Y pointing from the palm toward the elbow.
        static Quaternion ArmRotation(Vector3 elbow)
            => Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, elbow), elbow);
        public Transform Tip { get; private set; }
        public override bool Paused { get; set; }
        public override Vector3 SightPosition => new(0f, -.09f, .29f);
        public override float ReloadViewWeight => motion == Motion.Reload ? Mathf.Sin(Mathf.PI * Normalized) : 0f;
        float Normalized => duration > 0 ? Mathf.Clamp01(elapsed / duration) : 1f;

        public void Bind(GameObject asset, Transform mount, CarriedWeapon item, CharacterPresentation presentation)
        {
            actor = presentation;
            transform.SetParent(mount, false);
            modelMount = new GameObject("Model grip origin").transform;
            modelMount.SetParent(transform, false);
            modelMount.localPosition = new Vector3(0, -.0125f, -.079f);
            Instantiate(asset, modelMount, false);
            left = mount.Find("Left wrist");
            right = mount.Find("Right wrist");
            leftContact = left.Find("Palm contact");
            rightContact = right.Find("Palm contact");

            // Socket locations are in imported model metres, relative to its grip origin.
            firingPalm = new Vector3(.015f, -.035f, -.01f);
            switch (item)
            {
                case CarriedWeapon.McxSpear: supportPalm = new Vector3(-.022f, .051f, .33f); break;
                case CarriedWeapon.Akmn: supportPalm = new Vector3(-.018f, .027f, .30f); break;
                case CarriedWeapon.Sidearm: supportPalm = new Vector3(-.033f, -.032f, .022f); break;
                default: supportPalm = new Vector3(-.16f, -.10f, .04f); break;
            }
            Tip = new GameObject("Action point").transform;
            Tip.SetParent(modelMount, false);
            float front = 0;
            foreach (var renderer in modelMount.GetComponentsInChildren<Renderer>())
            {
                var bounds = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var corner = renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                    front = Mathf.Max(front, modelMount.InverseTransformPoint(corner).z);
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
        public override void FinishDraw() => Begin(Motion.Idle, 0f);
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
            if (!grip && actor && actor.Animator) grip = actor.Animator.GetComponent<CharacterGrip>();
            SetPalm(false, left, leftContact, supportPalm, SupportArm);
            SetPalm(true, right, rightContact, firingPalm, FiringArm);
        }

        void SetPalm(bool firingHand, Transform wrist, Transform contact, Vector3 point, Quaternion blockRotation)
        {
            Vector3 palm = modelMount.TransformPoint(point);
            var rotation = modelMount.rotation;
            wrist.rotation = rotation;
            // Detailed avatars solve to the shared wrist's knuckle contact.
            wrist.position = palm - wrist.TransformVector(contact.localPosition);
            if (grip) grip.SetBlockArmTrack(firingHand, new Pose(palm, rotation * blockRotation));
        }
    }
}
