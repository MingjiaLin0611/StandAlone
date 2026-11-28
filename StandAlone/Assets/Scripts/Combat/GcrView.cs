using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nightfall
{
    [DefaultExecutionOrder(60)]
    public sealed class GcrView : EquipmentView
    {
        [Serializable] public class Cue { public string motion, sound; public float time; }
        [Serializable] public class ArmTransition
        {
            public string motion;
            public float enter, release, finish;

            public float Weight(float time) => Mathf.InverseLerp(0, enter, time) *
                (1 - Mathf.InverseLerp(release, finish, time));
        }
        [Serializable] public class CueList
        {
            public Cue[] events;
            public ArmTransition[] armTransitions;
        }
        public GameObject receiver;
        public AnimationClip[] clips;
        public AudioClip[] sounds;
        public TextAsset timing;
        public Transform magazine, support, rightGrip, magSocket, barrelSocket, cameraBone;
        public Transform leftWrist, rightWrist;
        public PlayerWeapon gun;
        public string Motion { get; private set; }
        public float Elapsed { get; private set; }
        public int SoundsPlayed { get; private set; }
        public override bool Paused { get; set; }
        public bool ChargingVariant { get; private set; }
        int emptyCount;
        AudioSource audioOut;
        Dictionary<string, AnimationClip> library;
        Dictionary<string, AudioClip> audioLibrary;
        Cue[] cues;
        Dictionary<string, ArmTransition> armTransitions;
        const float RecoilPeakTime = .032f;
        const float RecoilDuration = .20f;
        readonly System.Random recoilRandom = new();
        Pose recoilFrom, recoilPeak;
        Vector3 returnArc, sightPivot;
        float recoilRemaining, recoilStart;
        Pose receiverRest;
        Transform bolt, chamberRound;
        Vector3 boltRest, chamberScale;
        Quaternion releaseRest;
        float previous;
        bool aiming;
        Transform rearSocket, leftContact, boltRelease, charge;
        static readonly Vector3 MagazineContact = new Vector3(.13f, -.53f, .06f);
        static readonly Vector3 MagazineEdge = new Vector3(.305f, -.52f, -.425f);
        static readonly Quaternion MagazinePalm = Quaternion.LookRotation(
            new Vector3(-.360f, .24f, -.902f), new Vector3(-.930f, -.02f, .370f));
        CharacterGrip handRig;
        bool usesBlockArms;
        SourceArmTrack blockLeftTrack, blockRightTrack;
        Quaternion leftAngle,rightAngle;

        // Rotate the avatar's calibrated carry pose around the source animation pivot.
        // The source nodes are rigid-arm frames, so their origins are not humanoid wrists.
        readonly struct SourceArmTrack
        {
            readonly Transform carry, action;
            readonly Vector3 restPoint;
            readonly Quaternion restRotation;

            public SourceArmTrack(Transform carry, Transform action, Vector3 wristPosition, Quaternion wristRotation)
            {
                this.carry = carry;
                this.action = action;
                restPoint = carry.InverseTransformPoint(wristPosition);
                restRotation = Quaternion.Inverse(carry.rotation) * wristRotation;
            }

            public Pose Apply(Transform wrist, float weight)
            {
                var center = Vector3.Lerp(carry.position, action.position, weight);
                var rotation = Quaternion.Lerp(carry.rotation, action.rotation, weight);
                var scale = Vector3.Lerp(carry.lossyScale, action.lossyScale, weight);
                wrist.SetPositionAndRotation(center + rotation * Vector3.Scale(restPoint, scale), rotation * restRotation);
                return new Pose(center, rotation);
            }
        }
        Quaternion supportWristOffset;
        Transform frontAnchor;
        CharacterPresentation presentation;
        (Transform t,Vector3 p,Quaternion r,Vector3 s)[] rest;
        Transform[] cartridges;
        void Awake()
        {
            // The imported flash socket points along the model's negative Z axis.
            gun.muzzle.rotation = Quaternion.LookRotation(gun.muzzle.position - barrelSocket.position, gun.weaponRoot.up);
            presentation = GetComponent<CharacterPresentation>();
            library=clips.ToDictionary(c=>c.name);
            audioLibrary=sounds.ToDictionary(c=>c.name);
            var animationEvents = JsonUtility.FromJson<CueList>(timing.text);
            cues = animationEvents.events;
            armTransitions = animationEvents.armTransitions.ToDictionary(t => t.motion);
            audioOut=gameObject.AddComponent<AudioSource>();
            audioOut.volume=.45f * PlayerWeapon.WeaponVolumeScale;
            // Clip changes reset imported parts. The receiver itself belongs to the recoil animation.
            rest=receiver.GetComponentsInChildren<Transform>(true)
                .Where(t => t != receiver.transform)
                .Select(t=>(t,t.localPosition,t.localRotation,t.localScale)).ToArray();
            cartridges=magazine.GetComponentsInChildren<Transform>().Where(t=>new[]{"ammo1","ammo2","ammo3","ammo4"}.Contains(t.name)).OrderBy(t=>t.name).ToArray();
            frontAnchor=new GameObject("Support hand rest").transform;
            frontAnchor.SetParent(barrelSocket,false);
            frontAnchor.position=leftWrist.position+gun.weaponRoot.TransformVector(new Vector3(-.004f,-.036f,-.044f));
            frontAnchor.rotation=leftWrist.rotation;
            rearSocket = receiver.GetComponentsInChildren<Transform>(true).Single(t => t.name == "REAR_GRIP");
            boltRelease = receiver.GetComponentsInChildren<Transform>(true).Single(t => t.name == "bolt_release");
            charge = receiver.GetComponentsInChildren<Transform>(true).Single(t => t.name == "charge");
            bolt = rest.Single(node => node.t.name == "bolt").t;
            chamberRound = rest.Single(node => node.t.name == "ammo").t;
            receiverRest = new Pose(receiver.transform.localPosition, receiver.transform.localRotation);
            boltRest = bolt.localPosition;
            chamberScale = chamberRound.localScale;
            releaseRest = boltRelease.localRotation;
            leftContact = leftWrist.Find("Palm contact");
            leftAngle = Quaternion.Inverse(magSocket.rotation) * leftWrist.rotation;
            supportWristOffset = Quaternion.Inverse(support.rotation) * leftWrist.rotation;
            rightAngle = Quaternion.Inverse(rearSocket.rotation) * rightWrist.rotation;
            // The original Classic arm renderer blends the handguard's carry matrix into the
            // receiver's animated matrix. Each MALE node sits at the palm end of a rigid arm.
            var front = barrelSocket.GetComponentsInChildren<Transform>(true).First(t => t.name == "L_MALE");
            var leftAction = support.Find("L_MALE");
            var rightAction = rightGrip.Find("R_MALE");
            blockLeftTrack = new SourceArmTrack(front, leftAction, frontAnchor.position, frontAnchor.rotation);
            blockRightTrack = new SourceArmTrack(rightAction, rightAction, RearWristPosition(), rightWrist.rotation);
            var scope = rest.Single(node => node.t.name == "SCOPE").t;
            var rearSight = scope.GetComponentsInChildren<Transform>(true).Single(t => t.name == "SIGHT_POSE");
            sightPivot = receiver.transform.parent.InverseTransformPoint(rearSight.position) - receiverRest.position;
            sightPosition = CentreSight(gun.weaponRoot.InverseTransformPoint(rearSight.position), .34f);
            Play("base");
        }
        public override float PlayHolster()
        {
            Play("holster");
            return Duration;
        }
        public override float PlayDraw()
        {
            Play("draw");
            return Duration;
        }
        // This source rig supplies one authored draw clip for both entrances.
        public override float PlayFirstDraw() => PlayDraw();

        public override void FinishDraw()
        {
            if (Motion == "draw") Play("base");
        }

        public void SetEquipped(bool equipped)
        {
            enabled = equipped;
            receiver.SetActive(equipped);
            if (equipped) return;
            recoilRemaining = 0;
            receiver.transform.SetLocalPositionAndRotation(receiverRest.position, receiverRest.rotation);
            audioOut.Stop();
            if (handRig) handRig.magazineGrip = 0;
        }
        public override float ReloadDuration(bool empty)
        {
            ChargingVariant=empty && (emptyCount++ % 2)==1;
            return library[ReloadName(empty)].length;
        }
        public string ReloadName(bool empty) => !empty?"mag_reload":ChargingVariant?"mag_reload_charge":"mag_reload_empty";
        public void Play(string name)
        {
            foreach(var item in rest)
                item.t.SetLocalPositionAndRotation(item.p,item.r);
            foreach(var item in rest) item.t.localScale=item.s;
            Motion=name; Elapsed=0; previous=-1; SoundsPlayed=0;
        }
        public float Duration => library[Motion].length;
        float SampleTime => Mathf.Min(Elapsed + (Paused ? 0 : Time.deltaTime), Duration);

        Vector3 sightPosition;
        public override Vector3 SightPosition => sightPosition;
        public override bool AnimatesShotPose => true;
        public override Vector3 UnrecoiledPoint(Vector3 renderedPoint)
        {
            if (recoilRemaining <= 0f) return renderedPoint;
            var model = receiver.transform;
            var mount = model.parent;
            var relative = mount.InverseTransformPoint(renderedPoint) - model.localPosition;
            var undoRotation = receiverRest.rotation * Quaternion.Inverse(model.localRotation);
            return mount.TransformPoint(receiverRest.position + undoRotation * relative);
        }

        public override void PlayShot(bool lastRound)
        {
            // Start from the rendered pose so a new direction never snaps a returning stroke.
            var model = receiver.transform;
            recoilFrom = new Pose(model.localPosition - receiverRest.position,
                model.localRotation * Quaternion.Inverse(receiverRest.rotation));
            bool ads = gun.IsAiming;
            float lateral = Sample(-1f, 1f);
            var shift = new Vector3(lateral * (ads ? .0007f : .014f),
                ads ? Sample(-.00045f, .00045f) : Sample(-.003f, .005f),
                ads ? Sample(-.020f, -.012f) : Sample(-.040f, -.025f));
            var turn = Quaternion.Euler(ads ? Sample(-.32f, -.16f) : Sample(-1.65f, -.85f),
                lateral * (ads ? .20f : .95f), Sample(-1f, 1f) * (ads ? .45f : 1.6f));
            // Rotate around the aperture of the fitted carry handle when looking through it.
            // Its depth can change while its opening stays close to the center ray.
            if (ads) shift += sightPivot - turn * sightPivot;
            recoilPeak = new Pose(shift, turn);
            returnArc = new Vector3(Sample(-1f, 1f), Sample(-.55f, .55f), 0f) * (ads ? .00032f : .004f);
            recoilStart = ShotViewWeight;
            recoilRemaining = RecoilDuration;
            Play(lastRound ? "shoot_last" : "shoot");
        }
        float Sample(float low, float high) => Mathf.Lerp(low, high, (float)recoilRandom.NextDouble());

        public override void PlayReload(bool empty) => Play(ReloadName(empty));

        public override float ShotViewWeight
        {
            get
            {
                float time = RecoilDuration - recoilRemaining;
                return time < RecoilPeakTime
                    ? Mathf.SmoothStep(recoilStart, 1f, time / RecoilPeakTime)
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RecoilPeakTime, RecoilDuration, time));
            }
        }

        public override float ReloadViewWeight
        {
            get
            {
                if (Motion == null || !Motion.StartsWith("mag_reload", StringComparison.Ordinal)) return 0;
                // The last 0.6 s of each authored clip already returns the rifle to rest.
                // Reframe with that motion so the first idle frame has no recovery left.
                float time = SampleTime;
                return Mathf.SmoothStep(0, 1, time / .32f) *
                       Mathf.SmoothStep(0, 1, (Duration - time) / .6f);
            }
        }

        void LateUpdate()
        {
            SampleMotion();
            ApplyCameraTrack();
            ApplyRecoil();
            bool inReloadClip = Motion.StartsWith("mag_reload", StringComparison.Ordinal) && Elapsed < Duration;
            ApplyHandPose(inReloadClip);
            UpdateVisibleCartridges(inReloadClip);
        }

        void SampleMotion()
        {
            if (!Paused && gun.IsAiming && !aiming && !gun.State.IsReloading &&
                Motion != "shoot" && Motion != "shoot_last") Play("aim");
            aiming = gun.IsAiming;
            var clip = library[Motion];
            Elapsed = SampleTime;
            foreach (var cue in cues)
            {
                if (cue.motion != Motion || cue.time <= previous || cue.time > Elapsed) continue;
                audioOut.PlayOneShot(audioLibrary[cue.sound]);
                SoundsPlayed++;
            }
            previous = Elapsed;

            bool holdLastFrame = Motion == "base" || Motion == "holster";
            if (Elapsed >= clip.length && !holdLastFrame)
            {
                // Sample the idle pose in the same frame that the clip finishes.
                Play("base");
                clip = library[Motion];
            }
            if (Motion != "base") library["base"].SampleAnimation(receiver, 0);
            clip.SampleAnimation(receiver, Elapsed);
            if (Motion == "shoot_last")
            {
                // The imported last-round clip holds these two parts at its 40 ms key.
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, clip.length, Elapsed));
                bolt.localPosition = Vector3.Lerp(bolt.localPosition, boltRest, settle);
                boltRelease.localRotation = Quaternion.Slerp(boltRelease.localRotation, releaseRest, settle);
            }
        }

        void ApplyRecoil()
        {
            if (recoilRemaining <= 0f) return;
            if (!Paused) recoilRemaining = Mathf.Max(0f, recoilRemaining - Time.deltaTime);
            float time = RecoilDuration - recoilRemaining;
            bool returning = time >= RecoilPeakTime;
            var from = returning ? recoilPeak : recoilFrom;
            var to = returning ? Pose.identity : recoilPeak;
            float t = Mathf.SmoothStep(0f, 1f, returning
                ? Mathf.InverseLerp(RecoilPeakTime, RecoilDuration, time) : time / RecoilPeakTime);
            var shift = Vector3.Lerp(from.position, to.position, t);
            if (returning) shift += returnArc * (4f * t * (1f - t));
            var turn = Quaternion.Slerp(from.rotation, to.rotation, t);
            receiver.transform.SetLocalPositionAndRotation(receiverRest.position + shift, turn * receiverRest.rotation);
        }

        void ApplyCameraTrack()
        {
            // The lean controller writes the camera's base rotation each Update.
            if (Paused || !gun.motor.view.enabled) return;
            var mountRotation = receiver.transform.parent.rotation * receiverRest.rotation;
            var basis = presentation ? presentation.GameplayRotation(mountRotation) : mountRotation;
            var delta = basis * cameraBone.localRotation * Quaternion.Inverse(basis);
            gun.motor.view.transform.rotation = delta * gun.motor.view.transform.rotation;
        }

        Vector3 RearWristPosition() => rearSocket.TransformPoint(new Vector3(-.16f, -.276f, .953f));

        void ApplyBlockHands(bool reload)
        {
            // The displayed first-person arms use the original palm pivots directly.
            // The humanoid body also receives wrist targets calibrated to its own proportions.
            float blend = reload ? armTransitions[Motion].Weight(Elapsed) : 0f;
            var left = blockLeftTrack.Apply(leftWrist, blend);
            var right = blockRightTrack.Apply(rightWrist, 1f);
            handRig.SetBlockArmTrack(false, left);
            handRig.SetBlockArmTrack(true, right);
        }

        void ApplyHandPose(bool reload)
        {
            if (!handRig && presentation && presentation.Animator)
            {
                handRig = presentation.Animator.GetComponent<CharacterGrip>();
                usesBlockArms = presentation.Animator.GetComponent<BlockCharacterRig>();
            }
            if (handRig && usesBlockArms)
            {
                ApplyBlockHands(reload);
                return;
            }

            float blend=0;
            if(reload)
            {
                float release=Motion=="mag_reload"?2.2f:Motion=="mag_reload_empty"?3.25f:3.3f;
                float finish=Motion=="mag_reload"?2.5f:Motion=="mag_reload_empty"?3.65f:3.61f;
                blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(Elapsed/.37f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(release,finish,Elapsed)));
            }
            // Keep the palm on the magazine shell throughout the animated extraction and insertion.
            Quaternion magRotation = magSocket.rotation * leftAngle;
            Quaternion contactRotation = magRotation;
            bool firstPerson = gun.motor.view.enabled;
            var workingContact = magSocket.TransformPoint(firstPerson ? MagazineEdge : MagazineContact);
            float onMagazine = firstPerson ? blend : 0;
            float transfer = 0;
            if (reload && Motion != "mag_reload")
            {
                bool charging = Motion == "mag_reload_charge";
                transfer = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.13f, charging ? 2.73f : 2.98f, Elapsed));
                var control = charging ? charge.TransformPoint(new Vector3(.20f, .20f, .98f))
                    : boltRelease.TransformPoint(new Vector3(.03f, .08f, 0));
                workingContact = Vector3.Lerp(workingContact, control, transfer);
                onMagazine *= 1 - transfer;
                // The imported left-hand track turns independently once it releases the magazine.
                if (firstPerson)
                    contactRotation = Quaternion.Slerp(magRotation, support.rotation * supportWristOffset, transfer);
            }
            if (handRig)
            {
                handRig.magazinePalm = magSocket.rotation * MagazinePalm;
                handRig.magazineFrame = magSocket.rotation;
                handRig.magazineGrip = Mathf.SmoothStep(0, 1, Mathf.Clamp01(onMagazine / .7f));
            }
            if (reload && presentation)
                workingContact += presentation.KeepMagazineWithinReach(workingContact, blend);
            Vector3 magWrist = workingContact - contactRotation * Vector3.Scale(leftContact.localPosition, leftWrist.lossyScale);
            var wristPosition = Vector3.Lerp(frontAnchor.position, magWrist, blend);
            var wristRotation = Quaternion.Slerp(frontAnchor.rotation, contactRotation, blend);
            if (firstPerson && reload)
            {
                // Approach and leave around the outside edge. Each arc ends at the animated contact.
                float arc = 4f * (blend * (1 - blend) + transfer * (1 - transfer));
                // While fingers straddle the two sides, slide off the narrow edge first.
                wristPosition += arc * (magSocket.right * (.16f * Mathf.Clamp01((1 - onMagazine) / .25f)) -
                    magSocket.forward * (.13f * onMagazine));
                // Align both sides of the grasp outside the lip, then slide straight onto it.
                float aligned = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.6f, .86f, onMagazine));
                var edgeWrist = magSocket.TransformPoint(MagazineEdge) -
                    magRotation * Vector3.Scale(leftContact.localPosition, leftWrist.lossyScale);
                wristPosition = Vector3.Lerp(wristPosition, edgeWrist -
                    magSocket.forward * (.35f * (1 - onMagazine)), aligned);
                wristRotation = Quaternion.Slerp(wristRotation, magRotation, aligned);
            }
            leftWrist.SetPositionAndRotation(wristPosition, wristRotation);
            // Imported model units, in the moving pistol grip's local frame.
            rightWrist.SetPositionAndRotation(RearWristPosition(),
                rearSocket.rotation * rightAngle);
        }

        void UpdateVisibleCartridges(bool reload)
        {
            if (!reload && gun.State.Rounds == 0) chamberRound.localScale = Vector3.zero;
            else if (Motion == "base") chamberRound.localScale = chamberScale;
            int visible = reload && Elapsed >= .9091f ? 4 : Math.Min(4, gun.State.Rounds);
            for (int i = 0; i < cartridges.Length; i++)
                cartridges[i].localScale = i < visible ? Vector3.one : Vector3.zero;
        }
    }
}

