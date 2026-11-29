using UnityEngine;

namespace Nightfall
{
    [DefaultExecutionOrder(30)]
    public sealed class CharacterPresentation : MonoBehaviour
    {
        [System.Serializable]
        public struct MenuMaterialOverride
        {
            public Material source;
            public Material replacement;
            public Mesh onlyMesh;
        }

        public FirstPersonMotor motor;
        public LootInteraction inventory;
        public Transform weapon;
        public bool menuIdlePose;
        public MenuMaterialOverride[] menuMaterials = System.Array.Empty<MenuMaterialOverride>();
        public Animator Animator { get; private set; }
        GameObject model;
        CharacterGrip grip;
        bool firstPerson;
        Vector3 armsHome;
        Transform firstPersonWeaponParent;
        Transform bodyWeaponMount;
        PlayerPerspective aimPerspective;
        float crouchLift;
        Transform carryPivot;
        Transform viewFrame;

        Transform supportShoulder, firingShoulder;
        Transform carryingSpine;
        Vector3 restShoulderLine;
        float supportReach;
        PlayerWeapon equipment;
        float sprintAmount;
        static readonly int Speed = UnityEngine.Animator.StringToHash("Speed");
        static readonly int MoveX = UnityEngine.Animator.StringToHash("MoveX");
        static readonly int MoveZ = UnityEngine.Animator.StringToHash("MoveZ");
        CharacterMeshView meshView;
        CharacterWearables wearables;
        BlockCharacterRig blockRig;
        RunFootContacts contacts;
        float runContactWeight;
        Vector3 travelDirection;
        RunFootContacts.Stride stride;
        FootstepTrack steps;
        internal Vector3 CameraBob { get; private set; }

        // Invert the presentation-only transform for simulation and world-camera tracks.
        public Vector3 GameplayPoint(Vector3 point) => firstPerson && viewFrame
            ? motor.view.transform.TransformPoint(viewFrame.InverseTransformPoint(point)) : point;

        public Quaternion GameplayRotation(Quaternion rotation) => firstPerson && viewFrame
            ? motor.view.transform.rotation * Quaternion.Inverse(viewFrame.rotation) * rotation : rotation;

        void Start()
        {
            if (motor)
            {
                aimPerspective = motor.GetComponent<PlayerPerspective>();
                steps = new FootstepTrack(gameObject, false);
            }
            var profile = Resources.Load<CharacterProfile>("ActiveCharacter");
            if (!profile || !profile.prefab || !profile.controller)
            {
                Debug.LogError("请在 StandAlone 菜单中设置有效的玩家角色。", this);
                return;
            }
            model = Instantiate(profile.prefab, transform, false);
            Animator = model.GetComponentInChildren<Animator>();
            blockRig = Animator.GetComponent<BlockCharacterRig>();
            contacts = model.GetComponent<RunFootContacts>();
            var armed = weapon && motor ? Resources.Load<AnimatorOverrideController>("ArmedLocomotion") : null;
            Animator.runtimeAnimatorController = armed && armed.runtimeAnimatorController == profile.controller
                ? armed : profile.controller;
            Animator.applyRootMotion = false;
            Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            meshView = new CharacterMeshView(model);
            wearables = CharacterWearables.Ensure(Animator, model.transform);
            if (menuIdlePose)
            {
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    var skin = renderer as SkinnedMeshRenderer;
                    ApplyMenuMaterials(renderer, skin ? skin.sharedMesh : null);
                }
            }
            supportShoulder = Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            firingShoulder = Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (blockRig) carryingSpine = Animator.GetBoneTransform(HumanBodyBones.Spine);
            restShoulderLine = model.transform.InverseTransformDirection(firingShoulder.position - supportShoulder.position);
            var elbow = Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            supportReach = Vector3.Distance(supportShoulder.position, elbow.position) +
                Vector3.Distance(elbow.position, Animator.GetBoneTransform(HumanBodyBones.LeftHand).position);
            grip = Animator.gameObject.AddComponent<CharacterGrip>();
            if (weapon)
            {
                grip.leftWrist = weapon.Find("Left wrist");
                grip.rightWrist = weapon.Find("Right wrist");
                grip.leftOffset = profile.leftGripEuler;
                grip.rightOffset = profile.rightGripEuler;
                if (motor && weapon.parent == motor.view.transform)
                {
                    equipment = motor.GetComponent<PlayerWeapon>();
                    if (equipment) grip.enabled = equipment.ActiveSlot != CarrySlot.Unarmed;
                    viewFrame = new GameObject("First-person framing").transform;
                    viewFrame.SetParent(motor.view.transform, false);
                    carryPivot = new GameObject("First-person carry motion").transform;
                    carryPivot.SetParent(viewFrame, false);
                    weapon.SetParent(carryPivot, false);
                }
            }
            if (menuIdlePose) Animator.gameObject.AddComponent<MenuIdlePose>().Initialize(Animator, transform);
            UpdateView();
        }

        void ApplyMenuMaterials(Renderer renderer, Mesh mesh)
        {
            if (menuMaterials.Length == 0) return;
            var materials = renderer.sharedMaterials;
            bool changed = false;
            for (int slot = 0; slot < materials.Length; slot++)
            {
                foreach (var entry in menuMaterials)
                {
                    if (!entry.source || !entry.replacement || materials[slot] != entry.source ||
                        (entry.onlyMesh && entry.onlyMesh != mesh)) continue;
                    materials[slot] = entry.replacement;
                    changed = true;
                    break;
                }
            }
            if (changed) renderer.sharedMaterials = materials;
        }

        void UpdateView()
        {
            bool useArms = motor && motor.view.isActiveAndEnabled;
            if (firstPerson == useArms) return;
            firstPerson = useArms;
            grip.blockFirstPerson = useArms;
            if (motor && weapon)
            {
                if (!firstPersonWeaponParent) firstPersonWeaponParent = weapon.parent;
                if (!useArms && !bodyWeaponMount)
                {
                    bodyWeaponMount = new GameObject("Third person weapon mount").transform;
                    bodyWeaponMount.SetParent(motor.transform, false);
                }
                weapon.SetParent(useArms ? firstPersonWeaponParent : bodyWeaponMount, false);
            }
            var parent = useArms ? (weapon ? weapon : motor.view.transform) : transform;
            model.transform.SetParent(parent, false);
            model.transform.localRotation = Quaternion.identity;
            // In camera space place the model's feet beneath the eye and its shoulders behind the grip.
            Vector3 cameraOrigin = useArms ? parent.InverseTransformPoint(motor.view.transform.position) : Vector3.zero;
            model.transform.localPosition = useArms ? cameraOrigin + Vector3.down * 1.52f + Vector3.back * .08f : Vector3.zero;
            if (useArms && weapon)
            {
                var shoulder = Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var elbow = Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                var hand = Animator.GetBoneTransform(HumanBodyBones.LeftHand);
                float length = Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, hand.position);
                var socket = grip.leftWrist;
                var target = socket.position + weapon.TransformDirection(new Vector3(-.34f, -.12f, -.76f) * length);
                model.transform.position += target - shoulder.position;
            }
            armsHome = model.transform.localPosition;
            meshView.SetFirstPerson(useArms, motor ? motor.view : null);
        }

        void Update()
        {
            if (!Animator) return;
            grip.RestoreBlockShoulders();
            UpdateView();
            wearables.Refresh(InventorySession.Equipment, firstPerson);
            if (firstPerson)
            {
                crouchLift = Mathf.MoveTowards(crouchLift, motor.Crouched ? .25f : 0, Time.deltaTime * 1.5f);
                model.transform.localPosition = armsHome + Vector3.up * crouchLift;
            }
            if (!firstPerson && bodyWeaponMount)
            {
                var eye = motor.view.transform.localPosition;
                bodyWeaponMount.localPosition = new Vector3(eye.x - .12f, eye.y + motor.EyeDrop * .62f - .12f, eye.z - .19f);
                float shoulder = aimPerspective.ShoulderAmount;
                bodyWeaponMount.localPosition += shoulder * new Vector3(.035f, .105f, -.065f);
                bodyWeaponMount.localRotation = Quaternion.Euler(Mathf.Clamp(motor.Pitch, -35, 35) - 3f * shoulder, motor.AimYaw, 0);
            }
            bool jumpIdle = motor && motor.IsJumping;
            var velocity = motor && !jumpIdle ? motor.LocalVelocity : Vector3.zero;
            var direction = velocity.normalized;
            bool groundedRun = contacts && contacts.cycleDistance > 0 && motor && !jumpIdle && motor.IsGrounded;
            bool movingOnGround = motor && motor.IsGrounded && !jumpIdle && velocity.sqrMagnitude > .0225f;
            float deltaTime = movingOnGround ? Time.deltaTime : Time.unscaledDeltaTime;
            if (jumpIdle) Animator.SetFloat(Speed, 0f);
            else Animator.SetFloat(Speed, velocity.magnitude, .10f, deltaTime);
            // Keep the last travel direction while the speed fades to rest.
            if (velocity.sqrMagnitude > .001f)
            {
                Animator.SetFloat(MoveX, direction.x, .08f, deltaTime);
                Animator.SetFloat(MoveZ, direction.z, .08f, deltaTime);
            }
            Animator.SetBool("Quiet", motor && !jumpIdle && motor.Quiet);
            Animator.SetBool("Crouched", motor && !jumpIdle && motor.Crouched);
            var box = inventory && inventory.IsOpen ? inventory.Window.Container : null;
            grip.searching = box && !box.Search.Complete;
            Animator.SetBool("Searching", grip.searching);
            float runSpeed = MovementSpeed.Resolve(true, false);
            float actualSpeed = velocity.magnitude;
            float target = groundedRun && motor.IsSprinting
                ? Mathf.InverseLerp(MovementSpeed.Resolve(false, false), runSpeed, actualSpeed) : 0;
            runContactWeight = groundedRun ? Mathf.MoveTowards(runContactWeight, target, 8f * Time.deltaTime) : 0;
            if (actualSpeed > .05f) travelDirection = direction;
            if (contacts) stride = contacts.ForDirection(travelDirection);
            float playback = runContactWeight > 0 && stride.distance > .01f
                ? Mathf.Lerp(1f, actualSpeed * RunFootContacts.ClipPeriod / stride.distance, runContactWeight) : 1f;
            var clock = movingOnGround || runContactWeight > 0 ? AnimatorUpdateMode.Normal : AnimatorUpdateMode.UnscaledTime;
            if (Animator.updateMode != clock) Animator.updateMode = clock;
            Animator.speed = Application.isFocused || Application.isBatchMode ? playback : 0;
            if (carryPivot) UpdateCarryMotion(deltaTime);
        }

        // The animator has sampled locomotion by LateUpdate. Place the mount before GcrView
        // samples its clip and before CharacterGrip solves the elbows and fingers.
        void LateUpdate()
        {
            if (steps != null && Animator)
            {
                float speed = motor.LocalVelocity.magnitude;
                bool moving = motor.InputEnabled && motor.IsGrounded && !motor.IsJumping && speed > .15f && Time.deltaTime > 0;
                var state = Animator.GetCurrentAnimatorStateInfo(0);
                steps.Sample(state, moving, GameplayFoley.HighHeels, motor.Quiet || motor.Crouched ? .13f : motor.IsSprinting ? .40f : .26f);
                float phase = state.normalizedTime * 2 * Mathf.PI;
                float amplitude = moving ? Mathf.Lerp(.012f, .032f, Mathf.InverseLerp(1.5f, 6f, speed)) : 0f;
                if (aimPerspective.SightsOpen || motor.Quiet || motor.Crouched) amplitude *= .32f;
                var bob = amplitude * new Vector3(.35f * Mathf.Sin(phase), -Mathf.Cos(2 * phase), 0);
                CameraBob = Vector3.Lerp(CameraBob, bob, 1 - Mathf.Exp(-22 * Time.deltaTime));
            }
            if (contacts && motor && !firstPerson)
            {
                model.transform.localPosition = armsHome;
                model.transform.position += contacts.GroundOffset(Animator.GetCurrentAnimatorStateInfo(0).normalizedTime,
                    motor.transform, travelDirection, stride, runContactWeight);
            }
            var equipmentFraming = equipment ? equipment.Framing : null;
            if (equipmentFraming == null)
            {
                if (grip) grip.firstPersonCarry = 0;
                return;
            }
            grip.firstPersonCarry = firstPerson ? 1 - equipmentFraming.ReloadViewWeight : 0;
            if (firstPerson)
            {
                model.transform.rotation = weapon.rotation;
                // Keep the firing elbow from following the full-body gait's shoulder swing.
                var shoulderCorrection = Quaternion.FromToRotation(firingShoulder.position - supportShoulder.position,
                    weapon.TransformDirection(restShoulderLine));
                model.transform.rotation = Quaternion.Slerp(Quaternion.identity, shoulderCorrection, grip.firstPersonCarry) * weapon.rotation;
                var shoulderOffset = Vector3.Lerp(new Vector3(-.38f, -.53f, -.67f),
                    new Vector3(-.32f, -.25f, -.71f), grip.firstPersonCarry);
                var target = weapon.TransformPoint(new Vector3(-.03f, 0, .24f)) +
                    weapon.TransformDirection(shoulderOffset * supportReach);
                model.transform.position += target - supportShoulder.position;
            }
            else if (bodyWeaponMount)
            {
                if (carryingSpine)
                {
                    // Let the torso and prop rise with the gait but keep both shoulder sockets
                    // facing the carry direction. The legs retain their sampled stride.
                    var shoulderLine = firingShoulder.position - supportShoulder.position;
                    carryingSpine.rotation = Quaternion.FromToRotation(shoulderLine,
                        transform.TransformDirection(restShoulderLine)) * carryingSpine.rotation;
                }
                float shoulder = aimPerspective.ShoulderAmount;
                // The rear face of the imported stock sits at z=-.38 in weapon space.
                var stock = weapon.TransformPoint(new Vector3(0, .008f, -.377f));
                var rearGrip = weapon.TransformPoint(new Vector3(0, -.0125f, -.079f));
                var shoulderPocket = firingShoulder.position + motor.transform.TransformDirection(
                    new Vector3(.015f, -.045f + shoulder*.075f, .025f));
                var chestGrip = firingShoulder.position + motor.transform.TransformDirection(new Vector3(-.09f, -.16f, .18f));
                bodyWeaponMount.position += Vector3.Lerp(shoulderPocket-stock,chestGrip-rearGrip,sprintAmount);

            }
        }

        public Vector3 KeepMagazineWithinReach(Vector3 contact, float blend)
        {
            if (firstPerson || !bodyWeaponMount || blend <= 0) return Vector3.zero;
            Vector3 line = contact - supportShoulder.position;
            float reach = supportReach * .91f;
            Vector3 shift = blend * (Vector3.ClampMagnitude(line, reach) - line);
            bodyWeaponMount.position += shift;
            return shift;
        }

        void UpdateCarryMotion(float deltaTime)
        {
            bool freeToRun = motor.InputEnabled && !motor.Crouched && !motor.Quiet &&
                !(equipment && (equipment.IsAiming || equipment.State?.IsReloading == true));
            float weight = freeToRun ? Mathf.InverseLerp(MovementSpeed.Resolve(false, false),
                MovementSpeed.Resolve(true, false), Animator.GetFloat(Speed)) : 0;
            if (blockRig && freeToRun)
                weight = motor.CurrentSpeed > MovementSpeed.Resolve(false, false) && motor.LocalVelocity.sqrMagnitude > .01f ? 1 : 0;
            sprintAmount = motor.IsJumping ? 0f : Mathf.MoveTowards(sprintAmount, weight, 5f * deltaTime);
            if (!firstPerson)
            {
                if (bodyWeaponMount)
                    bodyWeaponMount.localRotation *= Quaternion.Euler(27f * sprintAmount, -52f * sprintAmount, -8f * sprintAmount);
                return;
            }

            float phase = Mathf.Repeat(Animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f) * 2f * Mathf.PI;
            // The full-body mount follows the animated shoulders. In first person the arms
            // share one translation, phased with the compression and sway in the run clip.
            var sprintBob = blockRig ? sprintAmount * new Vector3(
                -.010f * Mathf.Cos(phase - .7f), -.017f * Mathf.Cos(2f * phase - 1.42f), 0f) : Vector3.zero;
            float stride = blockRig ? 0 : Mathf.Sin(phase);
            float step = blockRig ? 0 : Mathf.Cos(2f * phase);
            var firingHand = weapon.localPosition + weapon.localRotation * new Vector3(0, -.0125f, -.079f);
            var equipmentFraming = equipment ? equipment.Framing : null;
            if (equipmentFraming == null)
            {
                var carry = Quaternion.Euler(sprintAmount * new Vector3(
                    20f + .8f * step, -42f + stride, -8f + 1.8f * stride));
                var swayOffset = sprintAmount * new Vector3(-.008f + .0078f * stride, -.003f + .0055f * step, .080f);
                carryPivot.SetLocalPositionAndRotation(firingHand - carry * firingHand + swayOffset, carry);
                viewFrame.SetLocalPositionAndRotation(sprintBob, Quaternion.identity);
                return;
            }

            float reload = equipmentFraming.ReloadViewWeight;
            float movement = !blockRig && motor.InputEnabled && !equipment.IsAiming ?
                Mathf.Clamp01(Animator.GetFloat(Speed) / MovementSpeed.Resolve(true, false)) * (1 - reload) : 0;
            carryPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var pose = equipmentFraming.SampleFirstPersonFrame(firingHand, stride, step, movement, blockRig ? 0f : reload);
            if (blockRig)
                pose = blockRig.Frame(pose, firingHand, sprintAmount, reload);
            viewFrame.SetLocalPositionAndRotation(pose.position + sprintBob, pose.rotation);
        }
    }
}


