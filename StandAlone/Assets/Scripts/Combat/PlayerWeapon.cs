using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Nightfall
{
    [DefaultExecutionOrder(20)]
    public sealed class PlayerWeapon : MonoBehaviour
    {
        internal const float WeaponVolumeScale = .7f;
        public FirstPersonMotor motor;
        [FormerlySerializedAs("m4")] public EquipmentView equipmentView;
        // Older editor utilities and capture tests use the imported model's concrete sockets.
        public GcrView m4
        {
            get => equipmentView as GcrView;
            set => equipmentView = value;
        }

        public IEquipmentFraming Framing => equipmentView ? equipmentView : null;
        public Transform weaponRoot, muzzle;
        WeaponLoadout loadout;
        WeaponCarry carry;
        readonly Dictionary<CarriedWeapon, CarriedModelView> modelViews = new();
        EquipmentView primaryView;
        Transform primaryMuzzle;
        float transitionEnd, nextStrike;
        public CarrySlot ActiveSlot => carry?.Active ?? CarrySlot.Unarmed;
        public bool IsSlotSelectionPending => carry?.IsSlotSelectionPending == true;
        public bool IsSwitching => carry?.IsSwitching == true;
        public CarriedWeapon GetCarriedWeapon(CarrySlot slot) => GetLastCarriedWeapon(slot);
        public static CarriedWeapon GetLastCarriedWeapon(CarrySlot slot) =>
            InventorySession.Weapons.Get(slot)?.Data.Weapon ?? CarriedWeapon.None;
        CarriedWeapon Held => carry?.HeldItem?.Data.Weapon ?? CarriedWeapon.None;
        public WeaponState State => carry?.HeldItem?.Magazine;
        public bool CanAim => !IsSwitching && State != null && !State.IsReloading;
        bool InputAvailable => motor && motor.InputEnabled && !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);
        PlayerPerspective perspective;
        CharacterPresentation presentation;
        ShotPath aim;
        ShotImpactMarks impacts;
        public Vector3 AimPoint => aim.point;
        public bool AimBlocked => aim.blocked;
        public Vector3 LastShotPoint { get; private set; }
        public event System.Action<Collider> SurfaceHit;
        public bool IsAiming => perspective && perspective.SightsOpen;
        Canvas hud;
        Text ammo;
        LineRenderer tracer;
        Material tracerMaterial;
        GameObject flash;
        AudioSource sound;
        AudioClip heldShot;
        readonly AudioSource[] impactSounds = new AudioSource[4];
        int nextImpact;
        float clock, tracerUntil;
        bool activeLastFrame;
        bool fireHeldLastFrame;
        bool fireBlockedUntilRelease=true;
        Vector3 rest;

        void Start()
        {
            perspective=motor.GetComponent<PlayerPerspective>();
            presentation=motor.GetComponent<CharacterPresentation>();
            rest=weaponRoot.localPosition;
            if (!motor.TryGetComponent<HitPoints>(out _)) motor.gameObject.AddComponent<HitPoints>();
            SetupCarry();
            impacts = gameObject.AddComponent<ShotImpactMarks>();
            hud=Ui.Canvas("Equipment HUD",1);
            var panel=Ui.Panel(hud.transform,new Vector2(.82f,.035f),new Vector2(.975f,.1f),Ui.Ink);
            panel.raycastTarget=false;

            ammo=Ui.Label(panel.transform,"",new Vector2(.025f,0),new Vector2(.92f,1),24,Ui.Paper,TextAnchor.MiddleRight);
            ammo.name="Ammunition";
            var controls = Ui.Label(hud.transform, "1 主武器   2 副武器   3 短武器   4 近战   0 空手   5 更换副枪",
                new Vector2(.53f, .10f), new Vector2(.975f, .14f), 15, Ui.Paper, TextAnchor.MiddleRight);
            controls.raycastTarget = false;
            var beam=new GameObject("Shot tracer"); beam.transform.SetParent(transform);
            tracer=beam.AddComponent<LineRenderer>(); tracer.positionCount=2; tracer.startWidth=.012f; tracer.endWidth=.003f;
            tracerMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));tracerMaterial.color=new Color(1,.82f,.4f);tracer.sharedMaterial=tracerMaterial;tracer.enabled=false;
            flash=GameObject.CreatePrimitive(PrimitiveType.Sphere); flash.name="Muzzle flash";Destroy(flash.GetComponent<Collider>());
            flash.transform.SetParent(muzzle,false);flash.transform.localScale=new Vector3(.045f,.045f,.09f);flash.GetComponent<Renderer>().sharedMaterial=tracerMaterial;flash.SetActive(false);
            sound=gameObject.AddComponent<AudioSource>();sound.volume=.3f * WeaponVolumeScale;sound.spatialBlend=0;
        }
        void SetupCarry()
        {
            primaryView = equipmentView;
            primaryMuzzle = muzzle;
            loadout = InventorySession.Weapons;
            carry = new WeaponCarry(loadout, InventorySession.Backpack, InventorySession.Equipment);
            loadout.Changed += RefreshHeldItem;
            foreach (var item in new[] { CarriedWeapon.Akmn, CarriedWeapon.McxSpear, CarriedWeapon.Sidearm, CarriedWeapon.Knife })
            {
                var asset = Resources.Load<GameObject>("Phase2Weapons/" + item);
                if (!asset) continue;
                var adapter = new GameObject(item.ToString()).AddComponent<CarriedModelView>();
                adapter.Bind(asset, weaponRoot, item, presentation);
                adapter.gameObject.SetActive(false);
                modelViews[item] = adapter;
            }
            BindHeldView();
            if (equipmentView) equipmentView.PlayFirstDraw();
        }

        public bool TrySelectSlot(CarrySlot slot) => BeginSwitch(slot, false);
        public bool TrySwapSecondary() => BeginSwitch(CarrySlot.Secondary, true);

        bool BeginSwitch(CarrySlot slot, bool swap)
        {
            if (!InputAvailable) return false;
            var target = (swap ? loadout.Reserve : loadout.Get(slot))?.Data.Weapon ?? CarriedWeapon.None;
            if (target != CarriedWeapon.None && target != CarriedWeapon.M4A1 && !modelViews.ContainsKey(target)) return false;
            var previousState = State;
            if (!carry.Select(slot, swap)) return false;
            EndUse(previousState);
            transitionEnd = clock + (equipmentView ? equipmentView.PlayHolster() : 0);
            AdvanceSwitch();
            return true;
        }

        void EndUse(WeaponState previousState)
        {
            previousState?.EndUse();
            perspective.CancelAim();
            fireHeldLastFrame = false;
            fireBlockedUntilRelease = true;
        }

        void RefreshHeldItem()
        {
            var previous = State;
            if (!carry.RefreshHeldItem()) return;
            EndUse(previous);
            BindHeldView();
            transitionEnd = clock + (equipmentView ? equipmentView.PlayDraw() : 0);
        }

        void AdvanceSwitch()
        {
            if (!IsSwitching || clock < transitionEnd) return;
            if (!carry.IsHolstering)
            {
                if (equipmentView) equipmentView.FinishDraw();
                carry.FinishDraw();
                return;
            }
            carry.Handoff();
            BindHeldView();
            transitionEnd = clock + (equipmentView ? equipmentView.PlayDraw() : 0);
        }

        void BindHeldView()
        {
            heldShot = GcrWeaponAudio.Shot(Held);
            if (equipmentView is GcrView previousRig && Held != CarriedWeapon.M4A1) previousRig.SetEquipped(false);
            else if (equipmentView is CarriedModelView previousModel) previousModel.gameObject.SetActive(false);
            equipmentView = null;
            muzzle = primaryMuzzle;
            if (Held == CarriedWeapon.M4A1)
            {
                equipmentView = primaryView;
                if (primaryView is GcrView rig) rig.SetEquipped(true);
            }
            else if (modelViews.TryGetValue(Held, out var view))
            {
                equipmentView = view;
                muzzle = view.Tip;
                view.gameObject.SetActive(true);
            }
            if (presentation && presentation.Animator && presentation.Animator.TryGetComponent<CharacterGrip>(out var grip))
                grip.enabled = ActiveSlot != CarrySlot.Unarmed;
            if (flash)
            {
                flash.transform.SetParent(muzzle, false);
                flash.SetActive(false);
                tracerUntil = 0;
            }
        }

        void ReadSlots(Keyboard keyboard)
        {
            if (keyboard == null) return;
            if (keyboard.digit0Key.wasPressedThisFrame) TrySelectSlot(CarrySlot.Unarmed);
            else if (keyboard.digit1Key.wasPressedThisFrame) TrySelectSlot(CarrySlot.Primary);
            else if (keyboard.digit2Key.wasPressedThisFrame) TrySelectSlot(CarrySlot.Secondary);
            else if (keyboard.digit3Key.wasPressedThisFrame) TrySelectSlot(CarrySlot.Sidearm);
            else if (keyboard.digit4Key.wasPressedThisFrame) TrySelectSlot(CarrySlot.Melee);
            else if (keyboard.digit5Key.wasPressedThisFrame) TrySwapSecondary();
        }

        public bool TryStrike()
        {
            if (!InputAvailable || IsSwitching || Held != CarriedWeapon.Knife || clock < nextStrike) return false;
            nextStrike = clock + .4f;
            motor.InterruptSprint();
            ((CarriedModelView)equipmentView).Strike();
            RefreshAim();
            if (!aim.blocked && aim.hit.collider && !aim.hit.collider.transform.IsChildOf(motor.transform) &&
                Vector3.Distance(motor.view.transform.position, aim.point) <= 1.5f)
            {
                ResolveContact(aim.hit, 12f, 1);
            }
            return true;
        }

        void ResolveContact(RaycastHit hit, float damage, int tier)
        {
            var target = hit.collider.GetComponentInParent<HitPoints>();
            // Damageable actors and range boards share the HUD confirmation.
            if (!target)
            {
                var source = impactSounds[nextImpact];
                if (!source)
                {
                    var emitter = new GameObject("Impact audio");
                    impactSounds[nextImpact] = source = GameplayFoley.Speaker(emitter, true);
                }
                source.transform.position = hit.point;
                source.spatialBlend = .85f;
                GameplayFoley.Play(source, "HardHit", .36f);
                nextImpact = (nextImpact + 1) % impactSounds.Length;
            }
            target?.ApplyWeaponHit(hit, damage, tier);
            SurfaceHit?.Invoke(hit.collider);
        }

        void RefreshAim()
        {
            var origin = equipmentView ? equipmentView.UnrecoiledPoint(muzzle.position) : muzzle.position;
            if (presentation) origin = presentation.GameplayPoint(origin);
            aim = ShotPath.Resolve(perspective.GameplayCamera, motor.view.transform, origin);
        }

        internal bool FireInputRequested => activeLastFrame && !fireBlockedUntilRelease &&
            Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasPressedThisFrame)
            && CanAim && State.Rounds > 0 && (State.Handling.Automatic ||
                Mouse.current.leftButton.wasPressedThisFrame || State.AwaitingSprintShot);

        // The motor processes this input before UpdateWeapon advances the gameplay clock.
        internal void DeferSprintShot() => State?.BeginSprintFireDelay(clock + Time.deltaTime);

        public bool TryShoot() => TryShoot(0f);

        public bool TryShoot(float heldFrameSeconds)
        {
            if (!InputAvailable || !CanAim) return false;
            if (motor.IsSprinting)
            {
                motor.InterruptSprint();
                State.BeginSprintFireDelay(clock);
                return false;
            }
            RefreshAim();
            return FireAtReticle(heldFrameSeconds);
        }

        bool FireAtReticle(float heldFrameSeconds, bool fromInput = false)
        {
            if (aim.blocked) return false;
            bool fired = fromInput ? State.TryFireInput(clock, heldFrameSeconds) : State.TryFire(clock, heldFrameSeconds);
            if (!fired) return false;
            motor.InterruptSprint();
            LastShotPoint = aim.point;
            if (aim.hit.collider)
            {
                impacts.Place(aim.hit);
                ResolveContact(aim.hit, WeaponState.BulletDamage, State.LastFiredRound.AmmoTier);
            }
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, LastShotPoint);
            tracerUntil = Time.time + .045f;
            tracer.enabled = true;
            flash.SetActive(true);

            if (equipmentView) equipmentView.PlayShot(State.Rounds == 0);
            // Commit this shot before moving the camera for the following shots in the burst.
            motor.AddShotRecoil(IsAiming, State.Handling.RecoilScale);
            if (heldShot) sound.PlayOneShot(heldShot);
            return true;
        }
        void Update()
        {
            bool active=motor.InputEnabled && Application.isFocused && Cursor.lockState==CursorLockMode.Locked && !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);
            UpdateWeapon(active);
        }

        void UpdateWeapon(bool active)
        {
            var k=Keyboard.current;var m=Mouse.current;
            if(k!=null && k.escapeKey.wasPressedThisFrame)active=false;
            if (equipmentView) equipmentView.Paused = !active;
            if(!active)fireBlockedUntilRelease=true;
            else if(m!=null && !m.leftButton.isPressed)fireBlockedUntilRelease=false;
            if (motor.InputEnabled) RefreshAim();
            bool firing = false;
            if(active)
            {
                clock+=Time.deltaTime;
                AdvanceSwitch();
                ReadSlots(k);
                State?.Tick(clock);
                if (!fireBlockedUntilRelease && m != null && m.leftButton.wasPressedThisFrame) TryStrike();
                if (k != null && k.rKey.wasPressedThisFrame) TryReload();
                if (m != null && m.leftButton.wasReleasedThisFrame && m.leftButton.isPressed) State?.ReleaseTrigger();
                firing = FireInputRequested && !aim.blocked;
                if (firing)
                {
                    float heldFrameSeconds = fireHeldLastFrame ? Time.deltaTime : 0f;
                    // At low frame rates more than one shot can fall within a held input frame.
                    while (FireAtReticle(heldFrameSeconds, true)) { }
                }
            }
            if (!active || m == null || !m.leftButton.isPressed) State?.ReleaseTrigger();
            fireHeldLastFrame = firing && m.leftButton.isPressed && State.Rounds > 0;
            if (!CanAim) perspective.CancelAim();
            if(!active && activeLastFrame)sound.Pause();
            else if(active && !activeLastFrame)sound.UnPause();
            activeLastFrame=active;
            motor.view.fieldOfView=Mathf.Lerp(motor.view.fieldOfView,IsAiming?48:70,1-Mathf.Exp(-14*Time.deltaTime));
            var sightPosition = equipmentView ? equipmentView.SightPosition : new Vector3(0, -.158f, .37f);
            var goal = IsAiming ? sightPosition : rest;
            weaponRoot.localPosition=Vector3.Lerp(weaponRoot.localPosition,goal,1-Mathf.Exp(-16*Time.deltaTime));
            weaponRoot.localRotation=Quaternion.Slerp(weaponRoot.localRotation,Quaternion.identity,1-Mathf.Exp(-14*Time.deltaTime));
            tracer.enabled=active && Time.time<tracerUntil;flash.SetActive(tracer.enabled);
            hud.enabled=motor.InputEnabled && !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);
            ammo.text = IsSwitching ? "切换中…" : Held == CarriedWeapon.Knife ? "近战" :
                State == null ? "空手" : State.IsReloading ? "换弹中…" : State.Rounds.ToString("00") + " / " + State.AvailableRounds(carry);
        }
        public bool TryReload()
        {
            if (!InputAvailable || !CanAim || State.Rounds == State.MagazineCapacity) return false;
            bool empty = State.Rounds == 0;
            float duration = equipmentView ? equipmentView.ReloadDuration(empty) : State.Handling.ReloadDuration(empty);
            if (!State.BeginReload(carry, clock, duration)) return false;
            if (equipmentView) equipmentView.PlayReload(empty);
            return true;
        }

        void OnDestroy()
        {
            if (loadout != null) loadout.Changed -= RefreshHeldItem;
            foreach (var source in impactSounds)
                if (source) Destroy(source.gameObject);
            State?.EndUse();
            if(hud)Destroy(hud.gameObject);
            if(tracerMaterial)Destroy(tracerMaterial);
        }
    }
}
