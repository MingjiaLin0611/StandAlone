using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class AmmunitionSourceTests
{
    [UnityTest]
    public IEnumerator WeaponCasesBesideAmmoCanBeSearchedAndLootedInBothMaps()
    {
        var equipment = InventorySession.Equipment;
        var previousBag = equipment.Get(WearableSlot.Backpack);
        var returnGrid = new GridInventory(8, 8);
        var bag = new GridItem(ItemCatalog.Get("bag_hiking"));
        Assert.IsTrue(equipment.TryEquip(bag, returnGrid));
        try
        {
            foreach (string scene in new[] { "TestMap", "ShootingRange" })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                var boxes = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None);
                var weapons = boxes.Single(box => box.displayName == "武器箱");
                var ammunition = boxes.Single(box => box.displayName == "弹药补给箱");
                Assert.Less(Vector3.Distance(weapons.transform.position, ammunition.transform.position), 4f, scene);

                var interaction = Object.FindFirstObjectByType<LootInteraction>();
                var motor = interaction.view.player;
                Assert.Less(Vector3.Distance(motor.transform.position, weapons.transform.position), 4f, scene);
                motor.enabled = false;
                motor.GetComponent<CharacterController>().enabled = false;
                motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
                motor.transform.position = weapons.transform.position + new Vector3(0, -.25f, -1.5f);
                motor.view.transform.LookAt(weapons.transform.position);
                motor.SetInputEnabled(true);
                Physics.SyncTransforms();
                Assert.IsTrue(interaction.TryOpenFocusedContainer(), scene);

                var rifle = weapons.Grid.Items.Single(item => item.Data.Id == "weapon_m4a1");
                Assert.IsFalse(interaction.Window.SelectAt(weapons.Grid, rifle.X, rifle.Y));
                interaction.Window.Tick(120f);
                Assert.IsTrue(weapons.Search.Complete);
                Assert.IsTrue(interaction.Window.SelectAt(weapons.Grid, rifle.X, rifle.Y));
                int row = scene == "TestMap" ? 0 : 2;
                Assert.IsTrue(interaction.Window.PlaceAt(bag.Contents, 0, row));
                Assert.AreSame(bag.Contents, rifle.Owner);
                interaction.Close();
            }
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
        finally
        {
            if (previousBag == null) equipment.TryUnequip(WearableSlot.Backpack, returnGrid);
            else equipment.TryEquip(previousBag);
        }
    }

    [UnityTest]
    public IEnumerator BothPlayableScenesSupplySearchableAmmoForAMixedMagazine()
    {
        foreach (string scene in new[] { "TestMap", "ShootingRange" })
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var boxes = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None);
            var matches = boxes.Where(source => source.displayName == "弹药补给箱").ToArray();
            Assert.AreEqual(1, matches.Length, $"{scene}: expected one searchable ammo crate among " +
                string.Join(", ", boxes.Select(source => source.displayName)));
            var crate = matches[0];
            Assert.IsNotNull(crate.GetComponent<Collider>(), scene);
            Assert.IsTrue(crate.GetComponent<Collider>().enabled, scene);
            CollectionAssert.AreEquivalent(ItemCatalog.Ammunition, crate.Grid.Items.Select(item => item.Data));
            Assert.IsTrue(crate.Grid.Items.All(item => !item.Revealed && item.AmmoCount == 30));
            crate.Search.Tick(120);
            Assert.IsTrue(crate.Search.Complete);
            var stack = crate.Grid.Items.Single(item => item.Data.Id == "ammo_68_4");
            var bag = new GridInventory(1, 1);
            Assert.IsTrue(bag.TryPack(stack));
            var loadout = new WeaponLoadout();
            Assert.IsTrue(loadout.Grid(CarrySlot.Primary).TryPlace(loadout.Reserve, 0, 0, false));
            var holder = new WeaponCarry(loadout, bag, new WearableLoadout());
            var gun = holder.HeldItem.Magazine;
            Assert.IsTrue(gun.TryFire(0));
            Assert.IsTrue(gun.BeginReload(holder, 1, 1.6f));
            gun.Tick(3);
            Assert.AreEqual(29, stack.AmmoCount);
            for (int i = 0; i < gun.MagazineCapacity - 1; i++)
            {
                Assert.IsTrue(gun.TryFire(3 + i));
                Assert.AreEqual(1, gun.LastFiredRound.AmmoTier);
            }
            Assert.IsTrue(gun.TryFire(3 + gun.MagazineCapacity));
            Assert.AreSame(stack.Data, gun.LastFiredRound);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
