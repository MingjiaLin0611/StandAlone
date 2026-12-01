namespace Nightfall
{
    public enum CarrySlot { Unarmed, Primary, Secondary, Sidearm, Melee }
    public enum CarriedWeapon { None, M4A1, Akmn, McxSpear, Sidearm, Knife }

    public sealed class WeaponCarry
    {
        enum Phase { Ready, Holstering, Drawing, DrawingFromInventory }
        Phase phase;
        CarrySlot destination;
        bool swapReserve;
        readonly WeaponLoadout loadout;

        public CarrySlot Active { get; private set; }
        public GridItem HeldItem { get; private set; }
        public bool IsSwitching => phase != Phase.Ready;
        public bool IsSlotSelectionPending => phase == Phase.Holstering || phase == Phase.Drawing;
        public bool IsHolstering => phase == Phase.Holstering;

        internal GridInventory Pockets { get; }
        internal WearableLoadout Equipment { get; }

        internal bool Holds(WeaponState magazine) =>
            !IsSwitching && HeldItem != null && HeldItem == loadout.Get(Active) && HeldItem.Magazine == magazine;

        public WeaponCarry(WeaponLoadout loadout, GridInventory pockets, WearableLoadout equipment)
        {
            this.loadout = loadout ?? throw new System.ArgumentNullException(nameof(loadout));
            Pockets = pockets ?? throw new System.ArgumentNullException(nameof(pockets));
            Equipment = equipment ?? throw new System.ArgumentNullException(nameof(equipment));
            SetActive(CarrySlot.Primary);
        }

        void SetActive(CarrySlot slot)
        {
            HeldItem = slot == CarrySlot.Unarmed ? null : loadout.Get(slot);
            Active = HeldItem == null ? CarrySlot.Unarmed : slot;
        }

        public bool Select(CarrySlot slot, bool swapSecondary = false)
        {
            if (IsSwitching || (swapSecondary && slot != CarrySlot.Secondary)) return false;
            if (swapSecondary)
            {
                if (loadout.Reserve == null && loadout.Get(slot) == null) return false;
            }
            else if (slot == Active || (slot != CarrySlot.Unarmed && loadout.Get(slot) == null)) return false;
            HeldItem?.CancelReload();
            destination = slot;
            swapReserve = swapSecondary;
            phase = Phase.Holstering;
            return true;
        }

        public void Handoff()
        {
            if (!IsHolstering) return;
            if (swapReserve) loadout.SwapSecondaryReserve();
            SetActive(destination);
            phase = HeldItem == null ? Phase.Ready : Phase.Drawing;
        }

        // Inventory transfers can replace the active instance even when its model is unchanged.
        public bool RefreshHeldItem()
        {
            if (IsHolstering || Active == CarrySlot.Unarmed || HeldItem == loadout.Get(Active)) return false;
            SetActive(Active);
            phase = HeldItem == null ? Phase.Ready : Phase.DrawingFromInventory;
            return true;
        }

        public void FinishDraw()
        {
            if (phase == Phase.Drawing || phase == Phase.DrawingFromInventory) phase = Phase.Ready;
        }
    }
}
