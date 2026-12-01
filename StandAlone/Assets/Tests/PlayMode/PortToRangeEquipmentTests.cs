using System;
using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class PortToRangeEquipmentTests : GameInputFixture
{
    static void Search(LootInteraction interaction, LootContainer box)
    {
        var motor = interaction.view.player;
        motor.transform.position = box.transform.position + new Vector3(0, -.4f, -1.5f);
        motor.view.transform.LookAt(box.transform.position);
        motor.SetInputEnabled(true);
        Physics.SyncTransforms();
        Assert.IsTrue(interaction.TryOpenFocusedContainer(), box.name);
        interaction.Window.Tick(120f);
        Assert.IsTrue(box.Search.Complete);
    }

    static void Press(Keyboard keyboard, Key key, PlayerWeapon gun)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        gun.SendMessage("UpdateWeapon", true);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }

    static void AdvanceUntil(PlayerWeapon gun, Func<bool> finished)
    {
        Assert.Greater(Time.deltaTime, 0f);
        int limit = Mathf.CeilToInt(10f / Time.deltaTime);
        for (int frame = 0; frame <= limit; frame++)
        {
            if (finished()) return;
            gun.SendMessage("UpdateWeapon", true);
        }
        Assert.Fail("Weapon action did not complete within ten seconds of gameplay.");
    }

    [UnityTest]
    public IEnumerator PortLootFeedsSpearAfterTravelAndDamagesArmoredBoard()
    {
        var oldBag = InventorySession.Backpack;
        var oldEquipment = InventorySession.Equipment;
        var bagProperty = typeof(InventorySession).GetProperty(nameof(InventorySession.Backpack));
        var equipmentProperty = typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment));
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            // Give this run its own inventory, including the WeaponState references created on scene load.
            bagProperty.SetValue(null, new GridInventory(4, 1));
            equipmentProperty.SetValue(null, new WearableLoadout());
            yield return SceneManager.LoadSceneAsync("TestMap");
            yield return null;
            var interaction = Object.FindFirstObjectByType<LootInteraction>();
            var motor = interaction.view.player;
            motor.enabled = false;
            motor.GetComponent<CharacterController>().enabled = false;
            motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
            var boxes = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None);
            var wearables = boxes.Single(box => box.name == "Wearable supply crate");
            UseLootFixture(wearables, "armor_duty", "armor_patrol");
            var armor = wearables.Grid.Items.Single(item => item.Data.Id == "armor_patrol");
            Assert.IsFalse(armor.Revealed);
            Search(interaction, wearables);
            var firstArmor = wearables.Grid.Items.Single(item => item.Data.Id == "armor_duty");
            Assert.IsTrue(interaction.Window.SelectAt(wearables.Grid, firstArmor.X, firstArmor.Y));
            Assert.IsTrue(interaction.Window.EquipSelected());
            Assert.IsTrue(interaction.Window.SelectAt(wearables.Grid, armor.X, armor.Y));
            Assert.IsTrue(interaction.Window.EquipSelected());
            interaction.Close();

            Assert.AreSame(wearables.Grid, firstArmor.Owner);
            var supplies = boxes.Single(box => box.displayName == "弹药补给箱");
            UseLootFixture(supplies, "ammo_68_3");
            var stack = supplies.Grid.Items.Single(item => item.Data.Id == "ammo_68_3");
            Assert.IsFalse(stack.Revealed);
            Search(interaction, supplies);
            Assert.IsTrue(interaction.Window.SelectAt(supplies.Grid, stack.X, stack.Y));
            Assert.IsTrue(interaction.Window.PlaceAt(InventorySession.Backpack, 0, 0));
            interaction.Close();
            motor.GetComponent<HitPoints>().ApplyHit(20f, 1);
            Assert.AreEqual(80f, armor.Durability);

            SceneFlow.Instance.Extract();
            yield return new WaitUntil(() => !SceneFlow.Instance.IsLoading);
            Assert.AreEqual(SceneCatalog.MainMenu.Id, SceneManager.GetActiveScene().name);
            SceneFlow.Instance.Load(SceneCatalog.Range.Id);
            yield return new WaitUntil(() => !SceneFlow.Instance.IsLoading);
            Assert.AreEqual(SceneCatalog.Range.Id, SceneManager.GetActiveScene().name);
            yield return null;
            Assert.AreSame(armor, InventorySession.Equipment.Get(WearableSlot.Armor));
            Assert.AreEqual(80f, armor.Durability);
            Assert.AreSame(InventorySession.Backpack, stack.Owner);
            var gun = Object.FindFirstObjectByType<PlayerWeapon>();
            motor = gun.motor;
            motor.SetInputEnabled(true);
            motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
            Press(keyboard, Key.Digit5, gun);
            AdvanceUntil(gun, () => !gun.IsSwitching);
            Assert.AreEqual(CarriedWeapon.McxSpear, gun.GetCarriedWeapon(gun.ActiveSlot));
            var magazine = gun.State;
            int full = magazine.Rounds;
            int reserve = stack.AmmoCount;
            Assert.AreEqual(magazine.MagazineCapacity, full);
            Assert.GreaterOrEqual(reserve, full);

            // Empty the starter magazine into the backstop so the next shot must use port loot.
            var target = Object.FindObjectsByType<RangeTarget>(FindObjectsSortMode.None)
                .OrderBy(board => Mathf.Abs(board.transform.position.x)).First();
            for (int shot = 0; shot < full; shot++)
            {
                motor.view.transform.LookAt(target.transform.position + Vector3.right * 2f);
                int before = magazine.Rounds;
                AdvanceUntil(gun, gun.TryShoot);
                Assert.AreEqual(before - 1, magazine.Rounds);
                Assert.AreEqual(1, magazine.LastFiredRound.AmmoTier);
            }
            Assert.AreEqual(0, magazine.Rounds);
            Assert.AreEqual(100f, target.Current);
            Press(keyboard, Key.R, gun);
            Assert.IsTrue(magazine.IsReloading);
            Assert.AreEqual(reserve, stack.AmmoCount);
            AdvanceUntil(gun, () => !magazine.IsReloading);
            Assert.AreEqual(full, magazine.Rounds);
            Assert.AreEqual(reserve, stack.AmmoCount + magazine.Rounds);

            var boardArmor = new GridItem(ItemCatalog.Get("armor_patrol"));
            Assert.IsTrue(target.Equipment.TryEquip(boardArmor));
            motor.view.transform.LookAt(target.transform.position);
            Physics.SyncTransforms();
            Assert.IsTrue(gun.TryShoot());
            Assert.AreSame(stack.Data, magazine.LastFiredRound);
            Assert.AreEqual(80f, target.Current);
            Assert.AreEqual(98f, boardArmor.Durability);
            Assert.AreEqual(reserve - 1, stack.AmmoCount + magazine.Rounds);
        }
        finally
        {
            bagProperty.SetValue(null, oldBag);
            equipmentProperty.SetValue(null, oldEquipment);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            oldKeyboard?.MakeCurrent();
            oldMouse?.MakeCurrent();
        }
    }
}
