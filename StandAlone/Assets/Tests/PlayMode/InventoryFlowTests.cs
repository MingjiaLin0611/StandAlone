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
    [UnityTest] public IEnumerator ContainerSearchRotationCancellationAndSceneRetention()
    {
        var previousKeyboard=Keyboard.current;var previousMouse=Mouse.current;
        var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            yield return SceneManager.LoadSceneAsync("TestMap");yield return null;
            var view=Object.FindFirstObjectByType<SceneView>();var interaction=view.inventory;
            Assert.AreEqual(25,Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Length);
            var box=Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).First(b=>b.group==0);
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

