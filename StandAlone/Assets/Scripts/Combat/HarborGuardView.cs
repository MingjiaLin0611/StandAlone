using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Nightfall
{
    // Sample the receiver and palm pins after locomotion and before CharacterGrip.
    [DefaultExecutionOrder(60)]
    public sealed class HarborGuardView : MonoBehaviour
    {
        public Transform mount, rearGrip, firingPalm, supportPalm;
        public GameObject receiver;
        public AnimationClip basePose, firePose;
        HarborGuard guard;
        NavMeshAgent agent;
        Animator animator;
        CharacterGrip grip;
        Transform shoulder;
        Quaternion carryRotation;
        float shotTime = float.PositiveInfinity;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int MoveX = Animator.StringToHash("MoveX");
        static readonly int MoveZ = Animator.StringToHash("MoveZ");

        void Awake()
        {
            guard = GetComponentInParent<HarborGuard>();
            agent = guard.GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            grip = GetComponent<CharacterGrip>();
            shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            carryRotation = mount.localRotation;
        }

        void OnEnable() => guard.ShotFired += PlayShot;
        void OnDisable() => guard.ShotFired -= PlayShot;
        void PlayShot() => shotTime = 0;

        internal Transform Equip(CarriedWeapon weapon)
        {
            if (weapon == CarriedWeapon.M4A1) return guard.muzzle;

            // The alternate models share the player's forward-facing, rear-grip origin.
            receiver.SetActive(false);
            var path = "Phase2Weapons/" + weapon;
            receiver = Instantiate(Resources.Load<GameObject>(path), mount, false);
            mount.name = weapon.ToString();
            rearGrip = mount;
            firingPalm = AddPalm("Firing palm", CarriedModelView.FiringPalm, CarriedModelView.FiringArm);
            supportPalm = AddPalm("Support palm", CarriedModelView.SupportPalm(weapon), CarriedModelView.SupportArm);
            foreach (var anim in receiver.GetComponentsInChildren<Animation>(true)) anim.enabled = false;
            foreach (var anim in receiver.GetComponentsInChildren<Animator>(true)) anim.enabled = false;
            basePose = null;
            firePose = Resources.LoadAll<AnimationClip>(path).SingleOrDefault(clip => clip.name == "shoot");
            return CarriedModelView.CreateActionPoint(mount, receiver);
        }

        Transform AddPalm(string label, Vector3 position, Quaternion rotation)
        {
            var palm = new GameObject(label).transform;
            palm.SetParent(mount, false);
            palm.SetLocalPositionAndRotation(position, rotation);
            return palm;
        }

        void Update()
        {
            bool paused = guard.scene.IsPaused;
            animator.speed = paused ? 0f : 1f;
            if (paused) return;
            var velocity = transform.InverseTransformDirection(agent.velocity);
            var direction = velocity.normalized;
            animator.SetFloat(Speed, velocity.magnitude, .10f, Time.deltaTime);
            if (velocity.sqrMagnitude > .001f)
            {
                animator.SetFloat(MoveX, direction.x, .08f, Time.deltaTime);
                animator.SetFloat(MoveZ, direction.z, .08f, Time.deltaTime);
            }
        }

        void LateUpdate()
        {
            if (guard.scene.IsPaused) return;
            if (basePose) basePose.SampleAnimation(receiver, 0);
            float clipLength = firePose ? firePose.length : 0f;
            if (firePose && !float.IsPositiveInfinity(shotTime))
                firePose.SampleAnimation(receiver, Mathf.Min(shotTime, clipLength));
            float recoil = 0;
            if (shotTime < Mathf.Max(clipLength, .20f))
            {
                recoil = shotTime < .032f ? Mathf.SmoothStep(0, 1, shotTime / .032f) :
                    1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.032f, .20f, shotTime));
                shotTime += Time.deltaTime;
            }
            else shotTime = float.PositiveInfinity;
            // Place the rear grip within reach before solving either arm.
            mount.localRotation = Quaternion.Euler(-1.25f * recoil, 0, 0) * carryRotation;
            var gripOffset = new Vector3(-.065f, -.155f, .17f - .032f * recoil);
            mount.position += shoulder.position + transform.TransformVector(gripOffset) - rearGrip.position;
            grip.SetBlockArmTrack(false, new Pose(supportPalm.position, supportPalm.rotation));
            grip.SetBlockArmTrack(true, new Pose(firingPalm.position, firingPalm.rotation));
        }
    }
}
