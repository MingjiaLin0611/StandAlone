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
        FootstepTrack steps;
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
            steps = new FootstepTrack(gameObject, true);
            grip = GetComponent<CharacterGrip>();
            shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            carryRotation = mount.localRotation;
        }

        void OnEnable() => guard.ShotFired += PlayShot;
        void OnDisable() => guard.ShotFired -= PlayShot;
        void PlayShot() => shotTime = 0;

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
            steps.Sample(animator.GetCurrentAnimatorStateInfo(0),
                !guard.scene.IsPaused && agent.enabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > .04f, false, .3f);
            if (guard.scene.IsPaused) return;
            basePose.SampleAnimation(receiver, 0);
            float recoil = 0;
            if (shotTime < Mathf.Max(firePose.length, .20f))
            {
                if (shotTime < firePose.length) firePose.SampleAnimation(receiver, shotTime);
                recoil = shotTime < .032f ? Mathf.SmoothStep(0, 1, shotTime / .032f) :
                    1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.032f, .20f, shotTime));
                shotTime += Time.deltaTime;
            }
            // Use the same authored palm tracks as the player's third-person M4.
            // Place the rear grip within reach before solving either arm.
            mount.localRotation = Quaternion.Euler(-1.25f * recoil, 0, 0) * carryRotation;
            var gripOffset = new Vector3(-.065f, -.155f, .17f - .032f * recoil);
            mount.position += shoulder.position + transform.TransformVector(gripOffset) - rearGrip.position;
            grip.SetBlockArmTrack(false, new Pose(supportPalm.position, supportPalm.rotation));
            grip.SetBlockArmTrack(true, new Pose(firingPalm.position, firingPalm.rotation));
        }
    }
}
