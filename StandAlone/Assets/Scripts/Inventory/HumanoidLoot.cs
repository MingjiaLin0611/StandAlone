using System;
using System.Collections.Generic;

namespace Nightfall
{
    public sealed class HumanoidLoot
    {
        public GridInventory Pockets { get; } = new GridInventory(4, 1);
        readonly Dictionary<WearableSlot, GridInventory> wearables = new Dictionary<WearableSlot, GridInventory>();
        readonly Dictionary<CarrySlot, GridInventory> weapons = new Dictionary<CarrySlot, GridInventory>();

        internal HumanoidLoot()
        {
            foreach (WearableSlot slot in Enum.GetValues(typeof(WearableSlot)))
            {
                int width = 2, height = 2;
                foreach (var definition in ItemCatalog.All)
                {
                    if (definition.Slot != slot) continue;
                    width = Math.Max(width, definition.Width);
                    height = Math.Max(height, definition.Height);
                }
                wearables.Add(slot, new GridInventory(width, height, null, 1, accepts: data => data.Slot == slot));
            }
            foreach (var slot in new[] { CarrySlot.Primary, CarrySlot.Secondary, CarrySlot.Sidearm, CarrySlot.Melee })
                weapons.Add(slot, new GridInventory(WeaponLoadout.Columns, WeaponLoadout.Rows, null, 1,
                    accepts: data => WeaponLoadout.Accepts(slot, data.Weapon)));
        }

        public GridInventory Weapon(CarrySlot slot) => weapons[slot];
        public GridInventory Wearable(WearableSlot slot) => wearables[slot];
        public GridItem Worn(WearableSlot slot) => Wearable(slot).Items.Count == 0 ? null : Wearable(slot).Items[0];

        internal bool Contains(GridInventory grid)
        {
            if (grid == null) return false;
            if (grid == Pockets || weapons.ContainsValue(grid) || wearables.ContainsValue(grid)) return true;
            foreach (var slot in wearables.Keys)
            {
                var item = Worn(slot);
                if (item?.Revealed == true && grid == item.Contents) return true;
            }
            return false;
        }
    }
}
