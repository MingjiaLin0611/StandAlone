using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class HideoutModificationFlowTests : HideoutWorkshopFixture
{
    [UnityTest]
    public IEnumerator WeaponBenchButtonsInstallAndReturnBothPartsToThePlayer()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        var bench = Facility("WeaponBench");
        bench.SetLevel(1);
        var pockets = InventorySession.Backpack;
        var grip = new GridItem(ItemCatalog.Get("weapon_grip"));
        var charm = new GridItem(ItemCatalog.Get("weapon_charm"));
        Assert.IsTrue(pockets.TryPack(grip));
        Assert.IsTrue(pockets.TryPack(charm));
        var gun = InventorySession.Weapons.Get(CarrySlot.Primary);
        var scene = Object.FindFirstObjectByType<Nightfall.SceneView>();

        yield return OpenStation("WeaponBench");
        var window = GameObject.Find("Facility work order");
        Assert.IsNotNull(window, "F should open the work order on the targeted bench.");
        Assert.IsTrue(scene.InventoryOpen);
        Assert.IsFalse(scene.player.InputEnabled);
        Assert.IsTrue(Shows(window, gun.Data.Name));

        ClickPartAction(window, "握把装入");
        yield return null;
        Assert.AreSame(grip, gun.Part(WeaponPartSlot.Grip));
        Assert.IsTrue(Shows(window, grip.Data.Name));
        ClickPartAction(window, "挂牌装入");
        yield return null;
        Assert.AreSame(charm, gun.Part(WeaponPartSlot.Charm));
        Assert.IsTrue(Shows(window, charm.Data.Name));
        Assert.IsEmpty(pockets.Items);
        CaptureStation("modification");

        ClickPartAction(window, "握把卸下");
        yield return null;
        Assert.IsNull(gun.Part(WeaponPartSlot.Grip));
        Assert.AreSame(charm, gun.Part(WeaponPartSlot.Charm));
        ClickPartAction(window, "挂牌卸下");
        yield return null;
        Assert.IsNull(gun.Part(WeaponPartSlot.Charm));
        CollectionAssert.AreEquivalent(new[] { grip, charm }, pockets.Items);
        Assert.AreEqual(2, window.GetComponentsInChildren<Text>().Count(label => label.text == "空槽"));

        yield return KeyPress(Key.Escape);
        Assert.IsFalse(window.activeInHierarchy);
        Assert.IsFalse(scene.InventoryOpen);
        Assert.IsFalse(scene.IsPaused);
        Assert.IsTrue(scene.player.InputEnabled);
    }

    static bool Shows(GameObject window, string value)
        => window.GetComponentsInChildren<Text>().Any(label => label.text == value);

    static void ClickPartAction(GameObject window, string name)
    {
        var button = window.GetComponentsInChildren<Button>().SingleOrDefault(candidate => candidate.name == name);
        Assert.IsNotNull(button, $"Missing bench action {name}.");
        Assert.IsTrue(button.IsInteractable(), name);
        button.onClick.Invoke();
    }
}
