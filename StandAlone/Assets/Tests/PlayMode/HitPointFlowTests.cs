using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HitPointFlowTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator OneShotDamagesTheArmoredRangeBoardOnce()
    {
        yield return SceneManager.LoadSceneAsync("ShootingRange");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var target = Object.FindObjectsByType<RangeTarget>(FindObjectsSortMode.None)
            .OrderBy(board => Mathf.Abs(board.transform.position.x)).First();
        var armor = new GridItem(ItemCatalog.Get("armor_patrol"));
        Assert.IsTrue(target.Equipment.TryEquip(armor));
        gun.motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        gun.motor.SetInputEnabled(true);
        gun.motor.view.transform.LookAt(target.transform.position);
        Physics.SyncTransforms();
        int hits = 0;
        gun.SurfaceHit += collider => { if (collider.GetComponent<RangeTarget>() == target) hits++; };
        Assert.IsTrue(gun.TryShoot());
        Assert.IsFalse(gun.TryShoot());
        yield return null;
        Assert.AreEqual(1, hits);
        Assert.AreEqual(96f, target.Current);
        Assert.AreEqual(80f, armor.Durability);
    }

    [UnityTest]
    public IEnumerator IncomingHitUsesTheCurrentlyWornPlayerArmor()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var player = Object.FindFirstObjectByType<FirstPersonMotor>().GetComponent<HitPoints>();
        Assert.IsNotNull(player);
        var loadout = InventorySession.Equipment;
        var previous = loadout.Get(WearableSlot.Armor);
        var returnGrid = new GridInventory(8, 8);
        var armor = new GridItem(ItemCatalog.Get("armor_heavy"));
        Assert.IsTrue(loadout.TryEquip(armor, returnGrid));
        try
        {
            player.ApplyHit(20f, 1);
            Assert.AreEqual(9998f, player.Current);
            Assert.AreEqual(80f, armor.Durability);
            Assert.IsTrue(loadout.TryUnequip(WearableSlot.Armor, returnGrid));
            player.ApplyHit(20f, 1);
            Assert.AreEqual(9978f, player.Current);
            Assert.AreEqual(80f, armor.Durability);
        }
        finally
        {
            if (loadout.Get(WearableSlot.Armor) == armor)
                loadout.TryUnequip(WearableSlot.Armor, returnGrid);
            if (previous != null) loadout.TryEquip(previous);
        }
    }
}
