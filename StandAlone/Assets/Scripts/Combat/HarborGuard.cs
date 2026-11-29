using UnityEngine;
using UnityEngine.AI;

namespace Nightfall
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HarborGuard : HitPoints
    {
        public CharacterController target;
        public Transform model;
        public Transform muzzle;
        public GameObject lootBox;
        public event System.Action ShotFired;
        readonly GuardFirePattern firePattern = new();
        public Vector3[] patrol;
        public SceneView scene;
        public EnemyBrain Brain { get; } = new();
        protected override GridItem Armor => null;
        readonly GridItem rifle = new(ItemCatalog.Get("weapon_m4a1"));
        public AudioClip shotSound;
        AudioSource gunAudio;
        BodyHitZone[] zones;
        int shotMask;
        NavMeshPath path;
        NavMeshAgent agent;
        HitPoints playerHealth;
        Light shotFlash;
        Vector3 destination;
        bool hasDestination;
        int waypoint;
        float dwell, repath, flashUntil;
        GuardState previous;

        void Start()
        {
            zones = GetComponentsInChildren<BodyHitZone>();
            shotMask = (Physics.DefaultRaycastLayers | (1 << target.gameObject.layer)) & ~(1 << zones[0].gameObject.layer);
            gunAudio = muzzle.gameObject.AddComponent<AudioSource>();
            gunAudio.spatialBlend = 1f;
            gunAudio.volume = PlayerWeapon.WeaponVolumeScale;
            path = new NavMeshPath();
            agent = GetComponent<NavMeshAgent>();
            playerHealth = target.GetComponent<HitPoints>();
            shotFlash = muzzle.gameObject.AddComponent<Light>();
            shotFlash.color = new Color(1f, .64f, .22f);
            shotFlash.range = 3f;
            shotFlash.intensity = 5f;
            shotFlash.enabled = false;
        }

        void Update()
        {
            if (Current <= 0f)
            {
                agent.enabled = false;
                foreach (var zone in zones) zone.GetComponent<Collider>().enabled = false;
                shotFlash.enabled = false;
                model.gameObject.SetActive(false);
                var loot = lootBox.AddComponent<LootContainer>();
                loot.SetContents("阵亡南仓守卫", LootContents.FromGuardWeapon(rifle));
                lootBox.SetActive(true);
                enabled = false;
                return;
            }

            shotFlash.enabled = Time.time < flashUntil;
            if (!agent.isOnNavMesh) return;
            if (scene.IsPaused)
            {
                firePattern.Interrupt(Time.time);
                agent.isStopped = true;
                return;
            }

            if (!playerHealth) playerHealth = target.GetComponent<HitPoints>();
            var chest = target.bounds.center + Vector3.up * (target.height * .18f);
            var eye = transform.position + Vector3.up * 1.56f;
            var sight = chest - eye;
            bool visible = playerHealth && playerHealth.Current > 0f && sight.sqrMagnitude <= 24f * 24f
                && Vector3.Angle(transform.forward, sight) <= 60f && HitsPlayer(eye, chest, out _);
            Brain.Observe(visible, visible ? target.transform.position : default, Time.deltaTime);
            if (previous != Brain.State)
            {
                firePattern.Interrupt(Time.time);
                agent.ResetPath();
                hasDestination = false;
                dwell = 0f;
                previous = Brain.State;
            }

            agent.speed = Brain.State == GuardState.Engage && sight.sqrMagnitude > 12f * 12f ? 4.8f : 2.4f;
            switch (Brain.State)
            {
                case GuardState.Patrol:
                    bool reachable = WalkTo(patrol[waypoint]);
                    if (!reachable || Arrived())
                    {
                        dwell += Time.deltaTime;
                        if (!reachable || dwell >= 1f)
                        {
                            waypoint = (waypoint + 1) % patrol.Length;
                            dwell = 0f;
                        }
                    }
                    break;
                case GuardState.Engage:
                    if (sight.sqrMagnitude > 12f * 12f)
                    {
                        firePattern.Interrupt(Time.time);
                        WalkTo(Brain.LastSeen);
                        break;
                    }
                    agent.isStopped = true;
                    var heading = Vector3.ProjectOnPlane(sight, Vector3.up);
                    if (heading.sqrMagnitude > .001f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation,
                            Quaternion.LookRotation(heading), 240f * Time.deltaTime);
                    var breech = transform.position + Vector3.up * (muzzle.position.y - transform.position.y);
                    if (Vector3.Angle(transform.forward, heading) < 10f
                        && !Physics.Linecast(breech, muzzle.position, shotMask, QueryTriggerInteraction.Ignore)
                        && HitsPlayer(muzzle.position, chest, out var hit))
                    {
                        if (!firePattern.TryFire(rifle.Magazine, Time.time)) break;
                        playerHealth.ApplyWeaponHit(hit, WeaponState.BulletDamage, rifle.Magazine.LastFiredRound.AmmoTier);
                        if (shotSound) gunAudio.PlayOneShot(shotSound);
                        flashUntil = Time.time + .08f;
                        shotFlash.enabled = true;
                        ShotFired?.Invoke();
                    }
                    else firePattern.Interrupt(Time.time);
                    break;
                case GuardState.Investigate:
                    bool foundPath = WalkTo(Brain.LastSeen);
                    Brain.Investigate(Arrived(), foundPath, Time.deltaTime);
                    break;
            }
        }

        bool HitsPlayer(Vector3 origin, Vector3 chest, out RaycastHit hit)
        {
            Vector3 delta = chest - origin;
            // The player's controller is on Ignore Raycast to avoid blocking their own shots.
            return Physics.Raycast(origin, delta.normalized, out hit, delta.magnitude + .05f,
                shotMask, QueryTriggerInteraction.Ignore) && hit.collider == target;
        }

        bool Arrived() => hasDestination && !agent.pathPending &&
            Vector3.Distance(transform.position, destination) <= agent.stoppingDistance + .25f;

        bool WalkTo(Vector3 goal)
        {
            agent.isStopped = false;
            if (hasDestination && ((destination - goal).sqrMagnitude < .16f || Time.time < repath))
                return true;
            repath = Time.time + .25f;
            if (NavMesh.SamplePosition(goal, out var sample, 1.2f, agent.areaMask)
                && agent.CalculatePath(sample.position, path) && path.status == NavMeshPathStatus.PathComplete
                && agent.SetPath(path))
            {
                destination = sample.position;
                hasDestination = true;
                return true;
            }
            agent.ResetPath();
            hasDestination = false;
            return false;
        }
    }
}
