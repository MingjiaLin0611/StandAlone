using System;
using System.Collections.Generic;

namespace Nightfall
{
    public sealed class GridItem
    {
        public ItemData Data { get; }
        public bool Revealed { get; internal set; }
        public GridInventory Owner { get; internal set; }
        public GridInventory Contents { get; }
        public WearableLoadout EquippedBy { get; internal set; }
        public int MaxDurability => Data.Slot.HasValue ? 100 : 0;
        float durability;
        public float Durability
        {
            get => durability;
            set => durability = float.IsNaN(value) ? 0 : Math.Max(0, Math.Min(MaxDurability, value));
        }
        public int AmmoCount { get; internal set; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool Rotated { get; internal set; }
        public int Width => Data.WidthAt(Rotated);
        public int Height => Data.HeightAt(Rotated);

        public GridItem(ItemData data, bool revealed = true, int ammoCount = 30)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Revealed = revealed;
            if (data.Family != AmmoFamily.None && (ammoCount < 1 || ammoCount > 30))
                throw new ArgumentOutOfRangeException(nameof(ammoCount));
            AmmoCount = data.Family == AmmoFamily.None ? 0 : ammoCount;
            if (data.StorageWidth > 0)
                Contents = new GridInventory(data.StorageWidth, data.StorageHeight, this);
            durability = MaxDurability;
        }
    }

    public sealed class GridInventory
    {
        readonly List<GridItem> items = new List<GridItem>();
        public IReadOnlyList<GridItem> Items { get; }
        public int Width { get; }
        public int Height { get; }
        public int OccupiedCells
        {
            get
            {
                int count = 0;
                foreach (var item in items) count += item.Width * item.Height;
                return count;
            }
        }

        readonly GridItem containerItem;
        readonly int maxItems;

        public GridInventory(int width, int height) : this(width, height, null) { }

        internal GridInventory(int width, int height, GridItem containerItem, int maxItems = int.MaxValue)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
            this.containerItem = containerItem;
            this.maxItems = maxItems;
            Width = width;
            Height = height;
            Items = items.AsReadOnly();
        }

        public GridItem At(int x, int y)
        {
            foreach (var item in items)
            {
                if (x >= item.X && x < item.X + item.Width && y >= item.Y && y < item.Y + item.Height)
                    return item;
            }
            return null;
        }

        public bool CanPlace(GridItem item, int x, int y, bool rotated)
        {
            return item != null && item.EquippedBy == null && (item.Owner == null || item.Revealed)
                && CanReceive(item, null) && Fits(item, x, y, rotated, null);
        }

        // During an equipment swap the incoming item will leave its grid before the outgoing one is stored.
        bool CanReceive(GridItem item, GridItem incoming)
        {
            if (item.Data.Family != AmmoFamily.None && item.AmmoCount <= 0) return false;
            if (items.Count >= maxItems && item.Owner != this && incoming?.Owner != this) return false;
            for (var parent = containerItem; parent != null; parent = parent.Owner?.containerItem)
            {
                if (parent == item || !parent.Revealed) return false;
                if (parent == incoming) break;
            }
            return true;
        }

        bool Fits(GridItem item, int x, int y, bool rotated, GridItem vacating)
        {
            int width = item.Data.WidthAt(rotated);
            int height = item.Data.HeightAt(rotated);
            if (x < 0 || y < 0 || x > Width - width || y > Height - height) return false;

            foreach (var other in items)
            {
                if (other != item && other != vacating && x < other.X + other.Width && x + width > other.X &&
                    y < other.Y + other.Height && y + height > other.Y)
                    return false;
            }
            return true;
        }

        public bool TryPlace(GridItem item, int x, int y, bool rotated)
        {
            if (!CanPlace(item, x, y, rotated)) return false;
            CommitPlacement(item, x, y, rotated);
            return true;
        }

        internal void Remove(GridItem item)
        {
            items.Remove(item);
            item.Owner = null;
        }

        internal void CommitPlacement(GridItem item, int x, int y, bool rotated)
        {
            if (item.Owner != this)
            {
                item.Owner?.Remove(item);
                items.Add(item);
                item.Owner = this;
            }
            item.X = x;
            item.Y = y;
            item.Rotated = rotated;
        }

        public bool TryPack(GridItem item)
        {
            if (item == null || item.EquippedBy != null || (item.Owner != null && !item.Revealed)) return false;
            if (!FindSpace(item, null, out int x, out int y, out bool rotated)) return false;
            CommitPlacement(item, x, y, rotated);
            return true;
        }

        internal bool FindSpace(GridItem item, GridItem vacating, out int x, out int y, out bool rotated)
        {
            x = y = 0;
            rotated = false;
            if (!CanReceive(item, vacating)) return false;
            for (int orientation = 0; orientation < 2; orientation++)
            {
                rotated = orientation == 1;
                for (y = 0; y <= Height - item.Data.HeightAt(rotated); y++)
                    for (x = 0; x <= Width - item.Data.WidthAt(rotated); x++)
                        if (Fits(item, x, y, rotated, vacating)) return true;
            }
            return false;
        }
    }
}
