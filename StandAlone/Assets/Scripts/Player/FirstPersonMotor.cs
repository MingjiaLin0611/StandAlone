using UnityEngine;
using UnityEngine.InputSystem;

namespace Nightfall
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonMotor : MonoBehaviour
    {
        public Camera view;
        public bool InputEnabled { get; private set; }
        public float CurrentSpeed { get; private set; } = 3.5f;
        public Vector3 LocalVelocity { get; private set; }
        public bool Crouched { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsJumping { get; private set; }
        internal bool IsGrounded => controller.isGrounded;
        public bool Quiet { get; private set; }
        public float EyeDrop => standingHeight - controller.height;
        const float PitchLimit = 80f;
        readonly AimRecoil recoil = new();
        public float Pitch => Mathf.Clamp(pitch - recoil.Offset.y, -PitchLimit, PitchLimit);
        public float AimYaw => recoil.Offset.x;
        internal Quaternion ViewRotation(float roll = 0f) => Quaternion.Euler(Pitch, AimYaw, roll);

        // Queue after the current shot samples the screen centre. The next update moves
        // the camera, so the player sees the new aim before another shot can use it.
        public void AddShotRecoil(bool aiming, float scale = 1f) => recoil.AddShot(aiming, PitchLimit + pitch, scale);

        const float Gravity = 20f;
        bool sprintSuppressed;
        float pitch, verticalSpeed, standingHeight;
        PlayerPerspective perspective;
        PlayerWeapon weapon;
        Vector3 standingCenter;
        CharacterController controller;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!TryGetComponent(out perspective)) perspective = gameObject.AddComponent<PlayerPerspective>();
            standingHeight = controller.height;
            standingCenter = controller.center;
        }

        void Start() => weapon = GetComponent<PlayerWeapon>();

        internal void InterruptSprint()
        {
            var keys = Keyboard.current;
            sprintSuppressed = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            IsSprinting = false;
            CurrentSpeed = MovementSpeed.Resolve(false, Quiet, Crouched);
        }

        public void SetInputEnabled(bool enabled)
        {
            InputEnabled = enabled;
            if (!enabled)
            {
                IsSprinting = false;
                LocalVelocity = Vector3.zero;
            }
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        public bool SetCrouched(bool value)
        {
            if (!value && standingHeight > controller.height + 0.001f)
            {
                float radius = controller.radius - 0.015f;
                Vector3 top = controller.center + Vector3.up * (controller.height / 2f - controller.radius);
                Vector3 end = top + Vector3.up * (standingHeight - controller.height);
                if (Physics.CheckCapsule(transform.TransformPoint(top), transform.TransformPoint(end),
                    radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            }
            Crouched = value;
            return true;
        }

        void AdvancePosture()
        {
            if (!Crouched && !SetCrouched(false)) Crouched = true;
            float height = Mathf.MoveTowards(controller.height, Crouched ? standingHeight * .62f : standingHeight, 3.8f * Time.deltaTime);
            controller.height = height;
            controller.center = standingCenter - Vector3.up * ((standingHeight - height) * .5f);
        }

        void Update()
        {
            AdvancePosture();
            LocalVelocity = Vector3.zero;
            if (!InputEnabled || (SceneFlow.Instance && SceneFlow.Instance.IsLoading)) return;
            bool activeLook = Application.isBatchMode || (Application.isFocused && Cursor.lockState == CursorLockMode.Locked);
            if (recoil.Moving && activeLook)
            {
                recoil.Advance(Time.deltaTime, PitchLimit + pitch);
                view.transform.localRotation = ViewRotation();
            }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse.leftButton.wasPressedThisFrame) SetInputEnabled(true);
                return;
            }

            MoveFromInput(Time.deltaTime);
        }

        // Cursor capture is handled by Update. This step consumes one gameplay input frame.
        void MoveFromInput(float deltaTime)
        {
            var keyboard = Keyboard.current;
            Vector2 look = recoil.ApplyLook(Mouse.current.delta.ReadValue() * .09f);
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -PitchLimit, PitchLimit);
            view.transform.localRotation = ViewRotation();
            if (keyboard.cKey.wasPressedThisFrame) SetCrouched(!Crouched);
            float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            float z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            Quiet = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool sprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (!sprintHeld) sprintSuppressed = false;
            else if (!sprintSuppressed && (perspective.AimRequested || (weapon && weapon.FireInputRequested)))
            {
                if (IsSprinting && weapon && weapon.FireInputRequested)
                    weapon.DeferSprintShot();
                sprintSuppressed = true;
            }
            CurrentSpeed = MovementSpeed.Resolve(sprintHeld && !sprintSuppressed, Quiet, Crouched);
            IsSprinting = sprintHeld && !sprintSuppressed && !Quiet && !Crouched && (x != 0 || z != 0);
            Vector3 motion = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1) * CurrentSpeed;
            bool grounded = controller.isGrounded;
            bool jumping = grounded && keyboard.spaceKey.wasPressedThisFrame;
            if (jumping) verticalSpeed = Mathf.Sqrt(2f * Gravity * standingHeight * .37f);
            bool airborne = jumping || !grounded;
            // Integrate the arc over this frame so jump height stays stable at different frame rates.
            if (airborne) motion = SlidePastJumpObstacles(motion, deltaTime);
            motion.y = airborne ? verticalSpeed - .5f * Gravity * deltaTime : -2f;
            verticalSpeed = airborne ? verticalSpeed - Gravity * deltaTime : -2f;
            var start = transform.position;
            var collisions = controller.Move(motion * deltaTime);
            IsJumping = (jumping || IsJumping) && (collisions & CollisionFlags.Below) == 0;
            if ((collisions & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(0f, verticalSpeed);
            var displacement = Vector3.ProjectOnPlane(transform.position - start, Vector3.up);
            LocalVelocity = deltaTime > 0 ? transform.InverseTransformDirection(displacement) / deltaTime : Vector3.zero;
        }

        Vector3 SlidePastJumpObstacles(Vector3 horizontal, float deltaTime)
        {
            // PhysX can push the rounded foot up a ledge during horizontal movement.
            // Keep sliding along steep faces until the foot itself clears the lip.
            if (horizontal.sqrMagnitude < .0001f) return horizontal;
            Vector3 foot = transform.TransformPoint(controller.center) + Vector3.down * (controller.height * .5f);
            Vector3 origin = foot + Vector3.up * controller.skinWidth * .25f;
            float reach = controller.radius + controller.skinWidth + horizontal.magnitude * deltaTime;
            if (!Physics.Raycast(origin, horizontal.normalized, out var face, reach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Vector3.Angle(Vector3.up, face.normal) <= controller.slopeLimit)
                return horizontal;
            Vector3 normal = Vector3.ProjectOnPlane(face.normal, Vector3.up).normalized;
            return Vector3.ProjectOnPlane(horizontal, normal);
        }

        void OnApplicationFocus(bool focus) { if (!focus) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}


