using System.Collections.Generic;

namespace Nightfall
{
    public sealed class PlayerInventory
    {
        public GridInventory Pockets { get; internal set; } = new GridInventory(4, 1);
        public WearableLoadout Equipment { get; internal set; } = new WearableLoadout();
        public WeaponLoadout Weapons { get; internal set; } = new WeaponLoadout();
        public HideoutStorage Storage { get; internal set; } = new HideoutStorage();
        // Paid installations, including completed ones. UTC lets work finish while offline.
        internal readonly Dictionary<string, long> InstallationFinishUtc = new Dictionary<string, long>();
    }

    public static class InventorySession
    {
        internal static PlayerInventory Current { get; set; } = new PlayerInventory();
        public static GridInventory Backpack { get => Current.Pockets; private set => Current.Pockets = value; }
        public static WearableLoadout Equipment { get => Current.Equipment; private set => Current.Equipment = value; }
        public static WeaponLoadout Weapons { get => Current.Weapons; private set => Current.Weapons = value; }
        public static HideoutStorage HideoutStorage { get => Current.Storage; private set => Current.Storage = value; }

#if UNITY_5_3_OR_NEWER
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        static void Reset() => Current = new PlayerInventory();
    }
}
