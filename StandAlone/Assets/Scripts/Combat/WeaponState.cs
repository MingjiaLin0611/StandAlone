using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public sealed class WeaponState
    {
        public const int Capacity = 30;
        public const int RoundsPerMinute = 850;
        public const float ShotInterval = 60f / RoundsPerMinute;
        public const float ReloadSeconds = 1.6f;
        readonly Queue<ItemData> magazine;
        readonly GridInventory pockets;
        readonly WearableLoadout equipment;
        public AmmoFamily Family { get; }
        public int MagazineCapacity { get; }
        public int Rounds => magazine.Count;
        public ItemData LastFiredRound { get; private set; }
        public int AvailableRounds => CountRounds(pockets) +
            CountRounds(equipment.Get(WearableSlot.ChestRig)?.Contents) +
            CountRounds(equipment.Get(WearableSlot.Backpack)?.Contents);

        public WeaponState(AmmoFamily family = AmmoFamily.Nato556, int capacity = Capacity)
            : this(family, capacity, InventorySession.Backpack, InventorySession.Equipment) { }

        public WeaponState(AmmoFamily family, int capacity, GridInventory pockets, WearableLoadout equipment)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Family = family;
            MagazineCapacity = capacity;
            this.pockets = pockets ?? throw new ArgumentNullException(nameof(pockets));
            this.equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            var initialRound = ItemCatalog.Ammunition.First(item => item.Family == family && item.AmmoTier == 1);
            magazine = new Queue<ItemData>(Enumerable.Repeat(initialRound, capacity));
        }

        IEnumerable<GridInventory> CarriedGrids()
        {
            yield return pockets;
            var chest = equipment.Get(WearableSlot.ChestRig)?.Contents;
            var backpack = equipment.Get(WearableSlot.Backpack)?.Contents;
            if (chest != null) yield return chest;
            if (backpack != null) yield return backpack;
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

        IEnumerable<GridItem> CompatibleStacks() => CarriedGrids().SelectMany(grid => grid.Items).Where(CanLoad);

        public bool IsReloading { get; private set; }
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
        public void ReleaseTrigger() => sprintFireReadyAt = float.NegativeInfinity;

        public bool TryFire(float now) => TryFire(now, 0f);

        public bool TryFire(float now, float heldFrameSeconds)
        {
            float earliestShot = System.Math.Max(nextShot, sprintFireReadyAt);
            if (IsReloading || Rounds <= 0 || now < earliestShot) return false;
            // Preserve the scheduled beat across frames, but only for time the trigger was held.
            float shotTime = System.Math.Max(earliestShot, now - heldFrameSeconds);
            nextShot = shotTime + ShotInterval;
            LastFiredRound = magazine.Dequeue();
            return true;
        }
        public bool BeginReload(float now, float duration = ReloadSeconds)
        {
            if (IsReloading || Rounds == MagazineCapacity || AvailableRounds == 0) return false;
            IsReloading = true; reloadEnd = now + duration; return true;
        }
        public void CancelReload() => IsReloading = false;

        public void Tick(float now)
        {
            if (!IsReloading || now < reloadEnd) return;
            IsReloading = false;
            // Recheck what is still carried at completion. Removing an empty stack changes its grid.
            foreach (var stack in CompatibleStacks().ToArray())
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
