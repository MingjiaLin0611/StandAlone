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
            var gun = new WeaponState(AmmoFamily.Hybrid68, 2, bag, new WearableLoadout());
            Assert.IsTrue(gun.TryFire(0));
            Assert.IsTrue(gun.BeginReload(1));
            gun.Tick(3);
            Assert.AreEqual(29, stack.AmmoCount);
            Assert.IsTrue(gun.TryFire(3));
            Assert.AreEqual(1, gun.LastFiredRound.AmmoTier);
            Assert.IsTrue(gun.TryFire(4));
            Assert.AreSame(stack.Data, gun.LastFiredRound);
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
