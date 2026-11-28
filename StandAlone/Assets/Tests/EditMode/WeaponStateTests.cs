using NUnit.Framework;
using Nightfall;

public class WeaponStateTests
{
    [TestCase(10)]
    [TestCase(30)]
    [TestCase(60)]
    [TestCase(144)]
    public void HoldingFireDelivers850RoundsPerMinuteAcrossFrameRates(int framesPerSecond)
    {
        var gun = new WeaponState();
        Assert.IsTrue(gun.TryFire(0f));
        float frameTime = 1f / framesPerSecond;
        float lastShot = 0f;
        for (int frame = 1; frame <= 3 * framesPerSecond && gun.Rounds > 0; frame++)
        {
            float now = frame / (float)framesPerSecond;
            while (gun.TryFire(now, frameTime)) lastShot = now;
        }
        float scheduledLastShot = (WeaponState.Capacity - 1) * 60f / 850f;
        Assert.AreEqual(0, gun.Rounds);
        Assert.That(lastShot, Is.InRange(scheduledLastShot, scheduledLastShot + frameTime));
    }

    [Test] public void ContinuousSprintPressWaitsHalfASecondAndStartsANewBeat()
    {
        var gun = new WeaponState();
        gun.BeginSprintFireDelay(2f);
        Assert.IsFalse(gun.TryFire(2f));
        Assert.IsFalse(gun.TryFire(2.499f, .1f));
        Assert.AreEqual(WeaponState.Capacity, gun.Rounds);
        Assert.IsTrue(gun.TryFire(2.5f, .1f));
        Assert.IsFalse(gun.TryFire(2.5f, .1f));
        Assert.IsTrue(gun.TryFire(2.5f + WeaponState.ShotInterval));
    }

    [Test] public void ReleasingSprintClickAllowsANewWalkingPress()
    {
        var gun = new WeaponState();
        gun.BeginSprintFireDelay(1f);
        Assert.IsFalse(gun.TryFire(1.1f));
        gun.ReleaseTrigger();
        Assert.IsTrue(gun.TryFire(1.2f));
        Assert.AreEqual(WeaponState.Capacity - 1, gun.Rounds);
    }

    [Test] public void PressingAgainAfterIdleStartsANewBeat()
    {
        var gun = new WeaponState();
        Assert.IsTrue(gun.TryFire(0f));
        Assert.IsTrue(gun.TryFire(2f));
        Assert.IsFalse(gun.TryFire(2.05f, .05f));
        Assert.IsTrue(gun.TryFire(2.071f, .021f));
    }

    [Test] public void CadenceAndEmptyMagazineDoNotConsumeExtraRounds()
    {
        var gun = new WeaponState();
        Assert.IsTrue(gun.TryFire(0));
        Assert.IsFalse(gun.TryFire(.05f));
        Assert.AreEqual(29, gun.Rounds);
        for(int i=1;i<30;i++) Assert.IsTrue(gun.TryFire(i*.2f));
        Assert.AreEqual(0, gun.Rounds);
        Assert.IsFalse(gun.TryFire(10));
    }
    [Test] public void ReloadBlocksShootingAndCannotRestartItsTimer()
    {
        var pockets = new GridInventory(1, 1);
        var gun = new WeaponState(AmmoFamily.Nato556, 30, pockets, new WearableLoadout());
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("ammo_556_1"))));
        Assert.IsFalse(gun.BeginReload(0));
        gun.TryFire(0);
        Assert.IsTrue(gun.BeginReload(.2f));
        Assert.IsFalse(gun.BeginReload(.5f));
        Assert.IsFalse(gun.TryFire(1));
        gun.Tick(1.7f); Assert.AreEqual(29, gun.Rounds);
        gun.Tick(1.81f); Assert.AreEqual(30, gun.Rounds);
        Assert.IsFalse(gun.IsReloading);
        Assert.IsTrue(gun.TryFire(1.81f));
    }

    [TestCase(AmmoFamily.Nato556, "556")]
    [TestCase(AmmoFamily.Soviet762, "762")]
    [TestCase(AmmoFamily.Hybrid68, "68")]
    public void PartialStacksLoadInOrderAndOnlyOnCompletion(AmmoFamily family, string id)
    {
        var pockets = new GridInventory(2, 1);
        var equipment = new WearableLoadout();
        var chest = new GridItem(ItemCatalog.Get("chest_canvas"));
        Assert.IsTrue(equipment.TryEquip(chest));
        var gun = new WeaponState(family, 5, pockets, equipment);
        for (int i = 0; i < 5; i++) Assert.IsTrue(gun.TryFire(i));
        var wrong = new GridItem(ItemCatalog.Get("ammo_9_1"));
        Assert.IsTrue(pockets.TryPack(wrong));
        Assert.IsFalse(gun.BeginReload(5));
        var low = new GridItem(ItemCatalog.Get($"ammo_{id}_2"), true, 1);
        var high = new GridItem(ItemCatalog.Get($"ammo_{id}_6"), true, 2);
        Assert.IsTrue(pockets.TryPack(low));
        Assert.IsTrue(chest.Contents.TryPack(high));
        Assert.IsTrue(gun.BeginReload(6));
        gun.CancelReload();
        gun.Tick(8);
        Assert.AreEqual(0, gun.Rounds);
        Assert.AreEqual(3, gun.AvailableRounds);
        Assert.IsTrue(gun.BeginReload(9));
        var ground = new GridInventory(4, 4);
        Assert.IsTrue(equipment.TryUnequip(WearableSlot.ChestRig, ground));
        gun.Tick(11);
        Assert.AreEqual(1, gun.Rounds);
        Assert.AreEqual(2, high.AmmoCount);
        Assert.IsNull(low.Owner);
        Assert.IsTrue(equipment.TryEquip(chest));
        Assert.IsTrue(gun.BeginReload(12));
        gun.Tick(14);
        gun.Tick(15);
        Assert.AreEqual(3, gun.Rounds);
        foreach (var expected in new[] {low.Data, high.Data, high.Data})
        {
            Assert.IsTrue(gun.TryFire(20 - gun.Rounds));
            Assert.AreSame(expected, gun.LastFiredRound);
        }
        Assert.IsFalse(gun.TryFire(25));
        Assert.AreEqual(30, wrong.AmmoCount);
        Assert.IsNull(high.Owner);
    }
}
