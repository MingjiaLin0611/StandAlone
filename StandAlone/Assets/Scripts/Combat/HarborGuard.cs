using UnityEngine;
using UnityEngine.AI;

namespace Nightfall
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class HarborGuard : HitPoints
    {
        public CharacterController target;
        public Transform model;
        public Transform muzzle;
        public Vector3[] patrol;
        public SceneView scene;
        public EnemyBrain Brain { get; } = new();
        protected override GridItem Armor => armor;
        readonly GridItem armor = new(ItemCatalog.Get("armor_patrol"));
        NavMeshPath path;
        NavMeshAgent agent;
        HitPoints playerHealth;
        Light shotFlash;
        Vector3 destination;
        bool hasDestination;
        int waypoint;
        float dwell, nextShot, repath, flashUntil;
        GuardState previous;

        void Start()
        {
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
                GetComponent<CapsuleCollider>().enabled = false;
                model.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                model.localPosition = Vector3.up * .24f;
                shotFlash.enabled = false;
                var body = model.gameObject.AddComponent<BoxCollider>();
                body.center = Vector3.up * .85f;
                body.size = new Vector3(.5f, 1.7f, .4f);
                var loot = model.gameObject.AddComponent<LootContainer>();
                loot.SetContents("阵亡南仓守卫", LootContents.FromGuardArmor(armor));
                enabled = false;
                return;
            }

            shotFlash.enabled = Time.time < flashUntil;
            if (!agent.isOnNavMesh) return;
            if (scene.IsPaused)
            {
                agent.isStopped = true;
                return;
            }

            if (!playerHealth) playerHealth = target.GetComponent<HitPoints>();
            var chest = target.bounds.center + Vector3.up * (target.height * .18f);
            var eye = transform.position + Vector3.up * 1.56f;
            var sight = chest - eye;
            bool visible = playerHealth && playerHealth.Current > 0f && sight.sqrMagnitude <= 24f * 24f
                && Vector3.Angle(transform.forward, sight) <= 60f && HitsPlayer(eye, chest);
            Brain.Observe(visible, visible ? target.transform.position : default, Time.deltaTime);
            if (previous != Brain.State)
            {
                agent.ResetPath();
                hasDestination = false;
                dwell = 0f;
                previous = Brain.State;
            }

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
                        WalkTo(Brain.LastSeen);
                        break;
                    }
                    agent.isStopped = true;
                    var heading = Vector3.ProjectOnPlane(sight, Vector3.up);
                    if (heading.sqrMagnitude > .001f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation,
                            Quaternion.LookRotation(heading), 240f * Time.deltaTime);
                    var breech = transform.position + Vector3.up * muzzle.localPosition.y;
                    if (Time.time >= nextShot && Vector3.Angle(transform.forward, heading) < 10f
                        && !Physics.Linecast(breech, muzzle.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && HitsPlayer(muzzle.position, chest))
                    {
                        playerHealth.ApplyHit(10f, 1);
                        flashUntil = Time.time + .08f;
                        shotFlash.enabled = true;
                        nextShot = Time.time + 1.2f;
                    }
                    break;
                case GuardState.Investigate:
                    bool foundPath = WalkTo(Brain.LastSeen);
                    Brain.Investigate(Arrived(), foundPath, Time.deltaTime);
                    break;
            }
        }

        bool HitsPlayer(Vector3 origin, Vector3 chest)
        {
            Vector3 delta = chest - origin;
            // The player's controller is on Ignore Raycast to avoid blocking their own shots.
            int mask = Physics.DefaultRaycastLayers | (1 << target.gameObject.layer);
            return Physics.Raycast(origin, delta.normalized, out var hit, delta.magnitude + .05f,
                mask, QueryTriggerInteraction.Ignore) && hit.collider == target;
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
