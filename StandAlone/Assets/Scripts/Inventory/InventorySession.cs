namespace Nightfall
{
    public static class InventorySession
    {
        public static GridInventory Backpack { get; private set; } = new GridInventory(4, 1);
        public static WearableLoadout Equipment { get; private set; } = new WearableLoadout();
        public static WeaponLoadout Weapons { get; private set; } = new WeaponLoadout();
        public static HideoutStorage HideoutStorage { get; private set; } = new HideoutStorage();

#if UNITY_5_3_OR_NEWER
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        static void Reset()
        {
            Backpack = new GridInventory(4, 1);
            Equipment = new WearableLoadout();
            Weapons = new WeaponLoadout();
            HideoutStorage = new HideoutStorage();
        }
    }
}
