using UnityEngine;

namespace Nightfall
{
    public static class InventorySession
    {
        public static GridInventory Backpack { get; private set; } = new GridInventory(4, 1);
        public static WearableLoadout Equipment { get; private set; } = new WearableLoadout();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Backpack = new GridInventory(4, 1);
            Equipment = new WearableLoadout();
        }
    }
}
