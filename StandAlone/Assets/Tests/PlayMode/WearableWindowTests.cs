using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class WearableWindowTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator BackpackShowsTheEquippedWeaponModelsInAllFourSlots()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var view = Object.FindFirstObjectByType<SceneView>();
        view.inventory.OpenBackpack();
        Assert.IsTrue(view.inventory.IsOpen);
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        bool hasSpear = gun.GetCarriedWeapon(CarrySlot.Secondary) == CarriedWeapon.McxSpear;
        CheckWeaponCard("主武器", "M4A1", "InventoryPrimaryWeapon");
        CheckWeaponCard("副武器", hasSpear ? "MCX SPEAR" : "AKMN",
            hasSpear ? "Phase2Weapons/McxSpearIcon" : "Phase2Weapons/AkmnIcon");
        CheckWeaponCard("手枪", "手枪", "Phase2Weapons/SidearmIcon");
        CheckWeaponCard("近战武器", "短刀", "Phase2Weapons/KnifeIcon");
        view.inventory.Close();
        gun.motor.SetInputEnabled(true);
        Assert.IsTrue(gun.TrySwapSecondary());
        yield return WeaponSwitchTests.FinishSwitch(gun);
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        view = Object.FindFirstObjectByType<SceneView>();
        view.inventory.OpenBackpack();
        CheckWeaponCard("副武器", hasSpear ? "AKMN" : "MCX SPEAR",
            hasSpear ? "Phase2Weapons/AkmnIcon" : "Phase2Weapons/McxSpearIcon");
        view.inventory.Close();
    }

    static void CheckWeaponCard(string slotName, string weaponName, string iconPath)
    {
        var card = GameObject.Find(slotName + "槽");
        Assert.IsNotNull(card, slotName);
        Assert.IsTrue(card.GetComponentsInChildren<Text>().Any(t => t.text == weaponName), weaponName);
        var grid = card.transform.Find(slotName + "格子");
        Assert.IsNotNull(grid);
        var capacity = card.GetComponentsInChildren<Text>().Single(t => t.text == "5 × 2");
        Canvas.ForceUpdateCanvases();
        Assert.Greater(capacity.cachedTextGenerator.vertexCount, 4, "The grid dimensions must render inside the card.");
        Assert.AreEqual(10,grid.Cast<Transform>().Count(child => child.name == "Cell"));
        var rect = (RectTransform)grid;
        Assert.AreEqual(2.5f,rect.rect.width / rect.rect.height,.001f);
        var icon = grid.Find("Items").GetComponentsInChildren<Image>().Single(image => image.sprite);
        Assert.IsTrue(icon.enabled, iconPath);
        Assert.IsNotNull(icon.sprite, iconPath);
        Assert.AreSame(Resources.Load<Sprite>(iconPath), icon.sprite);
    }

    static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == name);
        Assert.IsTrue(button.IsInteractable(), name);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.IsNotEmpty(hits, $"{name} at {pointer.position}, screen {Screen.width} × {Screen.height}, depth {button.targetGraphic.depth}, display {pointer.displayIndex}");
        Assert.AreSame(button.gameObject, ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject), name);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    static void Equip(InventoryWindow window, GridItem item)
    {
        Assert.IsTrue(window.SelectAt(item.Owner, item.X, item.Y));
        Click("装备所选物品");
        Assert.AreSame(item, InventorySession.Equipment.Get(item.Data.Slot.Value));
    }

    static Vector2 CellCenter(RectTransform root,int x,int y)
    {
        var firstCell = root.Find("Cell") as RectTransform;
        float cell = firstCell ? firstCell.rect.width + 2 : InventoryGridView.Cell;
        var local = new Vector3((x+.5f)*cell,-(y+.5f)*cell);
        return RectTransformUtility.WorldToScreenPoint(null,root.TransformPoint(local));
    }

    static void Drag(InventoryWindow window, GridItem item, RectTransform source, RectTransform destination,int x,int y)
    {
        Canvas.ForceUpdateCanvases();
        var previousMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            var from = CellCenter(source,item.X,item.Y);
            var to = CellCenter(destination,x,y);
            InputSystem.QueueStateEvent(mouse,new MouseState { position = from }.WithButton(MouseButton.Left));
            InputSystem.Update();
            window.Tick(0);
            Assert.AreSame(item,window.Selected);
            var icon = GameObject.Find("拖拽物品图标").GetComponent<Image>();
            Assert.IsFalse(icon.enabled);
            if (Vector2.Distance(from,to) > 8)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState { position = to }.WithButton(MouseButton.Left));
                InputSystem.Update();
                window.Tick(0);
                Assert.IsTrue(icon.enabled);
                Assert.AreSame(Resources.Load<Sprite>(item.Data.IconPath),icon.sprite);
                Assert.That(icon.color.a,Is.InRange(.1f,.9f));
                Assert.IsFalse(icon.raycastTarget);
                Assert.IsNull(GameObject.Find("Placement preview"));
                Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(icon.rectTransform,to));
            }
            InputSystem.QueueStateEvent(mouse,new MouseState { position = to });
            InputSystem.Update();
            window.Tick(0);
            Assert.IsFalse(icon.enabled);
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            previousMouse?.MakeCurrent();
        }
    }

    static void DoubleClick(InventoryWindow window, GridItem item, RectTransform source)
    {
        Drag(window,item,source,source,item.X,item.Y);
        Drag(window,item,source,source,item.X,item.Y);
    }

    [UnityTest]
    public IEnumerator SearchWeaponCrateSwapDragToStorageAndRestoreSlot()
    {
        yield return SceneManager.LoadSceneAsync(SceneCatalog.Range.Id);
        yield return null;
        var box = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None)
            .Single(b => b.displayName == "武器箱");
        var found = box.Grid.Items[0];
        var loadout = InventorySession.Weapons;
        var slot = WeaponLoadout.PreferredSlot(found.Data.Weapon);
        var equipped = loadout.Grid(slot);
        var original = loadout.Get(slot);
        Assert.IsNotNull(original);
        var interaction = Object.FindFirstObjectByType<SceneView>().inventory;
        var motor = interaction.view.player;
        motor.enabled = false;
        interaction.enabled = false;
        motor.GetComponent<CharacterController>().enabled = false;
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        motor.transform.position = box.transform.position + new Vector3(0,-.25f,-1.5f);
        motor.view.transform.LookAt(box.transform.position);
        motor.SetInputEnabled(true);
        Physics.SyncTransforms();
        var equipment = InventorySession.Equipment;
        var previousPack = equipment.Get(WearableSlot.Backpack);
        var returns = new GridInventory(10,10);
        var pack = new GridItem(ItemCatalog.Get("bag_expedition"));
        Assert.IsTrue(equipment.TryEquip(pack,returns));
        try
        {
            Assert.IsTrue(interaction.TryOpenFocusedContainer());
            var window = interaction.Window;
            Assert.AreSame(box,window.Container);
            yield return WaitForInventoryInput();
            var crateGrid = (RectTransform)GameObject.Find("目标物品").transform.Find("Grid");
            var storageGrid = (RectTransform)GameObject.Find("背包格子").transform;
            string[] labels = { "", "主武器", "副武器", "手枪", "近战武器" };
            var slotGrid = (RectTransform)GameObject.Find(labels[(int)slot]+"格子").transform;
            Assert.IsFalse(window.SelectAt(box.Grid,found.X,found.Y));
            window.Tick(QualityInfo.Seconds(found.Data.Quality));
            Assert.IsFalse(box.Search.Complete);
            Assert.IsTrue(window.SelectAt(box.Grid,found.X,found.Y));
            Assert.IsFalse(window.EquipSelected(),"The displaced gun would return to a crate that is still being searched");
            window.CancelSelection();
            window.Tick(120);
            var wrong = slot == CarrySlot.Melee ? CarrySlot.Primary : CarrySlot.Melee;
            Assert.IsTrue(window.SelectAt(box.Grid,found.X,found.Y));
            Assert.IsFalse(window.PlaceAt(loadout.Grid(wrong),0,0));
            window.CancelSelection();
            DoubleClick(window,found,crateGrid);
            Assert.AreSame(found,loadout.Get(slot));
            Assert.AreSame(box.Grid,original.Owner);
            CaptureWhenRequested(motor.view,"NIGHTFALL_WEAPON_INVENTORY_CAPTURE");
            Drag(window,found,slotGrid,storageGrid,0,0);
            Assert.AreSame(pack.Contents,found.Owner);
            Assert.IsNull(loadout.Get(slot));
            Drag(window,original,crateGrid,slotGrid,4,1);
            Assert.AreSame(original,loadout.Get(slot));
        }
        finally
        {
            interaction.Close();
            if (original.Owner != equipped) loadout.TryMove(original,equipped,0,0,false);
            if (previousPack != null) equipment.TryEquip(previousPack,returns);
            else equipment.TryUnequip(WearableSlot.Backpack,returns);
        }
    }

    [UnityTest]
    public IEnumerator PersonalPocketStaysAboveScrollingWornGrids()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        var equipment = new WearableLoadout();
        var pack = new GridItem(ItemCatalog.Get("bag_expedition"));
        equipment.TryEquip(new GridItem(ItemCatalog.Get("chest_patrol")),null);
        equipment.TryEquip(new GridItem(ItemCatalog.Get("armor_heavy")),null);
        equipment.TryEquip(pack,null);
        var battery = new GridItem(ItemCatalog.Get("battery"));
        Assert.IsTrue(pack.Contents.TryPlace(battery,0,pack.Contents.Height-1,false));
        var window = new InventoryWindow(new GridInventory(4,1),() => {},equipment);
        var previous = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            window.Show();
            yield return null;
            var grid = (RectTransform)GameObject.Find("背包格子").transform;
            var wornIcon = GameObject.Find("背包穿戴图标").GetComponent<Image>();
            Assert.AreSame(Resources.Load<Sprite>(pack.Data.IconPath), wornIcon.sprite);
            Assert.Less(wornIcon.transform.position.x, grid.position.x);
            var clip = (RectTransform)GameObject.Find("收纳可视区").transform;
            var point = CellCenter(grid,0,battery.Y);
            Assert.IsNull(GameObject.Find("护甲格子"));
            var pocket = (RectTransform)GameObject.Find("随身储物格子").transform;
            Assert.AreEqual(pocket.rect.height*4,pocket.rect.width);
            Vector3 pinned = pocket.position;
            Assert.IsFalse(RectTransformUtility.RectangleContainsScreenPoint(clip,point));
            var scroll = clip.parent.GetComponentInChildren<Scrollbar>();
            var content = (RectTransform)grid.parent;
            var cursor = RectTransformUtility.WorldToScreenPoint(null,clip.TransformPoint(clip.rect.center));
            void Wheel(float delta)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState { position = cursor,scroll = new Vector2(0,delta) });
                InputSystem.Update();
                window.Tick(0);
            }
            for (int i = 0; i < 12; i++) Wheel(120);
            Assert.AreEqual(0,content.anchoredPosition.y,.01f);
            for (int i = 0; i < 12; i++) Wheel(-120);
            Assert.AreEqual(content.rect.height - clip.rect.height,content.anchoredPosition.y,.01f);
            Wheel(120);
            Assert.Less(scroll.value,1,"Reversing direction at the end must move immediately");
            scroll.value = 1;
            Canvas.ForceUpdateCanvases();
            point = CellCenter(grid,0,battery.Y);
            Assert.AreEqual(pinned,pocket.position);
            Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(clip,point));
            InputSystem.QueueStateEvent(mouse,new MouseState { position = point }.WithButton(MouseButton.Left));
            InputSystem.Update();
            window.Tick(0);
            Assert.AreSame(battery,window.Selected);
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            previous?.MakeCurrent();
            window.Dispose();
        }
    }

    [UnityTest]
    public IEnumerator SearchEquipSwapAndReopenWornStorageInMenu()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var interaction = Object.FindFirstObjectByType<SceneView>().inventory;
        var box = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Single(b => b.displayName == "穿戴装备箱");
        UseLootFixture(box, "chest_canvas", "bag_sling", "armor_duty", "chest_patrol", "bag_hiking",
            "chest_modular", "armor_patrol", "bag_expedition", "armor_heavy");
        var motor = interaction.view.player;
        motor.enabled = false;
        interaction.enabled = false;
        motor.GetComponent<CharacterController>().enabled = false;
        motor.transform.position = box.transform.position + new Vector3(0,-.4f,-1.5f);
        motor.view.transform.LookAt(box.transform.position);
        motor.SetInputEnabled(true);
        Physics.SyncTransforms();
        Assert.IsTrue(interaction.TryOpenFocusedContainer());
        Assert.AreSame(box, interaction.Window.Container);
        yield return WaitForInventoryInput();

        var window = interaction.Window;
        var equipment = InventorySession.Equipment;
        var personal = InventorySession.Backpack;
        var chest = box.Grid.Items.Single(i => i.Data.Id == "chest_canvas");
        var pack = box.Grid.Items.Single(i => i.Data.Id == "bag_sling");
        var armor = box.Grid.Items.Single(i => i.Data.Id == "armor_duty");
        var replacement = box.Grid.Items.Single(i => i.Data.Id == "chest_patrol");
        var battery = new GridItem(ItemCatalog.Get("battery"));
        Assert.IsTrue(personal.TryPack(battery));
        Assert.IsFalse(window.SelectAt(box.Grid,chest.X,chest.Y));
        window.Tick(QualityInfo.Seconds(chest.Data.Quality));
        var source = (RectTransform)GameObject.Find("目标物品").transform.Find("Grid");
        DoubleClick(window,chest,source);
        Assert.AreSame(chest,equipment.Get(WearableSlot.ChestRig));
        Assert.IsTrue(window.SelectAt(personal,battery.X,battery.Y));
        Assert.IsFalse(window.PlaceAt(box.Grid,0,0));
        Assert.IsTrue(window.PlaceAt(chest.Contents,0,0));
        chest.Durability = 63;

        // Exchange the fourth item while the fifth and later items are still concealed.
        var next = box.Grid.Items.Single(i => i.Data.Id == "bag_hiking");
        window.Tick(QualityInfo.Seconds(pack.Data.Quality) + QualityInfo.Seconds(armor.Data.Quality) +
            QualityInfo.Seconds(replacement.Data.Quality));
        Assert.AreEqual(4,box.Search.Found);
        Assert.IsFalse(next.Revealed);
        DoubleClick(window,replacement,source);
        Assert.AreSame(replacement,equipment.Get(WearableSlot.ChestRig));
        Assert.AreSame(box.Grid,chest.Owner);
        Assert.AreSame(battery,chest.Contents.At(0,0));
        DoubleClick(window,chest,source);
        Assert.AreSame(chest,equipment.Get(WearableSlot.ChestRig));
        Assert.AreSame(box.Grid,replacement.Owner);
        Assert.AreEqual(4,box.Search.Found);
        Assert.AreEqual(9,box.Search.Total);
        Assert.IsFalse(next.Revealed);
        window.Tick(QualityInfo.Seconds(next.Data.Quality));
        Assert.IsTrue(next.Revealed);
        Assert.AreEqual(5,box.Search.Found);
        window.Tick(60);
        var chestGrid = (RectTransform)GameObject.Find("胸挂格子").transform;
        Drag(window,armor,source,chestGrid,0,0);
        Assert.AreSame(box.Grid,armor.Owner,"Overlapping the battery must leave the armor in the crate");
        window.CancelSelection();
        Drag(window,armor,source,chestGrid,1,0);
        Assert.AreSame(chest.Contents,armor.Owner,"Drop from the loot panel into the visible chest grid");
        var packSlot = (RectTransform)GameObject.Find("背包槽").transform;
        Drag(window,pack,source,packSlot,0,0);
        Assert.AreSame(pack,equipment.Get(WearableSlot.Backpack));
        Equip(window,armor);
        var sections = GameObject.Find("装备收纳列表").GetComponentsInChildren<RectTransform>();
        Assert.AreEqual(2,sections.Count(r => r.name.EndsWith("格子")));
        CaptureWhenRequested(motor.view);

        // Reserve the smaller rig's footprint in the backpack. The larger rig cannot return there yet.
        var large = box.Grid.Items.Single(i => i.Data.Id == "chest_modular");
        Equip(window,large);
        Assert.IsTrue(window.SelectAt(box.Grid,chest.X,chest.Y));
        Assert.IsTrue(window.PlaceAt(pack.Contents,0,0));
        var packGrid = (RectTransform)GameObject.Find("背包格子").transform;
        var filler = new List<GridItem>();
        for (int y = 0; y < pack.Contents.Height; y++)
            for (int x = 0; x < pack.Contents.Width; x++)
            {
                var item = new GridItem(battery.Data);
                if (pack.Contents.TryPlace(item,x,y,false)) filler.Add(item);
            }
        var status = GameObject.Find("Backpack and container").GetComponentsInChildren<Text>()
            .Single(label => label.text.StartsWith("已放置："));
        string before = status.text;
        DoubleClick(window,chest,packGrid);
        Assert.AreSame(large,equipment.Get(WearableSlot.ChestRig));
        Assert.AreEqual(before,status.text);
        var chestSlot = (RectTransform)GameObject.Find("胸挂槽").transform;
        Drag(window,chest,packGrid,chestSlot,0,0);
        Assert.AreEqual(before,status.text);
        Assert.AreSame(chest,window.Selected);
        Assert.AreSame(pack.Contents,chest.Owner);
        Assert.AreSame(battery,chest.Contents.At(0,0));
        var removed = new GridInventory(10,10);
        foreach (var item in filler) Assert.IsTrue(removed.TryPack(item));
        Drag(window,chest,packGrid,chestSlot,0,0);
        Assert.AreSame(chest,equipment.Get(WearableSlot.ChestRig));
        Assert.AreSame(pack.Contents,large.Owner);

        // Unload in the map, then exchange the same instance through its physical container.
        // The newly shown button receives its raycast depth on the next canvas render.
        yield return null;
        Click("卸下胸挂");
        Assert.IsNull(equipment.Get(WearableSlot.ChestRig));
        var ground = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None)
            .Single(candidate => candidate.Grid.Items.Contains(chest));
        Assert.AreNotSame(box,ground);
        Assert.AreSame(battery,chest.Contents.At(0,0));
        Assert.AreEqual(63,chest.Durability);
        Assert.IsTrue(ground.Search.Complete);
        Equip(window,large);
        interaction.Close();
        motor.view.transform.LookAt(ground.transform.position);
        Physics.SyncTransforms();
        Assert.IsTrue(interaction.TryOpenFocusedContainer());
        Assert.AreSame(ground,window.Container);
        yield return WaitForInventoryInput();
        source = (RectTransform)GameObject.Find("目标物品").transform.Find("Grid");
        DoubleClick(window,chest,source);
        Assert.AreSame(chest,equipment.Get(WearableSlot.ChestRig));
        Assert.AreSame(large,ground.Grid.Items.Single());
        Assert.AreSame(battery,chest.Contents.At(0,0));
        interaction.Close();

        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        interaction = Object.FindFirstObjectByType<SceneView>().inventory;
        interaction.OpenBackpack();
        yield return null;
        window = interaction.Window;
        Assert.IsNull(GameObject.Find("目标物品").transform.Find("Grid"));
        Assert.AreSame(equipment,InventorySession.Equipment);
        Assert.AreSame(chest,equipment.Get(WearableSlot.ChestRig));
        Assert.AreSame(armor,equipment.Get(WearableSlot.Armor));
        Assert.AreSame(pack,equipment.Get(WearableSlot.Backpack));
        Assert.AreEqual(63,chest.Durability);
        Assert.IsTrue(window.SelectAt(chest.Contents,0,0));
        Assert.AreSame(battery,window.Selected);
        Assert.IsTrue(window.PlaceAt(pack.Contents,0,0));
        Assert.IsFalse(window.Unequip(WearableSlot.Backpack),"The menu has no ground to receive an item");
        Assert.AreSame(pack,equipment.Get(WearableSlot.Backpack));
        Assert.AreSame(battery,pack.Contents.At(0,0));
        foreach (var slot in new[] { WearableSlot.ChestRig,WearableSlot.Armor,WearableSlot.Backpack })
            Assert.IsTrue(equipment.TryUnequip(slot,removed));
        interaction.Close();
    }

    static void CaptureWhenRequested(Camera camera,string variable = "NIGHTFALL_WEARABLE_CAPTURE")
    {
        string path = System.Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrEmpty(path)) return;
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var canvas = GameObject.Find("Backpack and container").GetComponent<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1600,900,24);
        var image = new Texture2D(1600,900,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            scaler.enabled = false;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .02f;
            canvas.scaleFactor = 1;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0,0,1600,900),0,0);
            image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            scaler.enabled = true;
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
            Canvas.ForceUpdateCanvases();
        }
    }
}
