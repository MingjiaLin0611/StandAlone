using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nightfall
{
    [DefaultExecutionOrder(60)]
    public sealed class CarriedModelView : EquipmentView
    {
        struct BindPose
        {
            public Transform node;
            public Vector3 position, scale;
            public Quaternion rotation;

            public void Restore()
            {
                node.SetLocalPositionAndRotation(position, rotation);
                node.localScale = scale;
            }
        }

        // Retarget the source hand track while preserving the avatar's calibrated resting grip.
        struct HandTrack
        {
            readonly Transform node;
            readonly Vector3 point;
            readonly Quaternion rotation;
            public HandTrack(Transform node, Vector3 palm, Quaternion basis)
            {
                this.node = node;
                point = node.InverseTransformPoint(palm);
                rotation = Quaternion.Inverse(node.rotation) * basis;
            }
            public Pose Evaluate() => new Pose(node.TransformPoint(point), node.rotation * rotation);
        }

        Transform modelMount, left, right, leftContact, rightContact;
        GameObject model;
        CarriedWeapon item;
        CharacterPresentation actor;
        CharacterGrip grip;
        PlayerWeapon weapon;
        PlayerPerspective perspective;
        GcrVisualRecoil recoil;
        static readonly Vector3 RestMountPosition = new(0, -.0125f, -.079f);
        bool wasAiming;
        GcrMotionAudio motionAudio;
        Dictionary<string, AnimationClip> clips;
        BindPose[] bindPose;
        HandTrack leftTrack, rightTrack;
        AnimationClip clip;
        string emptyReload;
        int emptyCount;
        float elapsed;
        Vector3 supportPalm;
        internal static readonly Vector3 FiringPalm = new(.015f, -.035f, -.01f);
        internal static readonly Quaternion SupportArm = ArmRotation(new Vector3(-.37f, -.45f, -.81f));
        internal static readonly Quaternion FiringArm = ArmRotation(new Vector3(.23f, -.50f, -.84f));
        static Quaternion ArmRotation(Vector3 elbow) =>
            Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, elbow), elbow);

        internal static Vector3 SupportPalm(CarriedWeapon weapon) => weapon switch
        {
            CarriedWeapon.McxSpear => new Vector3(-.022f, .051f, .33f),
            CarriedWeapon.Akmn => new Vector3(-.018f, .027f, .30f),
            CarriedWeapon.Sidearm => new Vector3(-.033f, -.032f, .022f),
            _ => new Vector3(-.16f, -.10f, .04f)
        };

        internal static Transform CreateActionPoint(Transform origin, GameObject model)
        {
            var tip = new GameObject("Action point").transform;
            tip.SetParent(origin, false);
            float front = 0;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var bounds = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var corner = renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                    front = Mathf.Max(front, origin.InverseTransformPoint(corner).z);
                }
            }
            tip.localPosition = new Vector3(0, .06f, front);
            return tip;
        }

        public Transform Tip { get; private set; }
        public override bool Paused { get; set; }
        Vector3 sightPosition = new(0f, -.09f, .29f);
        public override Vector3 SightPosition => sightPosition;
        public override float ReloadViewWeight => 0;
        public override bool AnimatesShotPose => true;

        public override Vector3 UnrecoiledPoint(Vector3 renderedPoint) => recoil != null && recoil.Active
            ? transform.TransformPoint(RestMountPosition + modelMount.InverseTransformPoint(renderedPoint))
            : renderedPoint;

        public void Bind(GameObject asset, Transform mount, CarriedWeapon item, CharacterPresentation presentation)
        {
            this.item = item;
            actor = presentation;
            transform.SetParent(mount, false);
            modelMount = new GameObject("Model grip origin").transform;
            modelMount.SetParent(transform, false);
            modelMount.localPosition = RestMountPosition;
            model = Instantiate(asset, modelMount, false);
            if (item == CarriedWeapon.Sidearm)
            {
                // The static pistol mesh has no sight node. Its front blade tip is in model space.
                var blade = model.transform.TransformPoint(new Vector3(0, .1055f, .177f));
                sightPosition = CentreSight(transform.InverseTransformPoint(blade), sightPosition.z);
            }
            left = mount.Find("Left wrist");
            right = mount.Find("Right wrist");
            leftContact = left.Find("Palm contact");
            rightContact = right.Find("Palm contact");
            supportPalm = SupportPalm(item);
            Tip = CreateActionPoint(modelMount, model);
            if (item != CarriedWeapon.McxSpear && item != CarriedWeapon.Akmn) return;

            // Sampling is explicit so the gameplay clock, hand solve and sound timeline stay ordered.
            foreach (var animation in model.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            clips = Resources.LoadAll<AnimationClip>("Phase2Weapons/" + item).ToDictionary(c => c.name);
            var nodes = model.GetComponentsInChildren<Transform>(true);
            var scopeSocket = nodes.FirstOrDefault(n => n.name == "SCOPE");
            var opticSight = scopeSocket ? scopeSocket.GetComponentsInChildren<Transform>()
                .FirstOrDefault(n => n.name == "SIGHT_POSE") : null;
            var sight = opticSight ? opticSight : nodes.First(n => n.name == "SIGHT_POSE" &&
                (!scopeSocket || !n.IsChildOf(scopeSocket)));
            sightPosition = CentreSight(transform.InverseTransformPoint(sight.position), sightPosition.z);
            bindPose = nodes.Select(n => new BindPose {node = n, position = n.localPosition,
                rotation = n.localRotation, scale = n.localScale}).ToArray();
            leftTrack = new HandTrack(nodes.First(n => n.name == "L_MALE"), modelMount.TransformPoint(supportPalm), modelMount.rotation);
            rightTrack = new HandTrack(nodes.First(n => n.name == "R_MALE"), modelMount.TransformPoint(FiringPalm), modelMount.rotation);
            motionAudio = gameObject.AddComponent<GcrMotionAudio>();
            motionAudio.Bind(item);
            weapon = presentation.GetComponent<PlayerWeapon>();
            perspective = presentation.GetComponent<PlayerPerspective>();
            recoil = new GcrVisualRecoil(item, 60f / WeaponHandling.For(item).Rpm);
        }

        void RestorePose()
        {
            if (bindPose != null)
                foreach (var pose in bindPose) pose.Restore();
        }

        float Play(string name)
        {
            if (clips == null) return 0;
            RestorePose();
            clip = clips[name];
            elapsed = 0;
            motionAudio.Begin(name);
            clip.SampleAnimation(model, 0);
            return clip.length;
        }

        void ClearRecoil()
        {
            if (recoil == null || !recoil.Active) return;
            recoil.Reset();
            modelMount.SetLocalPositionAndRotation(RestMountPosition, Quaternion.identity);
        }

        void OnDisable() => ClearRecoil();

        float PlayHandling(string name)
        {
            ClearRecoil();
            return Play(name);
        }

        public override float PlayHolster() => PlayHandling("holster");
        public override float PlayDraw() => PlayHandling("draw");
        public override float PlayFirstDraw() => PlayDraw();
        public override void FinishDraw()
        {
            clip = null;
            RestorePose();
        }

        public override float ReloadDuration(bool empty)
        {
            if (clips == null) return item == CarriedWeapon.Sidearm ? WeaponHandling.For(item).ReloadDuration(empty) : 0;
            emptyReload = "mag_reload_empty";
            if (empty && item == CarriedWeapon.McxSpear && emptyCount++ % 2 == 1)
                emptyReload = "mag_reload_charge";
            return clips[empty ? emptyReload : "mag_reload"].length;
        }

        public override void PlayReload(bool empty) => PlayHandling(empty ? emptyReload ?? "mag_reload_empty" : "mag_reload");
        public override void PlayShot(bool lastRound)
        {
            Play(lastRound ? "shoot_last" : "shoot");
            if (recoil != null && !(perspective && perspective.IsThirdPerson))
                recoil.Fire(weapon && weapon.IsAiming);
        }
        public void Strike() { }

        void LateUpdate()
        {
            if (motionAudio)
            {
                motionAudio.SetPaused(Paused);
                bool aiming = weapon && weapon.IsAiming;
                if (!Paused && aiming && !wasAiming && !clip) Play("aim");
                wasAiming = aiming;
            }
            if (clip && !Paused)
            {
                elapsed = Mathf.Min(elapsed + Time.deltaTime, clip.length);
                clip.SampleAnimation(model, elapsed);
                motionAudio.Sample(elapsed);
                if (elapsed >= clip.length && clip.name != "holster") FinishDraw();
            }
            if (recoil != null && recoil.Active)
            {
                if (perspective && perspective.IsThirdPerson) ClearRecoil();
                else if (!Paused)
                {
                    var pose = recoil.Advance(Time.deltaTime, weapon && weapon.IsAiming);
                    modelMount.SetLocalPositionAndRotation(RestMountPosition + pose.position, pose.rotation);
                }
            }
            if (!grip && actor && actor.Animator) grip = actor.Animator.GetComponent<CharacterGrip>();
            var leftPose = clip ? leftTrack.Evaluate() : new Pose(modelMount.TransformPoint(supportPalm), modelMount.rotation);
            var rightPose = clip ? rightTrack.Evaluate() : new Pose(modelMount.TransformPoint(FiringPalm), modelMount.rotation);
            SetPalm(false, left, leftContact, leftPose, SupportArm);
            SetPalm(true, right, rightContact, rightPose, FiringArm);
        }

        void SetPalm(bool firingHand, Transform wrist, Transform contact, Pose palm, Quaternion blockRotation)
        {
            wrist.rotation = palm.rotation;
            wrist.position = palm.position - wrist.TransformVector(contact.localPosition);
            if (grip) grip.SetBlockArmTrack(firingHand, new Pose(palm.position, palm.rotation * blockRotation));
        }
    }
}
