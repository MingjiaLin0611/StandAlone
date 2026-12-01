using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Nightfall
{
    // Each parent precedes its children. Root names are stable file-format identifiers.
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class InventorySnapshot
    {
        public int Version;
        public int ShelfHeight, FreezerHeight;
        public Dictionary<string, long> InstallationFinishUtc;
        public List<Entry> Items;

        [JsonObject(ItemRequired = Required.Always)]
        public sealed class Entry
        {
            public string Instance, Definition, Parent;
            public int X, Y, Ammo;
            public float Durability;
            public bool Rotated, Revealed;
            public string[] Rounds;
        }

        static Dictionary<string, GridInventory> Roots(PlayerInventory player) => new Dictionary<string, GridInventory>
        {
            ["pockets"] = player.Pockets,
            ["shelves"] = player.Storage.GetContents("Shelving", 1).Grid,
            ["freezer"] = player.Storage.GetContents("Freezer", 1).Grid,
            ["primary"] = player.Weapons.Grid(CarrySlot.Primary),
            ["secondary"] = player.Weapons.Grid(CarrySlot.Secondary),
            ["sidearm"] = player.Weapons.Grid(CarrySlot.Sidearm),
            ["melee"] = player.Weapons.Grid(CarrySlot.Melee),
            ["reserve"] = player.Weapons.ReserveGrid
        };

        public static InventorySnapshot Capture(PlayerInventory player)
        {
            var roots = Roots(player);
            var snapshot = new InventorySnapshot
            {
                Version = 1,
                ShelfHeight = roots["shelves"].Height,
                FreezerHeight = roots["freezer"].Height,
                InstallationFinishUtc = new Dictionary<string, long>(player.InstallationFinishUtc),
                Items = new List<Entry>()
            };
            foreach (var root in roots)
                foreach (var item in root.Value.Items) snapshot.Add(item, root.Key);
            foreach (WearableSlot slot in Enum.GetValues(typeof(WearableSlot)))
                snapshot.Add(player.Equipment.Get(slot), "worn");
            return snapshot;
        }

        void Add(GridItem item, string parent)
        {
            if (item == null) return;
            Items.Add(new Entry
            {
                Instance = item.InstanceId, Definition = item.Data.Id, Parent = parent,
                X = item.X, Y = item.Y, Rotated = item.Rotated, Revealed = item.Revealed,
                Ammo = item.AmmoCount, Durability = item.Durability,
                Rounds = item.Magazine?.SavedRounds() ?? Array.Empty<string>()
            });
            if (item.Contents != null)
                foreach (var child in item.Contents.Items) Add(child, item.InstanceId);
            Add(item.Part(WeaponPartSlot.Grip), item.InstanceId);
            Add(item.Part(WeaponPartSlot.Charm), item.InstanceId);
        }

        internal PlayerInventory Restore()
        {
            Require(Version == 1 && Items != null && InstallationFinishUtc != null);
            var player = new PlayerInventory();
            var roots = Roots(player);
            Require(ShelfHeight >= 4 && ShelfHeight <= 8 && FreezerHeight >= 3 && FreezerHeight <= 7);
            roots["shelves"].EnsureHeight(ShelfHeight);
            roots["freezer"].EnsureHeight(FreezerHeight);
            foreach (var grid in roots.Values)
                if (grid.WeaponLoadout != null) grid.Remove(grid.Items[0]);
            foreach (var order in InstallationFinishUtc)
            {
                Require(!string.IsNullOrEmpty(order.Key) && order.Value > 0 && order.Value <= DateTime.MaxValue.Ticks);
                player.InstallationFinishUtc.Add(order.Key, order.Value);
            }

            var restored = new Dictionary<string, GridItem>();
            foreach (var entry in Items)
            {
                Require(entry != null && Guid.TryParseExact(entry.Instance, "N", out _) &&
                    !restored.ContainsKey(entry.Instance) && entry.Parent != null && entry.Rounds != null);
                var data = ItemCatalog.Get(entry.Definition);
                Require(data.Family != AmmoFamily.None || entry.Ammo == 0);
                var item = new GridItem(data, entry.Revealed, entry.Ammo)
                {
                    InstanceId = entry.Instance, X = entry.X, Y = entry.Y, Rotated = entry.Rotated
                };
                Require(entry.Durability >= 0 && entry.Durability <= item.MaxDurability);
                item.Durability = entry.Durability;
                Require(entry.Rounds.Length <= data.MagazineCapacity);
                if (data.MagazineCapacity > 0)
                {
                    var rounds = entry.Rounds.Select(ItemCatalog.Get).ToArray();
                    Require(rounds.All(r => r.Family == data.MagazineFamily));
                    item.RestoreMagazine(player, rounds);
                }
                if (entry.Parent == "worn")
                {
                    Require(data.Slot.HasValue && player.Equipment.Get(data.Slot.Value) == null &&
                        player.Equipment.TryEquip(item));
                }
                else if (roots.TryGetValue(entry.Parent, out var root))
                    Require(root.TryPlace(item, entry.X, entry.Y, entry.Rotated));
                else
                {
                    Require(restored.TryGetValue(entry.Parent, out var parent));
                    if (parent.Contents != null)
                        Require(parent.Contents.TryPlace(item, entry.X, entry.Y, entry.Rotated));
                    else
                    {
                        var slot = WeaponBench.SlotFor(data);
                        Require(slot.HasValue && WeaponBench.Supports(parent, slot.Value) && parent.Part(slot.Value) == null);
                        parent.SetPart(slot.Value, item);
                    }
                }
                restored.Add(entry.Instance, item);
            }
            return player;
        }

        static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid inventory snapshot.");
        }
    }
}
