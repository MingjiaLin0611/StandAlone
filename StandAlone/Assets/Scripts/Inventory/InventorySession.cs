namespace Nightfall
{
    public static class InventorySession
    {
        public static GridInventory Backpack { get; private set; } = new GridInventory(4, 1);
        public static WearableLoadout Equipment { get; private set; } = new WearableLoadout();

#if UNITY_5_3_OR_NEWER
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        static void Reset()
        {
            Backpack = new GridInventory(4, 1);
            Equipment = new WearableLoadout();
        }
    }
}
