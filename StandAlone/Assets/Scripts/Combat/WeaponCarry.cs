namespace Nightfall
{
    public enum CarrySlot { Unarmed, Primary, Secondary, Sidearm, Melee }
    public enum CarriedWeapon { None, M4A1, Akmn, McxSpear, Sidearm, Knife }

    public sealed class WeaponCarry
    {
        enum Phase { Ready, Holstering, Drawing }
        Phase phase;
        CarrySlot destination;
        CarriedWeapon pendingWeapon;
        readonly CarriedWeapon[] slots =
        {
            CarriedWeapon.None, CarriedWeapon.M4A1, CarriedWeapon.Akmn,
            CarriedWeapon.Sidearm, CarriedWeapon.Knife
        };

        public CarrySlot Active { get; private set; }
        public bool IsSwitching => phase != Phase.Ready;
        public bool IsHolstering => phase == Phase.Holstering;

        public WeaponCarry(bool hasPrimary = true)
        {
            if (hasPrimary) Active = CarrySlot.Primary;
            else slots[(int)CarrySlot.Primary] = CarriedWeapon.None;
        }

        public CarriedWeapon Get(CarrySlot slot) => (uint)slot < (uint)slots.Length
            ? slots[(int)slot] : CarriedWeapon.None;

        public bool Select(CarrySlot slot, bool swapSecondary = false)
        {
            var target = Get(slot);
            if (IsSwitching || (slot != CarrySlot.Unarmed && target == CarriedWeapon.None)) return false;
            if (swapSecondary && slot == CarrySlot.Secondary)
                target = target == CarriedWeapon.Akmn ? CarriedWeapon.McxSpear : CarriedWeapon.Akmn;
            if (target == Get(Active)) return false;
            destination = slot;
            pendingWeapon = target;
            phase = Phase.Holstering;
            return true;
        }

        public void Handoff()
        {
            if (!IsHolstering) return;
            Active = destination;
            slots[(int)Active] = pendingWeapon;
            phase = Active == CarrySlot.Unarmed ? Phase.Ready : Phase.Drawing;
        }

        public void FinishDraw()
        {
            if (phase == Phase.Drawing) phase = Phase.Ready;
        }
    }
}
