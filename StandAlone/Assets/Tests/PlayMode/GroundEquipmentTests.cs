using System.Collections;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GroundEquipmentTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator SeparateBoxesShowTheirQualityAndCanBeRecoveredFromEitherCamera()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        var motor = view.player;
        var interaction = view.inventory;
        motor.enabled = false;
        motor.transform.SetPositionAndRotation(new Vector3(4f,.06f,-35f),Quaternion.identity);
        var perspective = motor.GetComponent<PlayerPerspective>();
        var equipment = InventorySession.Equipment;
        var storage = new GridInventory(12,12);
        var previousChest = equipment.Get(WearableSlot.ChestRig);
        var previousBag = equipment.Get(WearableSlot.Backpack);
        var chest = new GridItem(ItemCatalog.Get("chest_modular"));
        var bag = new GridItem(ItemCatalog.Get("bag_hiking"));
        var battery = new GridItem(ItemCatalog.Get("battery"));
        var oldKeyboard = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            Assert.IsTrue(chest.Contents.TryPack(battery));
            chest.Durability = 52;
            Assert.IsTrue(equipment.TryEquip(chest,storage));
            Assert.IsTrue(equipment.TryEquip(bag,storage));
            interaction.OpenBackpack();
            Assert.IsTrue(interaction.Window.Unequip(WearableSlot.ChestRig));
            Assert.IsTrue(interaction.Window.Unequip(WearableSlot.Backpack));
            interaction.Close();
            var boxes = Object.FindObjectsByType<GroundEquipmentDrop>(FindObjectsSortMode.None);
            var first = boxes.Single(b => b.Item == chest);
            var second = boxes.Single(b => b.Item == bag);
            Assert.IsFalse(first.GetComponent<Collider>().bounds.Intersects(second.GetComponent<Collider>().bounds));
            var label = GameObject.Find("地面装备名称").GetComponent<Text>();
            var targets = new[] { first, second };
            for (int i=0; i<targets.Length; i++)
            {
                bool third = i == 1;
                var drop = targets[i];
                var item = drop.Item;
                motor.view.transform.LookAt(drop.transform);
                perspective.SetThirdPerson(third);
                var camera = Camera.main;
                if (third)
                {
                    // The chase camera is parented to the motor eye. Retain its world position
                    // while giving the two cameras different aiming rays.
                    var chasePosition = camera.transform.position;
                    motor.view.transform.LookAt(motor.transform.position + 3f*Vector3.left);
                    camera.transform.position = chasePosition;
                }
                camera.transform.LookAt(drop.transform);
                motor.SetInputEnabled(true);
                Physics.SyncTransforms();
                interaction.SendMessage("Update");
                Assert.AreEqual(item.Data.Name,label.text);
                Assert.AreEqual(InventoryWindow.QualityColor(item.Data.Quality),label.color);
                if (!third) CaptureWhenRequested(camera);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
                InputSystem.Update();
                interaction.SendMessage("Update");
                var box = drop.GetComponent<LootContainer>();
                Assert.AreSame(box,interaction.Window.Container);
                Assert.IsTrue(box.Search.Complete);
                if (!third)
                {
                    var flaps = drop.GetComponentsInChildren<ContainerLidView>();
                    Assert.AreEqual(2, flaps.Length);
                    var panels = flaps.Select(flap => flap.GetComponentInChildren<MeshRenderer>().transform).ToArray();
                    var closedRotations = panels.Select(panel => panel.rotation).ToArray();
                    var boxPose = drop.transform.localToWorldMatrix;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    yield return new WaitForSecondsRealtime(1f);
                    for (int flap = 0; flap < flaps.Length; flap++)
                    {
                        Assert.AreEqual(1f, flaps[flap].Openness);
                        Assert.Greater(Quaternion.Angle(closedRotations[flap], panels[flap].rotation), 45f);
                    }
                    Assert.IsTrue(boxPose == drop.transform.localToWorldMatrix);
                    Assert.IsTrue(second.GetComponentsInChildren<ContainerLidView>().All(flap => flap.Openness == 0f));
                    interaction.Close();
                    yield return new WaitForSecondsRealtime(1f);
                    for (int flap = 0; flap < flaps.Length; flap++)
                    {
                        Assert.AreEqual(0f, flaps[flap].Openness);
                        Assert.Less(Quaternion.Angle(closedRotations[flap], panels[flap].rotation), .05f);
                    }
                    camera.transform.LookAt(drop.transform);
                    Physics.SyncTransforms();
                    Assert.IsTrue(interaction.TryOpenFocusedContainer());
                }
                Assert.IsTrue(interaction.Window.SelectAt(box.Grid,item.X,item.Y));
                Assert.IsTrue(interaction.Window.EquipSelected());
                Assert.AreSame(item,equipment.Get(item.Data.Slot.Value));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
                yield return null;
                yield return null;
                Assert.IsFalse(interaction.IsOpen);
                Assert.IsTrue(drop == null);
            }
            Assert.AreSame(battery,chest.Contents.Items.Single());
            Assert.AreEqual(52,chest.Durability);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            oldKeyboard?.MakeCurrent();
            if (equipment.Get(WearableSlot.ChestRig) == chest) equipment.TryUnequip(WearableSlot.ChestRig,storage);
            if (equipment.Get(WearableSlot.Backpack) == bag) equipment.TryUnequip(WearableSlot.Backpack,storage);
            if (previousChest?.Owner == storage) equipment.TryEquip(previousChest);
            if (previousBag?.Owner == storage) equipment.TryEquip(previousBag);
        }
    }

    static void CaptureWhenRequested(Camera camera)
    {
        string path = System.Environment.GetEnvironmentVariable("NIGHTFALL_GROUND_CAPTURE");
        if (string.IsNullOrEmpty(path)) return;
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var originalTarget = camera.targetTexture;
        var originalActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1600,900,24);
        var image = new Texture2D(1600,900,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .03f;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0,0,1600,900),0,0);
            image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally
        {
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            camera.targetTexture = originalTarget;
            RenderTexture.active = originalActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
    }
}
