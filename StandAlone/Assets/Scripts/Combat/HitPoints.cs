using UnityEngine;

namespace Nightfall
{
    [DisallowMultipleComponent]
    public class HitPoints : MonoBehaviour
    {
        readonly HitPointState state = new HitPointState();
        public float Current => state.Current;
        protected virtual GridItem Armor => InventorySession.Equipment.Get(WearableSlot.Armor);

        public void ApplyHit(float damage, int roundLevel) => state.ApplyHit(damage, roundLevel, Armor);
    }
}
