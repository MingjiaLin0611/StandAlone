namespace Nightfall
{
    // Selecting and rotating only change the preview. The grid owns the item until placement succeeds.
    public sealed class InventorySelection
    {
        readonly GridInventory backpack;
        readonly LootContents container;
        readonly WearableLoadout equipment;
        readonly WeaponLoadout weapons;
        readonly System.Func<bool> switching;

        public GridItem Item { get; private set; }
        public bool Rotated { get; private set; }
        public int GrabX { get; private set; }
        public int GrabY { get; private set; }

        public InventorySelection(GridInventory backpack, LootContents container = null, WearableLoadout equipment = null,
            WeaponLoadout weapons = null, System.Func<bool> switching = null)
        {
            this.backpack = backpack ?? throw new System.ArgumentNullException(nameof(backpack));
            this.container = container;
            this.equipment = equipment;
            this.weapons = weapons;
            this.switching = switching;
        }

        bool Contains(GridInventory grid)
        {
            return grid != null && (grid == backpack || container?.Contains(grid) == true || IsWeaponSlot(grid) ||
                grid == equipment?.Get(WearableSlot.ChestRig)?.Contents ||
                grid == equipment?.Get(WearableSlot.Backpack)?.Contents);
        }

        public bool IsWeaponSlot(GridInventory grid)
        {
            return weapons != null && grid?.WeaponLoadout == weapons && weapons.Grid(grid.WeaponSlot) == grid;
        }

        public bool SelectAt(GridInventory grid, int x, int y)
        {
            var item = Contains(grid) ? grid.At(x, y) : null;
            if (item == null || !item.FullySearched) return false;

            Item = item;
            Rotated = item.Rotated;
            GrabX = x - item.X;
            GrabY = y - item.Y;
            return true;
        }

        public void Rotate()
        {
            if (Item == null) return;

            // The icon has two orientations (0 and -90 degrees). Use the inverse
            // transform when returning to upright so the same pixel stays under the cursor.
            int oldX = GrabX;
            GrabX = Rotated ? GrabY : Item.Data.Height - 1 - GrabY;
            GrabY = Rotated ? Item.Data.Height - 1 - oldX : oldX;
            Rotated = !Rotated;
        }

        public bool WaitingForSearch(GridInventory grid)
        {
            return container?.Contains(grid) == true && !container.Search.Complete;
        }

        public bool PlacementWaitsForSearch(GridInventory grid)
        {
            return WaitingForSearch(grid) || (Item != null && WaitingForSearch(Item.Owner) &&
                IsWeaponSlot(grid) && grid.Items.Count != 0);
        }

        bool CanTarget(GridInventory grid)
        {
            if (Item == null || !Contains(Item.Owner) || !Contains(grid) || PlacementWaitsForSearch(grid)) return false;
            return (!IsWeaponSlot(Item.Owner) && !IsWeaponSlot(grid)) || switching?.Invoke() != true;
        }

        public bool CanPlace(GridInventory grid, int x, int y)
        {
            if (!CanTarget(grid)) return false;
            if (IsWeaponSlot(grid)) return weapons.CanMove(Item, grid, 0, 0, false);
            return grid.CanPlace(Item, x, y, Rotated);
        }

        public bool TryPlace(GridInventory grid, int x, int y)
        {
            if (!CanTarget(grid)) return false;
            bool placed = IsWeaponSlot(grid) ? weapons.TryMove(Item, grid, 0, 0, false) : grid.TryPlace(Item, x, y, Rotated);
            if (!placed) return false;
            Cancel();
            return true;
        }

        public bool TryEquip()
        {
            if (weapons != null && Item != null && Item.Data.Weapon != CarriedWeapon.None)
            {
                if (IsWeaponSlot(Item.Owner)) return false;
                return TryPlace(weapons.Grid(WeaponLoadout.PreferredSlot(Item.Data.Weapon)), 0, 0);
            }
            if (equipment == null || Item == null || !Contains(Item.Owner) || !equipment.TryEquip(Item)) return false;
            Cancel();
            return true;
        }

        public bool Cancel()
        {
            if (Item == null) return false;
            Item = null;
            return true;
        }
    }
}
