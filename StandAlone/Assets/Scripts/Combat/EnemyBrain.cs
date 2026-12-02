using UnityEngine;

namespace Nightfall
{
    public enum GuardState { Patrol, Engage, Investigate }

    public sealed class EnemyBrain
    {
        public GuardState State { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        float visibleTime;
        float searchTime;
        bool playerNearby;

        public void Observe(bool visible, Vector3 observedPosition, float delta, bool nearby = false)
        {
            playerNearby = nearby;
            visibleTime = visible ? visibleTime + delta : 0f;
            if (!visible && !nearby)
            {
                if (State == GuardState.Engage) State = GuardState.Investigate;
                return;
            }
            if (!nearby && State == GuardState.Patrol && visibleTime < .4f) return;

            LastKnownPosition = observedPosition;
            State = visible ? GuardState.Engage : GuardState.Investigate;
            searchTime = 0f;
        }

        public void Investigate(bool arrived, bool reachable, float delta)
        {
            if (State != GuardState.Investigate || playerNearby) return;
            if (arrived) searchTime += delta;
            if (!reachable || searchTime >= 1.5f) State = GuardState.Patrol;
        }
    }
}
