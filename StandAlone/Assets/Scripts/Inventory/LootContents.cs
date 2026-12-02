using System;
using System.Collections.Generic;
using System.Linq;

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

        static readonly string[] guardProvisions = { "water", "can", "biscuits", "beans", "bread", "juice", "soda" };
        static readonly string[] guardCommonItems = { "battery", "tissue", "matches", "hex_nut", "tape", "cards" };
        static readonly string[] guardValuables = { "cpu", "watch", "secure_drive", "pearl" };
        const int GuardCommonChancePercent = 15;
        const int GuardValuableChancePercent = 1;

        public const int GroupCount = 6;
        static readonly string[] commonItems = defaultGroups.SelectMany(group => group).ToArray();
        static readonly int[] qualityWeights = { 32, 16, 8, 4, 2, 1 };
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
                var data = CheckedItem(id, allowsRestrictedLoot);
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
            foreach (string id in ids) Pack(grid, CheckedItem(id, allowsRestrictedLoot));

            return new LootContents(grid);
        }

        public static LootContents Roll(IReadOnlyList<string> itemIds, bool allowsRestrictedLoot, Random random)
        {
            var ids = itemIds != null && itemIds.Count > 0 ? itemIds : commonItems;
            var pools = ids.Distinct().Select(id => CheckedItem(id, allowsRestrictedLoot))
                .GroupBy(item => item.Quality).OrderBy(pool => pool.Key)
                .Select(pool => (Weight: qualityWeights[(int)pool.Key], Items: pool.ToArray())).ToArray();
            int totalWeight = pools.Sum(pool => pool.Weight);
            var grid = new GridInventory(8, 8);
            int draws = random.Next(2, 5);
            for (int i = 0; i < draws; i++)
            {
                int roll = random.Next(totalWeight);
                foreach (var pool in pools)
                {
                    roll -= pool.Weight;
                    if (roll >= 0) continue;
                    Pack(grid, pool.Items[random.Next(pool.Items.Length)]);
                    break;
                }
            }
            return new LootContents(grid);
        }

        static ItemData CheckedItem(string id, bool allowsRestrictedLoot)
        {
            var item = ItemCatalog.Get(id);
            if (item.Restricted && !allowsRestrictedLoot)
                throw new InvalidOperationException($"Restricted loot '{id}' requires a designated source.");
            return item;
        }

        public static LootContents RollGuardLoadout(GridItem weapon, Random random)
        {
            var body = new HumanoidLoot();
            var bag = new GridItem(ItemCatalog.Get("bag_sling"));
            var rig = new GridItem(ItemCatalog.Get("chest_canvas"), false);
            var ammo = ItemCatalog.Ammunition.First(data =>
                data.Family == weapon.Data.MagazineFamily && data.AmmoTier == 1);
            Pack(bag.Contents, new GridItem(ammo, false, weapon.Data.MagazineCapacity));
            PackRandom(bag.Contents, guardProvisions, random.Next(1, 3), random);
            if (random.Next(100) < GuardCommonChancePercent)
                PackRandom(bag.Contents, guardCommonItems, random.Next(1, 3), random);
            if (random.Next(100) < GuardValuableChancePercent)
                PackRandom(bag.Contents, guardValuables, 1, random);

            bag.Revealed = false;
            weapon.Revealed = false;
            Pack(body.Wearable(WearableSlot.Backpack), bag);
            Pack(body.Wearable(WearableSlot.ChestRig), rig);
            Pack(body.Weapon(WeaponLoadout.PreferredSlot(weapon.Data.Weapon)), weapon);
            return new LootContents(body.Pockets, body, new[] { bag, rig, weapon }.Concat(bag.Contents.Items));
        }

        static void PackRandom(GridInventory grid, string[] pool, int count, Random random)
        {
            for (int i = 0; i < count; i++)
                Pack(grid, CheckedItem(pool[random.Next(pool.Length)], false));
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

        static void Pack(GridInventory grid, ItemData data) => Pack(grid, new GridItem(data, false));

        static void Pack(GridInventory grid, GridItem item)
        {
            if (!grid.TryPack(item))
                throw new InvalidOperationException($"Loot item '{item.Data.Id}' does not fit in the container.");
        }
    }
}
