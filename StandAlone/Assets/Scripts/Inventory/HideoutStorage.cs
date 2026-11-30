namespace Nightfall
{
    public sealed class HideoutStorage
    {
        readonly LootContents shelves = LootContents.ForStorage(new GridInventory(6, 4));
        readonly LootContents freezer = LootContents.ForStorage(new GridInventory(4, 3, null,
            accepts: data => data.Category == ItemCategory.Food || data.Category == ItemCategory.Drink));

        public LootContents GetContents(string facilityId, int level)
        {
            if (level < 1 || level > 3) return null;
            switch (facilityId)
            {
                case "Shelving":
                    shelves.Grid.EnsureHeight(4 + (level - 1) * 2);
                    return shelves;
                case "Freezer":
                    freezer.Grid.EnsureHeight(3 + (level - 1) * 2);
                    return freezer;
                default:
                    return null;
            }
        }
    }
}
