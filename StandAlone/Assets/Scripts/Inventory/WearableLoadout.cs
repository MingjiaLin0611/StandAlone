using System.Collections.Generic;

namespace Nightfall
{
    public sealed class WearableLoadout
    {
        public const int SlotCount = (int)WearableSlot.Helmet + 1;
        readonly GridItem[] equipped = new GridItem[SlotCount];

        public GridItem Get(WearableSlot slot) => equipped[(int)slot];

        public IEnumerable<GridInventory> CarriedGrids(GridInventory pockets)
        {
            yield return pockets;
            var rig = Get(WearableSlot.ChestRig)?.Contents;
            var pack = Get(WearableSlot.Backpack)?.Contents;
            if (rig != null) yield return rig;
            if (pack != null) yield return pack;
        }

        public bool TryEquip(GridItem item) => TryEquip(item, item?.Owner);

        // Unplaced items can be supplied by character setup with an explicit return grid.
        // Items selected from a container can only be exchanged with that same container.
        public bool TryEquip(GridItem item, GridInventory returnDestination)
        {
            if (item == null || !item.Data.Slot.HasValue || !item.FullySearched || item.EquippedBy != null)
                return false;

            if (item.Owner != null && returnDestination != null && returnDestination != item.Owner)
                return false;
            returnDestination = item.Owner ?? returnDestination;
            var slot = item.Data.Slot.Value;
            var previous = Get(slot);
            int x = 0, y = 0;
            bool rotated = false;
            if (previous != null && (returnDestination == null ||
                !returnDestination.FindSpace(previous, item, out x, out y, out rotated))) return false;

            item.Owner?.Remove(item);
            if (previous != null)
            {
                previous.EquippedBy = null;
                returnDestination.CommitPlacement(previous, x, y, rotated);
            }
            equipped[(int)slot] = item;
            item.EquippedBy = this;
            return true;
        }

        public bool TryUnequip(WearableSlot slot, GridInventory destination)
        {
            var item = Get(slot);
            if (item == null || destination == null ||
                !destination.FindSpace(item, null, out int x, out int y, out bool rotated)) return false;
            equipped[(int)slot] = null;
            item.EquippedBy = null;
            destination.CommitPlacement(item, x, y, rotated);
            return true;
        }
    }
}
