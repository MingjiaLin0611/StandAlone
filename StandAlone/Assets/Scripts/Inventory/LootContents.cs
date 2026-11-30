using System;
using System.Collections.Generic;

namespace Nightfall
{
    public sealed class LootContents
    {
        static readonly string[][] defaultGroups =
        {
            new[] { "battery", "driver", "radio", "drill", "drone" },
            new[] { "tissue", "soap", "meter", "nightvision", "chip" },
            new[] { "matches", "cable", "ssd", "cpu", "archive" },
            new[] { "water", "biscuits", "gpu", "watch", "figure" },
            new[] { "can", "phone", "camera", "lens", "server" },
            new[] { "bandage", "powerbank", "explosive", "secure_drive", "navigation" },
        };

        public const int GroupCount = 6;
        public GridInventory Grid { get; }
        public SearchQueue Search { get; }
        public HumanoidLoot Humanoid { get; }

        LootContents(GridInventory grid, HumanoidLoot humanoid = null, IEnumerable<GridItem> searchOrder = null)
        {
            Grid = grid;
            Humanoid = humanoid;
            Search = new SearchQueue(searchOrder ?? grid.Items);
        }

        internal bool Contains(GridInventory grid) => grid != null && (grid == Grid || Humanoid?.Contains(grid) == true);

        internal static LootContents ForStorage(GridInventory grid) => new LootContents(grid);

        public static LootContents CreateHumanoid(IReadOnlyList<string> itemIds, bool allowsRestrictedLoot = false)
        {
            var body = new HumanoidLoot();
            var items = new List<GridItem>();
            foreach (var id in itemIds)
            {
                var data = ItemCatalog.Get(id);
                if (data.Restricted && !allowsRestrictedLoot)
                    throw new InvalidOperationException($"Restricted loot '{id}' requires a designated source.");
                var item = new GridItem(data, false);
                var grid = data.Slot.HasValue ? body.Wearable(data.Slot.Value) :
                    data.Weapon != CarriedWeapon.None ? body.Weapon(WeaponLoadout.PreferredSlot(data.Weapon)) : body.Pockets;
                if (!grid.TryPack(item)) throw new InvalidOperationException($"'{data.Id}' does not fit its patrol slot.");
                items.Add(item);
            }
            return new LootContents(body.Pockets, body, items);
        }

        public static LootContents Create(int group, IReadOnlyList<string> itemIds = null, bool allowsRestrictedLoot = false)
        {
            var grid = new GridInventory(8, 8);
            var ids = itemIds != null && itemIds.Count > 0
                ? itemIds : defaultGroups[Math.Max(0, Math.Min(group, GroupCount - 1))];
            foreach (string id in ids)
            {
                var data = ItemCatalog.Get(id);
                if (data.Restricted && !allowsRestrictedLoot)
                    throw new InvalidOperationException($"Restricted loot '{id}' requires a designated source.");
                Pack(grid, data);
            }

            return new LootContents(grid);
        }

        internal static LootContents FromGuardWeapon(GridItem weapon)
        {
            var body = new HumanoidLoot();
            weapon.Magazine.EndUse();
            weapon.Revealed = false;
            var grid = body.Weapon(CarrySlot.Primary);
            if (!grid.TryPack(weapon)) throw new InvalidOperationException("Guard weapon does not fit.");
            return new LootContents(body.Pockets, body, grid.Items);
        }

        public static bool TryCreateGroundDrop(WearableLoadout loadout, WearableSlot slot, out LootContents contents)
        {
            contents = null;
            var item = loadout?.Get(slot);
            if (item == null) return false;

            // A smaller ground item can later be exchanged for any larger item in the same slot.
            int width = item.Data.Width;
            int height = item.Data.Height;
            foreach (var definition in ItemCatalog.All)
            {
                if (definition.Slot != slot) continue;
                width = Math.Max(width, definition.Width);
                height = Math.Max(height, definition.Height);
            }
            var grid = new GridInventory(width, height, null, 1);
            if (!loadout.TryUnequip(slot, grid)) return false;
            contents = new LootContents(grid);
            return true;
        }

        static void Pack(GridInventory grid, ItemData data)
        {
            if (!grid.TryPack(new GridItem(data, false)))
                throw new InvalidOperationException($"Loot item '{data.Id}' does not fit in the container.");
        }
    }
}
