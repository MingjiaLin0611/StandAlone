using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public abstract class HideoutWorkshopFixture : GameInputFixture
{
    GridInventory previousPockets;
    WearableLoadout previousEquipment;
    Dictionary<string, double> orders, previousOrders;
    Keyboard keyboard, previousKeyboard;

    [SetUp]
    public void StartWorkshopSession()
    {
        previousPockets = InventorySession.Backpack;
        previousEquipment = InventorySession.Equipment;
        typeof(InventorySession).GetProperty(nameof(InventorySession.Backpack)).SetValue(null, new GridInventory(4, 1));
        typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment)).SetValue(null, new WearableLoadout());

        var installations = typeof(HideoutStation).Assembly.GetType("Nightfall.HideoutInstallations", true);
        orders = (Dictionary<string, double>)installations.GetField("deadlines",
            BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        previousOrders = new Dictionary<string, double>(orders);
        orders.Clear();
        previousKeyboard = Keyboard.current;
        keyboard = InputSystem.AddDevice<Keyboard>();
    }

    [UnityTearDown]
    public IEnumerator RestoreWorkshopSession()
    {
        try
        {
            if (SceneManager.GetActiveScene().name == SceneCatalog.Hideout.Id)
                yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu.Id);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            previousKeyboard?.MakeCurrent();
            orders.Clear();
            foreach (var order in previousOrders) orders.Add(order.Key, order.Value);
            typeof(InventorySession).GetProperty(nameof(InventorySession.Backpack)).SetValue(null, previousPockets);
            typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment)).SetValue(null, previousEquipment);
        }
    }

    protected IEnumerator KeyPress(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    protected static HideoutFacilityView Facility(string id) =>
        Object.FindObjectsByType<HideoutFacilityView>(FindObjectsSortMode.None).Single(view => view.FacilityId == id);

    protected IEnumerator OpenStation(string id, bool storage = false)
    {
        var scene = Object.FindFirstObjectByType<Nightfall.SceneView>();
        if (!scene.hideout.IsFirstPerson) yield return KeyPress(Key.V);
        Assert.IsTrue(scene.hideout.IsFirstPerson);
        var motor = scene.player;
        var lean = motor.GetComponent<FirstPersonLean>();
        var facility = Facility(id);
        var point = facility.transform.position;
        var controller = motor.GetComponent<CharacterController>();
        // Place a standing player in the aisle. Hold the aim pose through the input
        // frame so physical mouse motion and camera bob cannot alter the ray.
        motor.enabled = false;
        lean.enabled = false;
        try
        {
            controller.enabled = false;
            motor.transform.SetPositionAndRotation(facility.transform.TransformPoint(0, .025f, -1.8f),
                facility.transform.rotation);
            controller.enabled = true;
            var eye = motor.view;
            Assert.AreSame(eye, Camera.main);
            eye.transform.LookAt(point + Vector3.up * (facility.Level == 0 ? .005f : .55f));
            Physics.SyncTransforms();
            yield return null;
            var prompt = GameObject.Find("Facility prompt").GetComponent<Text>();
            StringAssert.Contains(facility.DisplayName, prompt.text, "The reticle should identify the aimed station.");
            yield return KeyPress(Key.F);
            Assert.AreEqual(storage, scene.inventory.IsOpen);
            Assert.AreEqual(!storage, GameObject.Find("Facility work order") != null,
                "F must open the panel for the aimed facility.");
            Assert.IsTrue(scene.InventoryOpen);
            Assert.IsFalse(motor.InputEnabled);
        }
        finally
        {
            lean.enabled = true;
            motor.enabled = true;
        }
    }

    protected static Button StationButton(string caption)
    {
        var panel = GameObject.Find("Facility work order");
        Assert.IsNotNull(panel);
        var button = panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == caption);
        Assert.IsNotNull(button, "Missing station button " + caption);
        return button;
    }

    static void Click(Button button)
    {
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
    }

    protected static void ClickStationButton(string caption)
    {
        var button = StationButton(caption);
        Assert.IsTrue(button.IsInteractable(), caption);
        Click(button);
    }

    protected static void CaptureStation(string name)
    {
        string directory = System.Environment.GetEnvironmentVariable("NIGHTFALL_STATION_CAPTURES");
        if (string.IsNullOrWhiteSpace(directory)) return;
        Directory.CreateDirectory(directory);
        var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
            .ToArray();
        var target = RenderTexture.GetTemporary(1600, 900, 24);
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            AimTrajectoryTests.SaveHudFrame(Camera.main, overlays, target, pixels, Path.Combine(directory, name + ".png"));
        }
        finally
        {
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }
    }

    protected IEnumerator BuildStation(string id)
    {
        var station = Facility(id);
        Assert.AreEqual(0, station.Level);
        yield return OpenStation(id);
        var cost = station.Station.InstallationCost;
        var before = cost.Select(i => FacilityRecipes.CountCarried(i.Item)).ToArray();
        var build = StationButton("建造设施 · 3 秒");
        Assert.IsTrue(build.IsInteractable());
        Click(build);
        Click(build);
        Assert.AreEqual(0, station.Level);
        Assert.Greater(station.InstallationRemaining, 0f);
        Assert.That(station.InstallationRemaining, Is.LessThanOrEqualTo(HideoutStation.InstallSeconds));
        for (int i = 0; i < cost.Count; i++)
            Assert.AreEqual(before[i] - cost[i].Count, FacilityRecipes.CountCarried(cost[i].Item));
        yield return new WaitForSecondsRealtime(HideoutStation.InstallSeconds + .1f);
        yield return null;
        Assert.AreEqual(1, station.Level);
        Assert.AreEqual(1, station.VisibleLevel);
    }
}

public class HideoutWorkshopFlowTests : HideoutWorkshopFixture
{
    [UnityTest]
    public IEnumerator BuildStationsSalvagePhoneAndCraftBoardThroughWorkOrders()
    {
        var pack = new GridItem(ItemCatalog.Get("bag_sling"));
        Assert.IsTrue(InventorySession.Equipment.TryEquip(pack));
        foreach (string id in new[] { "hex_nut", "hex_nut", "driver", "driver", "phone" })
            Assert.IsTrue(pack.Contents.TryPack(new GridItem(ItemCatalog.Get(id))));

        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        yield return BuildStation("SalvageBench");
        ClickStationButton("智能手机");
        CaptureStation("salvage");
        ClickStationButton("分解");
        Assert.AreEqual(0, FacilityRecipes.CountCarried(ItemCatalog.Get("phone")));
        Assert.AreEqual(3, FacilityRecipes.CountCarried(ItemCatalog.Get("electronic_parts")));
        yield return KeyPress(Key.Escape);
        var scene = Object.FindFirstObjectByType<Nightfall.SceneView>();
        Assert.IsFalse(scene.InventoryOpen);
        Assert.IsFalse(scene.IsPaused);
        Assert.IsTrue(scene.player.InputEnabled);

        yield return BuildStation("AssemblyBench");
        ClickStationButton("电路板");
        CaptureStation("assembly");
        ClickStationButton("制造");
        Assert.AreEqual(0, FacilityRecipes.CountCarried(ItemCatalog.Get("electronic_parts")));
        Assert.AreEqual(1, FacilityRecipes.CountCarried(ItemCatalog.Get("circuit_board")));
        yield return KeyPress(Key.Tab);
        Assert.IsFalse(scene.InventoryOpen);
        Assert.IsFalse(scene.inventory.IsOpen);
        Assert.IsTrue(scene.player.InputEnabled);

        yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu.Id);
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Hideout.Id);
        yield return null;
        Assert.AreEqual(1, Facility("SalvageBench").VisibleLevel);
        Assert.AreEqual(1, Facility("AssemblyBench").VisibleLevel);
        Assert.AreEqual(1, FacilityRecipes.CountCarried(ItemCatalog.Get("circuit_board")));
    }
}
