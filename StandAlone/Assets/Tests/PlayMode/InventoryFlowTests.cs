using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Nightfall;

public class InventoryFlowTests : GameInputFixture
{
    [UnityTest] public IEnumerator SearchSwitchesBetweenCrateAndFallenPatrol()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var interaction = Object.FindFirstObjectByType<LootInteraction>();
        var window = interaction.Window;
        var motor = interaction.view.player;
        motor.enabled = interaction.enabled = false;
        motor.GetComponent<CharacterController>().enabled = false;
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        var crate = GameObject.Find("Loot crate 1").GetComponent<LootContainer>();
        var patrol = GameObject.Find("Fallen harbor patrol").GetComponent<LootContainer>();
        var firstItem = crate.Grid.Items.First();
        var tag = patrol.Grid.Items.First();
        Assert.IsTrue(crate.randomizeLoot);
        Assert.AreEqual("dog_tag", tag.Data.Id);

        void AimAndSearch(LootContainer target)
        {
            var center = target.GetComponent<Collider>().bounds.center;
            motor.transform.position = new Vector3(center.x, .09f, center.z - 1.3f);
            motor.view.transform.LookAt(center);
            motor.SetInputEnabled(true);
            Physics.SyncTransforms();
            Assert.IsTrue(interaction.TryOpenFocusedContainer(), target.name);
            Assert.AreSame(target, window.Container);
            Assert.IsTrue(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                .Any(label => label.text == target.displayName));
        }

        string[] VisibleTargetItems()
        {
            var panel = GameObject.Find("目标物品").transform;
            return panel.GetComponentsInChildren<Transform>().Where(child => child.name == "Items")
                .SelectMany(items => items.Cast<Transform>())
                .Where(tile => tile.gameObject.activeSelf).Select(tile => tile.name).ToArray();
        }

        AimAndSearch(crate);
        window.Tick(crate.Search.RemainingSeconds + .125f);
        CollectionAssert.AreEqual(new[] { firstItem.Data.Name }, VisibleTargetItems());
        float crateElapsed = crate.Search.Elapsed;
        Assert.IsTrue(window.SelectAt(crate.Grid, firstItem.X, firstItem.Y));
        interaction.Close();

        AimAndSearch(patrol);
        Assert.NotNull(patrol.Contents.Humanoid);
        Assert.IsNotNull(GameObject.Find("目标口袋格子"));
        Assert.IsNotNull(GameObject.Find("目标胸挂装备格子"));
        Assert.IsNotNull(GameObject.Find("目标背包装备格子"));
        Assert.IsNotNull(GameObject.Find("目标头盔格子"));
        Assert.IsEmpty(VisibleTargetItems());
        Assert.IsFalse(window.SelectAt(crate.Grid, firstItem.X, firstItem.Y));
        Assert.IsFalse(window.SelectAt(patrol.Grid, tag.X, tag.Y));
        window.Tick(patrol.Search.RemainingSeconds + .2f);
        CollectionAssert.AreEqual(new[] { tag.Data.Name }, VisibleTargetItems());
        Assert.IsTrue(window.SelectAt(patrol.Grid, tag.X, tag.Y));
        float patrolElapsed = patrol.Search.Elapsed;
        Assert.AreEqual(crateElapsed, crate.Search.Elapsed);
        interaction.Close();

        AimAndSearch(crate);
        CollectionAssert.AreEqual(new[] { firstItem.Data.Name }, VisibleTargetItems());
        window.Tick(crate.Search.RemainingSeconds);
        Assert.AreEqual(2, crate.Search.Found);
        Assert.AreEqual(patrolElapsed, patrol.Search.Elapsed);
        Assert.AreSame(crate.Grid, firstItem.Owner);
        Assert.AreSame(patrol.Grid, tag.Owner);
        var taken = new GridInventory(8, 8);
        Assert.IsTrue(taken.TryPack(firstItem));
        var remaining = crate.Grid.Items.ToArray();
        interaction.Close();
        AimAndSearch(crate);
        CollectionAssert.AreEqual(remaining, crate.Grid.Items);
        Assert.AreSame(taken, firstItem.Owner);
        Assert.AreEqual(2, crate.Search.Found);
        interaction.Close();

        AimAndSearch(patrol);
        window.Tick(30);
        var rig = patrol.Contents.Humanoid.Worn(WearableSlot.ChestRig);
        var rigSlot = GameObject.Find("目标胸挂装备格子");
        var rigStorage = GameObject.Find("目标胸挂收纳格子");
        Assert.AreSame(UnityEngine.Resources.Load<UnityEngine.Sprite>(rig.Data.IconPath),
            rigSlot.GetComponentsInChildren<UnityEngine.UI.Image>().Single(image => image.sprite).sprite);
        Assert.Less(rigSlot.transform.position.x, rigStorage.transform.position.x);
        Assert.IsTrue(window.SelectAt(patrol.Grid, tag.X, tag.Y));
        Assert.IsTrue(window.PlaceAt(rig.Contents, 0, 0));
        interaction.Close();
        AimAndSearch(patrol);
        Assert.IsTrue(window.SelectAt(rig.Contents, 0, 0));
        Assert.AreSame(tag, window.Selected);
        interaction.Close();

        interaction.OpenBackpack();
        Assert.IsTrue(interaction.IsOpen);
        Assert.IsNull(window.Container);
        Assert.IsEmpty(VisibleTargetItems());
        interaction.Close();
    }

    [UnityTest] public IEnumerator ContainerSearchRotationCancellationAndSceneRetention()
    {
        var previousKeyboard=Keyboard.current;var previousMouse=Mouse.current;
        var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            yield return SceneManager.LoadSceneAsync("TestMap");yield return null;
            var view=Object.FindFirstObjectByType<SceneView>();var interaction=view.inventory;
            var box=GameObject.Find("Loot crate 1").GetComponent<LootContainer>();
            UseLootFixture(box, "battery", "driver");
            var motor=view.player;motor.enabled=false;interaction.enabled=false;
            motor.GetComponent<CharacterController>().enabled=false;
            motor.transform.position=box.transform.position+new Vector3(0,-.4f,-1.5f);
            motor.view.transform.LookAt(box.transform.position);motor.SetInputEnabled(true);Physics.SyncTransforms();
            Assert.IsTrue(interaction.TryOpenFocusedContainer());
            Assert.IsTrue(interaction.IsOpen);Assert.IsFalse(motor.InputEnabled);
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            var gun=motor.GetComponent<PlayerWeapon>();Assert.IsFalse(gun.TryShoot());Assert.AreEqual(30,gun.State.Rounds);
            var first=box.Grid.Items[0];var bag=InventorySession.Backpack;
            Assert.IsFalse(first.Revealed);Assert.IsFalse(interaction.Window.SelectAt(box.Grid,first.X,first.Y));
            interaction.Window.Tick(.25f);interaction.Close();float elapsed=box.Search.Elapsed;
            yield return null;Assert.AreEqual(elapsed,box.Search.Elapsed);
            motor.view.transform.LookAt(box.transform.position);Physics.SyncTransforms();
            Assert.IsTrue(interaction.TryOpenFocusedContainer());Assert.AreEqual(elapsed,box.Search.Elapsed);
            yield return WaitForInventoryInput();
            interaction.Window.Tick(.26f);Assert.IsTrue(first.Revealed);Assert.AreEqual(1,box.Search.Found);
            Assert.IsTrue(interaction.Window.SelectAt(box.Grid,first.X,first.Y));
            Assert.IsFalse(interaction.Window.PlaceAt(bag,bag.Width,bag.Height));Assert.AreSame(box.Grid,first.Owner);
            interaction.Window.CancelSelection();Assert.AreSame(box.Grid,first.Owner);
            interaction.Window.Tick(60);Assert.IsTrue(box.Search.Complete);
            var rectangle=box.Grid.Items.First(i=>i.Width!=i.Height);
            int initialWidth=rectangle.Width,initialHeight=rectangle.Height;
            Assert.IsTrue(interaction.Window.SelectAt(box.Grid,rectangle.X,rectangle.Y));
            Assert.AreEqual(4,bag.Width);Assert.AreEqual(1,bag.Height);
            Assert.IsFalse(interaction.Window.PlaceAt(bag,0,0));
            Assert.AreSame(box.Grid,rectangle.Owner);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));InputSystem.Update();
            interaction.Window.Tick(0);gun.SendMessage("Update");Assert.IsFalse(gun.State.IsReloading);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
            int bagCount=bag.Items.Count;
            Assert.IsTrue(interaction.Window.PlaceAt(bag,0,0));
            Assert.AreEqual(initialHeight,rectangle.Width);Assert.AreEqual(initialWidth,rectangle.Height);
            Assert.AreEqual(bagCount+1,bag.Items.Count);Assert.AreSame(bag,rectangle.Owner);
            interaction.Window.SelectAt(bag,rectangle.X,rectangle.Y);interaction.Close();
            Assert.AreSame(bag,rectangle.Owner);Assert.IsTrue(motor.InputEnabled);Assert.IsFalse(view.IsPaused);
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
            Assert.AreSame(bag,InventorySession.Backpack);Assert.Contains(rectangle,InventorySession.Backpack.Items.ToArray());
            interaction=Object.FindFirstObjectByType<SceneView>().inventory;
            var menuButton=Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).First(b=>b.name=="背包 [Tab]");
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(menuButton.gameObject);
            interaction.OpenBackpack();Assert.IsTrue(interaction.IsOpen);
            Assert.IsFalse(menuButton.IsActive(),"Underlying menu must not receive keyboard submit or navigation");
            Assert.IsNull(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject);
            interaction.Close();Assert.IsTrue(menuButton.IsActive());
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
            if(previousKeyboard!=null)previousKeyboard.MakeCurrent();if(previousMouse!=null)previousMouse.MakeCurrent();
        }
    }
}

