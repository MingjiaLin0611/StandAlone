using Nightfall;
using NUnit.Framework;

public class HideoutStorageTests
{
    [Test]
    public void UpgradingTheShelvesKeepsItemsAndUnlocksSpaceWithoutRepacking()
    {
        var storage = new HideoutStorage();
        Assert.IsNull(storage.GetContents("Shelving", 0));
        Assert.IsNull(storage.GetContents("Bed", 3));
        var shelves = storage.GetContents("Shelving", 1);
        Assert.IsTrue(shelves.Search.Complete);
        Assert.AreEqual(24, shelves.Grid.Width * shelves.Grid.Height);
        var bag = new GridItem(ItemCatalog.Get("bag_hiking")) { Durability = 42f };
        var water = new GridItem(ItemCatalog.Get("water"));
        Assert.IsTrue(bag.Contents.TryPack(water));
        Assert.IsTrue(shelves.Grid.TryPlace(bag, 2, 1, true));

        var upgraded = storage.GetContents("Shelving", 3);
        Assert.AreSame(shelves, upgraded);
        Assert.AreSame(bag, upgraded.Grid.At(2, 1));
        Assert.IsTrue(bag.Rotated);
        Assert.AreEqual(42, bag.Durability);
        Assert.AreSame(water, bag.Contents.Items[0]);
        var radio = new GridItem(ItemCatalog.Get("radio"));
        Assert.IsTrue(upgraded.Grid.TryPlace(radio, 0, 6, false));
        Assert.AreSame(radio, storage.GetContents("Shelving", 1).Grid.At(0, 6));
        Assert.IsNull(new HideoutStorage().GetContents("Shelving", 1).Grid.At(2, 1));
    }

    [Test]
    public void FreezerEnforcesFoodAndDrinkForPlacementPackingAndEquipmentReturns()
    {
        var freezer = new HideoutStorage().GetContents("Freezer", 1);
        var grid = freezer.Grid;
        Assert.IsTrue(grid.TryPack(new GridItem(ItemCatalog.Get("can"))));
        Assert.IsTrue(grid.TryPack(new GridItem(ItemCatalog.Get("juice"))));
        var pocket = new GridInventory(4, 1);
        var tool = new GridItem(ItemCatalog.Get("wrench"));
        Assert.IsTrue(pocket.TryPlace(tool, 0, 0, true));
        var selection = new InventorySelection(pocket, freezer);
        Assert.IsTrue(selection.SelectAt(pocket, 0, 0));
        Assert.IsFalse(selection.CanPlace(grid, 0, 2));
        Assert.IsFalse(selection.TryPlace(grid, 0, 2));
        Assert.IsFalse(grid.TryPack(tool));
        Assert.IsFalse(grid.TryPlace(tool, 0, 2, true));
        Assert.AreSame(tool, pocket.At(0, 0));
        Assert.IsTrue(tool.Rotated);

        var wearables = new WearableLoadout();
        var bag = new GridItem(ItemCatalog.Get("bag_sling"));
        Assert.IsTrue(wearables.TryEquip(bag));
        Assert.IsFalse(wearables.TryUnequip(WearableSlot.Backpack, grid));
        Assert.AreSame(bag, wearables.Get(WearableSlot.Backpack));
        var weapons = new WeaponLoadout();
        var knife = weapons.Get(CarrySlot.Melee);
        Assert.IsFalse(weapons.TryMove(knife, grid, 0, 2, false));
        Assert.AreSame(knife, weapons.Get(CarrySlot.Melee));
    }
}
