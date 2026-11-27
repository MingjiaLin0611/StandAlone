namespace Nightfall
{
    // Selecting and rotating only change the preview. The grid owns the item until placement succeeds.
    public sealed class InventorySelection
    {
        readonly GridInventory backpack;
        readonly LootContents container;
        readonly WearableLoadout equipment;

        public GridItem Item { get; private set; }
        public bool Rotated { get; private set; }
        public int GrabX { get; private set; }
        public int GrabY { get; private set; }

        public InventorySelection(GridInventory backpack, LootContents container = null, WearableLoadout equipment = null)
        {
            this.backpack = backpack ?? throw new System.ArgumentNullException(nameof(backpack));
            this.container = container;
            this.equipment = equipment;
        }

        bool Contains(GridInventory grid)
        {
            return grid != null && (grid == backpack || grid == container?.Grid ||
                grid == equipment?.Get(WearableSlot.ChestRig)?.Contents ||
                grid == equipment?.Get(WearableSlot.Backpack)?.Contents);
        }

        public bool SelectAt(GridInventory grid, int x, int y)
        {
            var item = Contains(grid) ? grid.At(x, y) : null;
            if (item == null || !item.Revealed) return false;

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
            return container != null && grid == container.Grid && !container.Search.Complete;
        }

        bool CanTarget(GridInventory grid)
        {
            return Item != null && Contains(Item.Owner) && Contains(grid) && !WaitingForSearch(grid);
        }

        public bool CanPlace(GridInventory grid, int x, int y)
        {
            return CanTarget(grid) && grid.CanPlace(Item, x, y, Rotated);
        }

        public bool TryPlace(GridInventory grid, int x, int y)
        {
            if (!CanTarget(grid) || !grid.TryPlace(Item, x, y, Rotated)) return false;
            Cancel();
            return true;
        }

        public bool TryEquip()
        {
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
