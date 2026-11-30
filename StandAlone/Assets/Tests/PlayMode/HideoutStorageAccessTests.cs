using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HideoutStorageAccessTests : HideoutWorkshopFixture
{
    HideoutStorage previousStorage;

    [SetUp]
    public void IsolateStorage()
    {
        previousStorage = InventorySession.HideoutStorage;
        typeof(InventorySession).GetProperty(nameof(InventorySession.HideoutStorage)).SetValue(null, new HideoutStorage());
    }

    [TearDown]
    public void RestoreStorage() =>
        typeof(InventorySession).GetProperty(nameof(InventorySession.HideoutStorage)).SetValue(null, previousStorage);

    [UnityTest]
    public IEnumerator OpenCabinetAndNewFreezerFromAisleAndRecoverFoodAfterReturning()
    {
        var rig = new GridItem(ItemCatalog.Get("chest_canvas"));
        Assert.IsTrue(InventorySession.Equipment.TryEquip(rig));
        var tool = new GridItem(ItemCatalog.Get("driver"));
        var food = new GridItem(ItemCatalog.Get("can"));
        var pockets = InventorySession.Backpack;
        Assert.IsTrue(rig.Contents.TryPack(tool));
        Assert.IsTrue(pockets.TryPack(food));
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("cable"))));
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("bearing"))));

        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var scene = Object.FindFirstObjectByType<SceneView>();
        var window = scene.inventory.Window;
        yield return OpenStation("Shelving", storage: true);
        var shelves = InventorySession.HideoutStorage.GetContents("Shelving", 1).Grid;
        Assert.IsTrue(window.SelectAt(rig.Contents, tool.X, tool.Y));
        Assert.IsTrue(window.PlaceAt(shelves, 0, 0));
        Assert.IsTrue(window.SelectAt(shelves, 0, 0));
        Assert.IsTrue(window.PlaceAt(rig.Contents, 0, 0));
        yield return KeyPress(Key.Tab);
        Assert.IsFalse(window.IsOpen);
        Assert.IsTrue(scene.player.InputEnabled);

        yield return BuildStation("Freezer");
        ClickStationButton("打开储物空间");
        Assert.IsTrue(window.IsOpen);
        var freezer = InventorySession.HideoutStorage.GetContents("Freezer", 1).Grid;
        Assert.IsTrue(window.SelectAt(rig.Contents, tool.X, tool.Y));
        Assert.IsFalse(window.PlaceAt(freezer, 0, 0));
        Assert.AreSame(rig.Contents, tool.Owner);
        window.CancelSelection();
        Assert.IsTrue(window.SelectAt(pockets, food.X, food.Y));
        Assert.IsTrue(window.PlaceAt(freezer, 0, 0));
        yield return KeyPress(Key.Tab);
        Assert.IsFalse(scene.InventoryOpen);

        yield return OpenStation("Freezer", storage: true);
        Assert.IsTrue(window.SelectAt(freezer, 0, 0));
        Assert.AreSame(food, window.Selected);
        yield return KeyPress(Key.Tab);
        Assert.IsFalse(window.IsOpen);
        yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu.Id);
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        Assert.AreEqual(1, Facility("Freezer").Level);
        yield return OpenStation("Freezer", storage: true);
        var reopened = Object.FindFirstObjectByType<SceneView>().inventory.Window;
        Assert.IsTrue(reopened.SelectAt(freezer, 0, 0));
        Assert.AreSame(food, reopened.Selected);
        Assert.IsTrue(reopened.PlaceAt(pockets, 0, 0));
        Assert.IsEmpty(freezer.Items);
        yield return KeyPress(Key.Tab);
        Assert.IsFalse(reopened.IsOpen);
    }
}
