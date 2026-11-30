using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public enum RecipeStatus { Ready, MissingMaterials, NoSpace }

    public readonly struct RecipeIngredient
    {
        public ItemData Item { get; }
        public int Count { get; }

        public RecipeIngredient(string itemId, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            Item = ItemCatalog.Get(itemId);
            Count = count;
        }
    }

    public sealed class FacilityRecipe
    {
        public string Id { get; }
        public bool IsDismantle { get; }
        public IReadOnlyList<RecipeIngredient> Inputs { get; }
        public ItemData Output { get; }
        public int OutputCount { get; }

        internal FacilityRecipe(string id, bool dismantle, string outputId, int outputCount,
            params (string id, int count)[] ingredients)
        {
            Id = id;
            IsDismantle = dismantle;
            Output = ItemCatalog.Get(outputId);
            OutputCount = outputCount;
            Inputs = Array.AsReadOnly(ingredients.Select(i => new RecipeIngredient(i.id, i.count)).ToArray());
        }
    }

    public static class FacilityRecipes
    {
        public static readonly IReadOnlyList<FacilityRecipe> All = Array.AsReadOnly(new[] {
            new FacilityRecipe("salvage_phone", true, "electronic_parts", 3, ("phone", 1)),
            new FacilityRecipe("salvage_battery", true, "electronic_parts", 1, ("battery", 1)),
            new FacilityRecipe("salvage_powerbank", true, "electronic_parts", 2, ("powerbank", 1)),
            new FacilityRecipe("make_board", false, "circuit_board", 1, ("electronic_parts", 3)),
            new FacilityRecipe("make_drive", false, "secure_drive", 1, ("circuit_board", 1), ("usb", 1)),
            new FacilityRecipe("make_grip", false, "weapon_grip", 1, ("tape", 1), ("gear", 1)),
            new FacilityRecipe("make_charm", false, "weapon_charm", 1, ("dog_tag", 1), ("cards", 1))
        });

        public static int CountCarried(ItemData item) =>
            InventorySession.Equipment.CarriedGrids(InventorySession.Backpack)
                .Sum(grid => grid.Items.Count(cell => cell.Revealed && cell.Data == item));

        public static RecipeStatus Check(FacilityRecipe recipe, GridInventory pockets = null, WearableLoadout worn = null) =>
            Apply(recipe, pockets ?? InventorySession.Backpack, worn ?? InventorySession.Equipment, false);

        public static RecipeStatus Execute(FacilityRecipe recipe, GridInventory pockets = null, WearableLoadout worn = null) =>
            Apply(recipe, pockets ?? InventorySession.Backpack, worn ?? InventorySession.Equipment, true);

        public static bool TryConsume(IReadOnlyList<RecipeIngredient> bill, GridInventory pockets = null, WearableLoadout worn = null)
        {
            var grids = (worn ?? InventorySession.Equipment).CarriedGrids(pockets ?? InventorySession.Backpack).ToArray();
            var consumed = FindIngredients(bill, grids);
            if (consumed == null) return false;
            foreach (var item in consumed) item.Owner.Remove(item);
            return true;
        }

        static HashSet<GridItem> FindIngredients(IReadOnlyList<RecipeIngredient> bill, GridInventory[] grids)
        {
            var consumed = new HashSet<GridItem>();
            foreach (var input in bill)
            {
                if (input.Item == null || input.Count < 1) return null;
                var matches = grids.SelectMany(grid => grid.Items)
                    .Where(item => item.Revealed && item.Data == input.Item && !consumed.Contains(item))
                    .Take(input.Count).ToArray();
                if (matches.Length != input.Count) return null;
                consumed.UnionWith(matches);
            }
            return consumed;
        }

        static RecipeStatus Apply(FacilityRecipe recipe, GridInventory pockets, WearableLoadout worn, bool commit)
        {
            var grids = worn.CarriedGrids(pockets).ToArray();
            var consumed = FindIngredients(recipe.Inputs, grids);
            if (consumed == null) return RecipeStatus.MissingMaterials;

            // Dry-run the same first-fit packing used by normal loot transfers. The
            // simulation excludes consumed cells and keeps every other item's footprint.
            var placements = new List<(GridItem item, GridInventory destination)>(recipe.OutputCount);
            foreach (var grid in grids)
            {
                var preview = new GridInventory(grid.Width, grid.Height);
                foreach (var item in grid.Items)
                    if (!consumed.Contains(item))
                        preview.CommitPlacement(new GridItem(item.Data), item.X, item.Y, item.Rotated);
                while (placements.Count < recipe.OutputCount)
                {
                    var output = new GridItem(recipe.Output);
                    if (!preview.TryPack(output)) break;
                    placements.Add((output, grid));
                }
                if (placements.Count == recipe.OutputCount) break;
            }
            if (placements.Count != recipe.OutputCount) return RecipeStatus.NoSpace;
            if (commit)
            {
                foreach (var item in consumed) item.Owner.Remove(item);
                foreach (var (item, destination) in placements)
                    destination.CommitPlacement(item, item.X, item.Y, item.Rotated);
            }
            return RecipeStatus.Ready;
        }
    }
}
