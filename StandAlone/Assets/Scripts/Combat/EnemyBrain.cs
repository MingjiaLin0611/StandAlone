using UnityEngine;

namespace Nightfall
{
    public enum GuardState { Patrol, Engage, Investigate }

    public sealed class EnemyBrain
    {
        public GuardState State { get; private set; }
        public Vector3 LastSeen { get; private set; }
        float visibleTime;
        float searchTime;

        public void Observe(bool visible, Vector3 observedPosition, float delta)
        {
            if (visible)
            {
                visibleTime += delta;
                if (State != GuardState.Patrol || visibleTime >= .4f)
                {
                    LastSeen = observedPosition;
                    State = GuardState.Engage;
                    searchTime = 0f;
                }
                return;
            }

            visibleTime = 0f;
            if (State == GuardState.Engage) State = GuardState.Investigate;
        }

        public void Investigate(bool arrived, bool reachable, float delta)
        {
            if (State != GuardState.Investigate) return;
            if (arrived) searchTime += delta;
            if (!reachable || searchTime >= 1.5f) State = GuardState.Patrol;
        }
    }
}
