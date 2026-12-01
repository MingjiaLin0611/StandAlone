using System;

namespace Nightfall
{
    public sealed class WeaponLoadout
    {
        public const int Columns = 5;
        public const int Rows = 2;
        readonly GridInventory[] slots = new GridInventory[5];
        readonly GridInventory reserve;
        public event Action Changed;

        public WeaponLoadout()
        {
            slots[(int)CarrySlot.Primary] = StarterSlot(CarrySlot.Primary, "weapon_m4a1");
            slots[(int)CarrySlot.Secondary] = StarterSlot(CarrySlot.Secondary, "weapon_akmn");
            slots[(int)CarrySlot.Sidearm] = StarterSlot(CarrySlot.Sidearm, "weapon_sidearm");
            slots[(int)CarrySlot.Melee] = StarterSlot(CarrySlot.Melee, "weapon_knife");
            reserve = StarterSlot(CarrySlot.Secondary, "weapon_mcx_spear");
        }

        GridInventory StarterSlot(CarrySlot slot, string id)
        {
            var grid = new GridInventory(Columns, Rows, null, 1, this, slot);
            grid.CommitPlacement(new GridItem(ItemCatalog.Get(id)), 0, 0, false);
            return grid;
        }

        public GridInventory Grid(CarrySlot slot) => (uint)slot < slots.Length ? slots[(int)slot] : null;
        public GridItem Get(CarrySlot slot) => Grid(slot)?.At(0, 0);
        internal GridInventory ReserveGrid => reserve;
        public GridItem Reserve => reserve.At(0, 0);

        public static CarrySlot PreferredSlot(CarriedWeapon weapon)
        {
            switch (weapon)
            {
                case CarriedWeapon.M4A1: return CarrySlot.Primary;
                case CarriedWeapon.Akmn:
                case CarriedWeapon.McxSpear: return CarrySlot.Secondary;
                case CarriedWeapon.Sidearm: return CarrySlot.Sidearm;
                case CarriedWeapon.Knife: return CarrySlot.Melee;
                default: return CarrySlot.Unarmed;
            }
        }

        internal static bool Accepts(CarrySlot slot, CarriedWeapon weapon)
        {
            var preferred = PreferredSlot(weapon);
            if (preferred == CarrySlot.Primary || preferred == CarrySlot.Secondary)
                return slot == CarrySlot.Primary || slot == CarrySlot.Secondary;
            return preferred != CarrySlot.Unarmed && preferred == slot;
        }

        public bool SwapSecondaryReserve()
        {
            var standby = Reserve;
            return standby != null ? TryMove(standby, Grid(CarrySlot.Secondary), 0, 0, false)
                : TryMove(Get(CarrySlot.Secondary), reserve, 0, 0, false);
        }

        public bool CanMove(GridItem item, GridInventory target, int x, int y, bool rotated) =>
            Evaluate(item, target, x, y, rotated, out _);

        public bool TryMove(GridItem item, GridInventory target, int x, int y, bool rotated)
        {
            if (!Evaluate(item, target, x, y, rotated, out var displaced)) return false;
            var source = item.Owner;
            if (displaced != null)
            {
                // Both footprints were checked before either instance changes ownership.
                int returnX = item.X, returnY = item.Y;
                bool returnRotation = item.Rotated;
                source.Remove(item);
                source.CommitPlacement(displaced, returnX, returnY, returnRotation);
            }
            target.CommitPlacement(item, x, y, rotated);
            if (source != target && (source?.WeaponLoadout == this || target.WeaponLoadout == this))
                Changed?.Invoke();
            return true;
        }

        bool Evaluate(GridItem item, GridInventory target, int x, int y, bool rotated, out GridItem displaced)
        {
            displaced = null;
            if (item == null || target == null) return false;
            var source = item.Owner;
            if ((source?.WeaponLoadout != null && source.WeaponLoadout != this) ||
                (target.WeaponLoadout != null && target.WeaponLoadout != this)) return false;
            if (source != target && (target.WeaponLoadout == this || source?.WeaponLoadout == this))
            {
                var occupant = target.At(x, y);
                if (occupant != null && occupant.Data.Weapon != CarriedWeapon.None)
                {
                    if (!occupant.Revealed || source == null || occupant.X != x || occupant.Y != y ||
                        !source.CanPlaceReplacing(occupant, item.X, item.Y, item.Rotated, item)) return false;
                    displaced = occupant;
                }
            }
            return target.CanPlaceReplacing(item, x, y, rotated, displaced);
        }
    }
}
