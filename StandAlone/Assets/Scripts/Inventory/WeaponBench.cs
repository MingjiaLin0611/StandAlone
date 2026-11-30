using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public sealed class WeaponBench
    {
        readonly GridInventory pockets;
        readonly WearableLoadout worn;
        readonly WeaponLoadout loadout;
        IEnumerable<GridInventory> Storage => worn.CarriedGrids(pockets);

        public WeaponBench(GridInventory pockets, WearableLoadout worn, WeaponLoadout loadout)
        {
            this.pockets = pockets ?? throw new ArgumentNullException(nameof(pockets));
            this.worn = worn ?? throw new ArgumentNullException(nameof(worn));
            this.loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
        }

        public IEnumerable<GridItem> Weapons
        {
            get
            {
                var equipped = new[] { loadout.Get(CarrySlot.Primary), loadout.Get(CarrySlot.Secondary),
                    loadout.Get(CarrySlot.Sidearm), loadout.Reserve };
                return equipped.Concat(Storage.SelectMany(grid => grid.Items)).Where(IsFirearm);
            }
        }

        public IEnumerable<GridItem> Parts => Storage.SelectMany(grid => grid.Items)
            .Where(item => item.Revealed && SlotFor(item.Data).HasValue);

        static bool IsFirearm(GridItem item) => item != null && item.Revealed && item.Data.MagazineCapacity > 0;

        public static WeaponPartSlot? SlotFor(ItemData data) => data?.Id switch
        {
            "weapon_grip" => WeaponPartSlot.Grip,
            "weapon_charm" => WeaponPartSlot.Charm,
            _ => null
        };

        public static bool Supports(GridItem gun, WeaponPartSlot slot)
        {
            if (!IsFirearm(gun)) return false;
            if (slot == WeaponPartSlot.Charm) return true;
            return slot == WeaponPartSlot.Grip && gun.Data.Weapon != CarriedWeapon.Sidearm;
        }

        bool Carried(GridItem gun) => IsFirearm(gun) && gun.Owner != null &&
            (gun.Owner.WeaponLoadout == loadout || Storage.Contains(gun.Owner));

        public bool CanInstall(GridItem gun, GridItem part)
        {
            var slot = SlotFor(part?.Data);
            return slot.HasValue && part.Revealed && part.MountedOn == null && Storage.Contains(part.Owner)
                && Carried(gun) && Supports(gun, slot.Value) && gun.Part(slot.Value) == null;
        }

        public bool TryInstall(GridItem gun, GridItem part)
        {
            if (!CanInstall(gun, part)) return false;
            part.Owner.Remove(part);
            gun.SetPart(SlotFor(part.Data).Value, part);
            return true;
        }

        public bool CanRemove(GridItem gun, WeaponPartSlot slot)
            => FindReturnSpace(gun, slot, out _, out _, out _, out _);

        public bool TryRemove(GridItem gun, WeaponPartSlot slot)
        {
            if (!FindReturnSpace(gun, slot, out var grid, out int x, out int y, out bool rotated)) return false;
            var part = gun.Part(slot);
            gun.SetPart(slot, null);
            grid.CommitPlacement(part, x, y, rotated);
            return true;
        }

        bool FindReturnSpace(GridItem gun, WeaponPartSlot slot, out GridInventory destination,
            out int x, out int y, out bool rotated)
        {
            destination = null;
            x = y = 0;
            rotated = false;
            var part = gun?.Part(slot);
            if (part == null || !Carried(gun)) return false;
            foreach (var grid in Storage)
            {
                if (!grid.FindSpace(part, null, out x, out y, out rotated)) continue;
                destination = grid;
                return true;
            }
            return false;
        }
    }
}
