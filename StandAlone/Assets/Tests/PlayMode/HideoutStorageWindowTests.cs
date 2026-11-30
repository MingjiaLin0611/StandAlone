using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HideoutStorageWindowTests : GameInputFixture
{
    GridInventory previousPocket;
    HideoutStorage previousStorage;
    WearableLoadout previousEquipment;

    [SetUp]
    public void IsolateStorage()
    {
        previousPocket = InventorySession.Backpack;
        previousStorage = InventorySession.HideoutStorage;
        previousEquipment = InventorySession.Equipment;
        typeof(InventorySession).GetProperty(nameof(InventorySession.Backpack)).SetValue(null, new GridInventory(4, 1));
        typeof(InventorySession).GetProperty(nameof(InventorySession.HideoutStorage)).SetValue(null, new HideoutStorage());
        typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment)).SetValue(null, new WearableLoadout());
    }

    [TearDown]
    public void RestoreStorage()
    {
        typeof(InventorySession).GetProperty(nameof(InventorySession.Backpack)).SetValue(null, previousPocket);
        typeof(InventorySession).GetProperty(nameof(InventorySession.HideoutStorage)).SetValue(null, previousStorage);
        typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment)).SetValue(null, previousEquipment);
    }

    [UnityTest]
    public IEnumerator ShelvesAcceptAnEquippedPackWithItsContentsAndTheFreezerLeavesItEquipped()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var interaction = Object.FindFirstObjectByType<SceneView>().inventory;
        var freezer = GameObject.Find("/Facilities/Storage/Freezer").GetComponent<HideoutFacilityView>();
        var shelves = GameObject.Find("/Facilities/Storage/Shelving").GetComponent<HideoutFacilityView>();
        var pack = new GridItem(ItemCatalog.Get("bag_sling")) { Durability = 37f };
        var food = new GridItem(ItemCatalog.Get("can"));
        Assert.IsTrue(pack.Contents.TryPack(food));
        Assert.IsTrue(InventorySession.Equipment.TryEquip(pack));
        freezer.SetLevel(1);
        Assert.IsTrue(interaction.TryOpenHideoutStorage(freezer));
        Assert.IsFalse(interaction.Window.Unequip(WearableSlot.Backpack));
        Assert.AreSame(pack, InventorySession.Equipment.Get(WearableSlot.Backpack));
        interaction.Close();
        Assert.IsTrue(interaction.TryOpenHideoutStorage(shelves));
        Assert.IsTrue(interaction.Window.Unequip(WearableSlot.Backpack));
        var grid = InventorySession.HideoutStorage.GetContents("Shelving", shelves.Level).Grid;
        Assert.AreSame(pack, grid.At(pack.X, pack.Y));
        Assert.IsTrue(interaction.Window.SelectAt(grid, pack.X, pack.Y));
        Assert.IsTrue(interaction.Window.EquipSelected());
        Assert.AreSame(pack, InventorySession.Equipment.Get(WearableSlot.Backpack));
        Assert.AreEqual(37, pack.Durability);
        Assert.AreSame(food, pack.Contents.Items[0]);
        Assert.IsEmpty(grid.Items);
        interaction.Close();
    }

    [UnityTest]
    public IEnumerator FoodCanBeStoredAndRetrievedAfterReturningToTheHideout()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        var freezer = GameObject.Find("/Facilities/Storage/Freezer").GetComponent<HideoutFacilityView>();
        freezer.SetLevel(0);
        Assert.IsFalse(view.inventory.TryOpenHideoutStorage(freezer));
        freezer.SetLevel(1);
        view.SetInventoryOpen(true);
        Assert.IsFalse(view.inventory.TryOpenHideoutStorage(freezer));
        view.SetInventoryOpen(false);
        var drink = new GridItem(ItemCatalog.Get("water"));
        Assert.IsTrue(InventorySession.Backpack.TryPlace(drink, 1, 0, true));
        Assert.IsTrue(view.inventory.TryOpenHideoutStorage(freezer));
        Assert.IsTrue(view.InventoryOpen);
        Assert.IsFalse(view.inventory.TryOpenHideoutStorage(freezer));
        var coldGrid = InventorySession.HideoutStorage.GetContents("Freezer", 1).Grid;
        var window = view.inventory.Window;
        Assert.IsTrue(window.SelectAt(InventorySession.Backpack, 1, 0));
        window.RotateSelection();
        Assert.IsTrue(window.PlaceAt(coldGrid, 2, 0));
        view.inventory.Close();
        Assert.IsFalse(view.InventoryOpen);
        yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu.Id);
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        view = Object.FindFirstObjectByType<SceneView>();
        freezer = GameObject.Find("/Facilities/Storage/Freezer").GetComponent<HideoutFacilityView>();
        freezer.SetLevel(1);
        Assert.IsTrue(view.inventory.TryOpenHideoutStorage(freezer));
        window = view.inventory.Window;
        Assert.IsTrue(window.SelectAt(coldGrid, 2, 0));
        Assert.AreSame(drink, window.Selected);
        window.RotateSelection();
        Assert.IsTrue(window.PlaceAt(InventorySession.Backpack, 0, 0));
        Assert.AreSame(drink, InventorySession.Backpack.At(0, 0));
        Assert.IsEmpty(coldGrid.Items);
        view.inventory.Close();
    }
}
