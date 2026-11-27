using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Nightfall
{
    [DefaultExecutionOrder(15)]
    [DisallowMultipleComponent]
    public sealed class PlayerPerspective : MonoBehaviour
    {
        FirstPersonMotor motor;
        Camera chase;
        public Camera GameplayCamera => IsThirdPerson ? chase : motor.view;
        public bool IsThirdPerson => chase && chase.isActiveAndEnabled;
        // Offset from the player's eye, in metres. The original eye remains the interaction origin.
        static readonly Vector3 ShoulderOffset = new Vector3(.52f, .18f, -3.15f);

        const float WideFov = 65f;
        const double HoldSeconds = .22;
        static readonly Vector3 TightShoulderOffset = new Vector3(.58f, .15f, -1.35f);
        PlayerWeapon weapon;
        InputAction aimButton;
        double pressedAt;
        bool trackingPress, pendingTap, returnToThird, shoulderHeld, heldSights;
        internal bool AimRequested => trackingPress || pendingTap || SightsOpen;
        public bool SightsOpen { get; private set; }
        public float ShoulderAmount { get; private set; }

        void Awake()
        {
            motor = GetComponent<FirstPersonMotor>();
            aimButton = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            aimButton.started += BeginPress;
            aimButton.canceled += EndPress;
        }

        void Start() => weapon = GetComponent<PlayerWeapon>();
        void OnEnable() => aimButton.Enable();
        void OnDisable()
        {
            CancelAim();
            aimButton.Disable();
        }
        void OnDestroy() => aimButton.Dispose();

        bool GameplayActive => motor.InputEnabled && motor.view.gameObject.activeInHierarchy &&
            !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);

        void BeginPress(InputAction.CallbackContext context)
        {
            if (!GameplayActive || !weapon || weapon.State.IsReloading) return;
            pressedAt = context.time;
            trackingPress = true;
        }

        void EndPress(InputAction.CallbackContext context)
        {
            if (trackingPress && !shoulderHeld && context.time - pressedAt < HoldSeconds)
                pendingTap = !pendingTap;
            trackingPress = false;
            shoulderHeld = false;
            if (heldSights) SightsOpen = heldSights = false;
        }

        public void CancelAim()
        {
            pendingTap = trackingPress = shoulderHeld = heldSights = SightsOpen = false;
            if (returnToThird && motor && motor.view && chase) SetThirdPerson(true);
            returnToThird = false;
        }

        void Update()
        {
            if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
                ReadGameplayInput();
            else CancelAim();
            UpdateGameplayCamera();
        }

        void ReadGameplayInput()
        {
            if (!GameplayActive)
            {
                CancelAim();
                return;
            }

            bool thirdPerson = chase && chase.enabled;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                CancelAim();
                SetThirdPerson(!thirdPerson);
                return;
            }
            if (!weapon || weapon.State.IsReloading)
            {
                CancelAim();
                return;
            }
            if (pendingTap)
            {
                pendingTap = false;
                if (SightsOpen) CancelAim();
                else
                {
                    returnToThird = thirdPerson;
                    if (thirdPerson) SetThirdPerson(false);
                    SightsOpen = true;
                }
            }
            bool holding = trackingPress && InputState.currentTime - pressedAt >= HoldSeconds;
            shoulderHeld = holding && thirdPerson;
            if (holding && !thirdPerson && !SightsOpen)
                SightsOpen = heldSights = true;
        }

        public void SetThirdPerson(bool active)
        {
            if (active && !chase)
            {
                var holder = new GameObject("Third person camera");
                holder.transform.SetParent(motor.view.transform, false);
                chase = holder.AddComponent<Camera>();
                chase.CopyFrom(motor.view);
                holder.tag = "MainCamera";
            }
            ShoulderAmount = 0;
            motor.view.enabled = !active;
            if (chase) chase.enabled = active;
            if (active) PositionCamera();
        }

        // Resolve the visible camera after motor/lean (0/10), before firing (20).
        void UpdateGameplayCamera()
        {
            if (!chase || !chase.isActiveAndEnabled) return;
            ShoulderAmount = Mathf.MoveTowards(ShoulderAmount, shoulderHeld ? 1 : 0, 8f * Time.unscaledDeltaTime);
            PositionCamera();
        }

        void PositionCamera()
        {
            var eye = motor.view.transform;
            Vector3 origin = eye.position;
            chase.fieldOfView = Mathf.Lerp(WideFov, 48f, ShoulderAmount);
            Vector3 offset = eye.rotation * Vector3.Lerp(ShoulderOffset, TightShoulderOffset, ShoulderAmount);
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            float near = chase.nearClipPlane;
            float halfHeight = near * Mathf.Tan(.5f * chase.fieldOfView * Mathf.Deg2Rad);
            float radius = Mathf.Max(.16f, new Vector3(halfHeight * chase.aspect, halfHeight, near).magnitude);
            if (Physics.CheckSphere(origin, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = 0;
            else if (Physics.SphereCast(origin, radius, direction, out var obstacle, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0, obstacle.distance - .025f);

            Vector3 position = origin + direction * distance;
            Vector3 target = Physics.Raycast(origin, eye.forward, out var hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point : origin + eye.forward * 100f;
            chase.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, eye.up));
        }
    }
}
