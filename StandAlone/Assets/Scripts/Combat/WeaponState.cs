using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public sealed class WeaponHandling
    {
        public readonly int Rpm;
        public readonly bool Automatic;
        public readonly float RecoilScale;
        readonly float reload, emptyReload;

        WeaponHandling(int rpm, bool automatic, float recoilScale, float reload, float emptyReload)
        {
            Rpm = rpm;
            Automatic = automatic;
            RecoilScale = recoilScale;
            this.reload = reload;
            this.emptyReload = emptyReload;
        }

        static readonly WeaponHandling m4 = new WeaponHandling(850, true, 1f, 2.8f, 3.8636f);
        static readonly WeaponHandling ak = new WeaponHandling(750, true, 1.15f, 3.2857f, 3.9f);
        static readonly WeaponHandling spear = new WeaponHandling(750, true, 1.35f, 3.6044f, 3.7247f);
        static readonly WeaponHandling pistol = new WeaponHandling(180, false, .7f, 1.45f, 1.75f);

        public static WeaponHandling For(CarriedWeapon weapon)
        {
            switch (weapon)
            {
                case CarriedWeapon.M4A1: return m4;
                case CarriedWeapon.Akmn: return ak;
                case CarriedWeapon.McxSpear: return spear;
                case CarriedWeapon.Sidearm: return pistol;
                default: throw new ArgumentOutOfRangeException(nameof(weapon));
            }
        }

        public float ReloadDuration(bool empty) => empty ? emptyReload : reload;
    }

    public sealed class WeaponState
    {
        public const float BulletDamage = 20f;
        public const int Capacity = 30;
        public const int RoundsPerMinute = 850;
        public const float ShotInterval = 60f / RoundsPerMinute;
        public const float ReloadSeconds = 1.6f;
        readonly Queue<ItemData> magazine;
        WeaponCarry reloadHolder;
        public AmmoFamily Family { get; }
        public int MagazineCapacity { get; }
        public int Rounds => magazine.Count;
        public WeaponHandling Handling { get; }
        bool semiPressConsumed;
        internal bool AwaitingSprintShot => !float.IsNegativeInfinity(sprintFireReadyAt);
        public ItemData LastFiredRound { get; private set; }
        public int AvailableRounds(WeaponCarry holder)
        {
            if (holder == null || !holder.Holds(this)) return 0;
            return CountRounds(holder.Pockets) +
                CountRounds(holder.Equipment.Get(WearableSlot.ChestRig)?.Contents) +
                CountRounds(holder.Equipment.Get(WearableSlot.Backpack)?.Contents);
        }

        public WeaponState(AmmoFamily family = AmmoFamily.Nato556, int capacity = Capacity,
            CarriedWeapon weapon = CarriedWeapon.M4A1)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Handling = WeaponHandling.For(weapon);
            Family = family;
            MagazineCapacity = capacity;
            var initialRound = ItemCatalog.Ammunition.First(item => item.Family == family && item.AmmoTier == 1);
            magazine = new Queue<ItemData>(Enumerable.Repeat(initialRound, capacity));
        }

        internal string[] SavedRounds() => magazine.Select(round => round.Id).ToArray();

        internal void RestoreRounds(ItemData[] rounds)
        {
            magazine.Clear();
            foreach (var round in rounds) magazine.Enqueue(round);
        }

        bool CanLoad(GridItem item) => item.Revealed && item.Data.Family == Family && item.AmmoCount > 0;

        int CountRounds(GridInventory grid)
        {
            if (grid == null) return 0;
            int count = 0;
            for (int i = 0; i < grid.Items.Count; i++)
            {
                var stack = grid.Items[i];
                if (CanLoad(stack)) count += stack.AmmoCount;
            }
            return count;
        }

        IEnumerable<GridItem> CompatibleStacks(WeaponCarry holder) =>
            holder.Equipment.CarriedGrids(holder.Pockets).SelectMany(grid => grid.Items).Where(CanLoad);

        public bool IsReloading => reloadHolder != null;
        float nextShot, reloadEnd;
        const float SprintFireDelay = .5f;
        float sprintFireReadyAt = float.NegativeInfinity;

        // Only the loaded rounds travel with the item. Deadlines belong to the wielding scene's clock.
        internal void EndUse()
        {
            CancelReload();
            ReleaseTrigger();
            nextShot = 0;
        }

        public void BeginSprintFireDelay(float now) => sprintFireReadyAt = now + SprintFireDelay;
        public void ReleaseTrigger()
        {
            sprintFireReadyAt = float.NegativeInfinity;
            semiPressConsumed = false;
        }

        public bool TryFireInput(float now, float heldFrameSeconds)
        {
            if (Handling.Automatic) return TryFire(now, heldFrameSeconds);
            if (semiPressConsumed || now < sprintFireReadyAt) return false;
            // Even an early click consumes this press; holding it cannot queue a later shot.
            semiPressConsumed = true;
            return TryFire(now);
        }

        public bool TryFire(float now) => TryFire(now, 0f);

        public bool TryFire(float now, float heldFrameSeconds)
        {
            float earliestShot = System.Math.Max(nextShot, sprintFireReadyAt);
            if (IsReloading || Rounds <= 0 || now < earliestShot) return false;
            // Preserve the scheduled beat across frames, but only for time the trigger was held.
            float shotTime = System.Math.Max(earliestShot, now - heldFrameSeconds);
            nextShot = shotTime + 60f / Handling.Rpm;
            LastFiredRound = magazine.Dequeue();
            return true;
        }
        public bool BeginReload(WeaponCarry holder, float now) => BeginReload(holder, now, Handling.ReloadDuration(Rounds == 0));

        public bool BeginReload(WeaponCarry holder, float now, float duration)
        {
            if (IsReloading || Rounds == MagazineCapacity || AvailableRounds(holder) == 0) return false;
            reloadHolder = holder;
            reloadEnd = now + duration;
            return true;
        }
        public void CancelReload() => reloadHolder = null;

        public void Tick(float now)
        {
            if (!IsReloading || now < reloadEnd) return;
            var holder = reloadHolder;
            CancelReload();
            if (!holder.Holds(this)) return;
            // Recheck what is still carried at completion. Removing an empty stack changes its grid.
            foreach (var stack in CompatibleStacks(holder).ToArray())
            {
                int count = Math.Min(MagazineCapacity - Rounds, stack.AmmoCount);
                for (int i = 0; i < count; i++) magazine.Enqueue(stack.Data);
                stack.AmmoCount -= count;
                if (stack.AmmoCount == 0) stack.Owner.Remove(stack);
                if (Rounds == MagazineCapacity) break;
            }
        }
    }
}
