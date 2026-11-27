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
        public AudioClip[] shotClips;
        public AudioClip reloadClip;
        public WeaponState State { get; private set; } = new WeaponState();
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
        AudioSource sound,reloadSound;
        int shotIndex;
        float clock, tracerUntil, kick;
        bool activeLastFrame;
        bool fireHeldLastFrame;
        bool fireBlockedUntilRelease=true;
        Vector3 rest;

        void Start()
        {
            perspective=motor.GetComponent<PlayerPerspective>();
            presentation=motor.GetComponent<CharacterPresentation>();
            rest=weaponRoot.localPosition;
            impacts = gameObject.AddComponent<ShotImpactMarks>();
            hud=Ui.Canvas("Equipment HUD",1);
            var panel=Ui.Panel(hud.transform,new Vector2(.82f,.035f),new Vector2(.975f,.1f),Ui.Ink);
            panel.raycastTarget=false;
            Ui.Label(panel.transform,"弹匣",new Vector2(.08f,0),new Vector2(.32f,1),18);
            ammo=Ui.Label(panel.transform,"",new Vector2(.34f,0),new Vector2(.92f,1),24,Ui.Paper,TextAnchor.MiddleRight);
            ammo.name="Ammunition";
            var beam=new GameObject("Shot tracer"); beam.transform.SetParent(transform);
            tracer=beam.AddComponent<LineRenderer>(); tracer.positionCount=2; tracer.startWidth=.012f; tracer.endWidth=.003f;
            tracerMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));tracerMaterial.color=new Color(1,.82f,.4f);tracer.sharedMaterial=tracerMaterial;tracer.enabled=false;
            flash=GameObject.CreatePrimitive(PrimitiveType.Sphere); flash.name="Muzzle flash";Destroy(flash.GetComponent<Collider>());
            flash.transform.SetParent(muzzle,false);flash.transform.localScale=new Vector3(.045f,.045f,.09f);flash.GetComponent<Renderer>().sharedMaterial=tracerMaterial;flash.SetActive(false);
            sound=gameObject.AddComponent<AudioSource>();sound.volume=.3f * WeaponVolumeScale;sound.spatialBlend=0;
            reloadSound=gameObject.AddComponent<AudioSource>();reloadSound.volume=.45f * WeaponVolumeScale;reloadSound.spatialBlend=0;reloadSound.clip=reloadClip;
        }
        void RefreshAim()
        {
            var origin = equipmentView ? equipmentView.UnrecoiledPoint(muzzle.position) : muzzle.position;
            if (presentation) origin = presentation.GameplayPoint(origin);
            aim = ShotPath.Resolve(perspective.GameplayCamera, motor.view.transform, origin);
        }

        internal bool FireInputRequested => activeLastFrame && !fireBlockedUntilRelease &&
            Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasPressedThisFrame)
            && State.Rounds > 0 && !State.IsReloading;

        // The motor processes this input before UpdateWeapon advances the gameplay clock.
        internal void DeferSprintShot() => State.BeginSprintFireDelay(clock + Time.deltaTime);

        public bool TryShoot() => TryShoot(0f);

        public bool TryShoot(float heldFrameSeconds)
        {
            if (!motor.InputEnabled || (SceneFlow.Instance && SceneFlow.Instance.IsLoading)) return false;
            if (motor.IsSprinting)
            {
                motor.InterruptSprint();
                State.BeginSprintFireDelay(clock);
                return false;
            }
            RefreshAim();
            return FireAtReticle(heldFrameSeconds);
        }

        bool FireAtReticle(float heldFrameSeconds)
        {
            if (aim.blocked || !State.TryFire(clock, heldFrameSeconds)) return false;
            motor.InterruptSprint();
            LastShotPoint = aim.point;
            if (aim.hit.collider)
            {
                impacts.Place(aim.hit);
                SurfaceHit?.Invoke(aim.hit.collider);
            }
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, LastShotPoint);
            tracerUntil = Time.time + .045f;
            tracer.enabled = true;
            flash.SetActive(true);

            if (equipmentView) equipmentView.PlayShot(State.Rounds == 0);
            // Commit this shot before moving the camera for the following shots in the burst.
            motor.AddShotRecoil(IsAiming);
            if (!equipmentView || !equipmentView.AnimatesShotPose)
                kick = Mathf.Min(kick + .04f, .09f);
            if(shotClips!=null && shotClips.Length>0)sound.PlayOneShot(shotClips[shotIndex++%shotClips.Length]);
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
                clock+=Time.deltaTime;State.Tick(clock);
                if (k != null && k.rKey.wasPressedThisFrame) TryReload();
                firing = FireInputRequested && !aim.blocked;
                if (firing)
                {
                    float heldFrameSeconds = fireHeldLastFrame ? Time.deltaTime : 0f;
                    // At low frame rates more than one shot can fall within a held input frame.
                    while (FireAtReticle(heldFrameSeconds)) { }
                }
            }
            if (!active || m == null || !m.leftButton.isPressed) State.ReleaseTrigger();
            fireHeldLastFrame = firing && m.leftButton.isPressed && State.Rounds > 0;
            if (State.IsReloading) perspective.CancelAim();
            if(!active && activeLastFrame){sound.Pause();reloadSound.Pause();}
            else if(active && !activeLastFrame){sound.UnPause();reloadSound.UnPause();}
            activeLastFrame=active;
            motor.view.fieldOfView=Mathf.Lerp(motor.view.fieldOfView,IsAiming?48:70,1-Mathf.Exp(-14*Time.deltaTime));
            kick = equipmentView && equipmentView.AnimatesShotPose ? 0f : Mathf.MoveTowards(kick, 0, Time.deltaTime * .22f);
            var sightPosition = equipmentView ? equipmentView.SightPosition : new Vector3(0, -.158f, .37f);
            var goal = IsAiming ? sightPosition : rest;
            if(State.IsReloading && !equipmentView)goal+=new Vector3(.08f,-.25f,0);
            weaponRoot.localPosition=Vector3.Lerp(weaponRoot.localPosition,goal+Vector3.back*kick,1-Mathf.Exp(-16*Time.deltaTime));
            weaponRoot.localRotation=Quaternion.Slerp(weaponRoot.localRotation,Quaternion.Euler(State.IsReloading && !equipmentView?25:-kick*70,0,State.IsReloading && !equipmentView?-20:0),1-Mathf.Exp(-14*Time.deltaTime));
            tracer.enabled=active && Time.time<tracerUntil;flash.SetActive(tracer.enabled);
            hud.enabled=motor.InputEnabled && !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);
            ammo.text=State.IsReloading?"换弹中…":State.Rounds.ToString("00")+" / "+WeaponState.Capacity;
        }
        public bool TryReload()
        {
            if (!motor.InputEnabled || State.IsReloading || State.Rounds == WeaponState.Capacity) return false;
            bool empty = State.Rounds == 0;
            float duration = equipmentView ? equipmentView.ReloadDuration(empty) : WeaponState.ReloadSeconds;
            if (!State.BeginReload(clock, duration)) return false;
            if (equipmentView) equipmentView.PlayReload(empty);
            else if (reloadClip) reloadSound.Play();
            return true;
        }

        void OnDestroy()
        {
            if(hud)Destroy(hud.gameObject);
            if(tracerMaterial)Destroy(tracerMaterial);
        }
    }
}
