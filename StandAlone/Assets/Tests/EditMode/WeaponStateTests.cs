using NUnit.Framework;
using Nightfall;

public class WeaponStateTests
{
    [TestCase("weapon_m4a1", 850, 1f, 2.8f, 3.8636f)]
    [TestCase("weapon_akmn", 750, 1.15f, 3.2857f, 3.9f)]
    [TestCase("weapon_mcx_spear", 750, 1.35f, 3.6044f, 3.7247f)]
    [TestCase("weapon_sidearm", 180, .7f, 1.45f, 1.75f)]
    public void LootedWeaponHasItsOwnShotIntervalAndReloadProfile(string id, int rpm, float recoil,
        float reload, float emptyReload)
    {
        var state = new GridItem(ItemCatalog.Get(id)).Magazine;
        Assert.AreEqual(rpm, state.Handling.Rpm);
        Assert.AreEqual(recoil, state.Handling.RecoilScale);
        Assert.AreEqual(reload, state.Handling.ReloadDuration(false));
        Assert.AreEqual(emptyReload, state.Handling.ReloadDuration(true));
        Assert.IsTrue(state.TryFire(0f));
        Assert.IsFalse(state.TryFire(60f / rpm - .0001f));
        Assert.IsTrue(state.TryFire(60f / rpm));
    }

    [Test]
    public void SprintPistolPressAllowsOneShotAndEarlyClicksCannotQueueAnother()
    {
        var pistol = new GridItem(ItemCatalog.Get("weapon_sidearm")).Magazine;
        pistol.BeginSprintFireDelay(0);
        Assert.IsFalse(pistol.TryFireInput(.499f, .1f));
        Assert.IsTrue(pistol.TryFireInput(.5f, .1f));
        Assert.IsFalse(pistol.TryFireInput(1f, .1f));
        pistol.ReleaseTrigger();
        Assert.IsTrue(pistol.TryFireInput(1f, .1f));
        pistol.ReleaseTrigger();
        Assert.IsFalse(pistol.TryFireInput(1.2f, .1f));
        Assert.IsFalse(pistol.TryFireInput(1.5f, .1f));
        pistol.ReleaseTrigger();
        Assert.IsTrue(pistol.TryFireInput(1.51f, .1f));
    }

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
    [Test]
    public void TransferredRifleReloadsOnlyFromItsCurrentHolder()
    {
        var firstSlots = new WeaponLoadout();
        var secondSlots = new WeaponLoadout();
        var firstPockets = new GridInventory(1, 1);
        var secondPockets = new GridInventory(1, 1);
        var firstAmmo = new GridItem(ItemCatalog.Get("ammo_556_2"), true, 3);
        var secondAmmo = new GridItem(ItemCatalog.Get("ammo_556_4"), true, 5);
        Assert.IsTrue(firstPockets.TryPack(firstAmmo));
        Assert.IsTrue(secondPockets.TryPack(secondAmmo));
        var first = new WeaponCarry(firstSlots, firstPockets, new WearableLoadout());
        var second = new WeaponCarry(secondSlots, secondPockets, new WearableLoadout());
        var rifle = first.HeldItem;
        var gun = rifle.Magazine;
        Assert.IsTrue(gun.TryFire(0));
        Assert.IsFalse(gun.BeginReload(second, 1, 1));
        Assert.IsTrue(gun.BeginReload(first, 1, 1));
        var crate = new GridInventory(5, 2);
        Assert.IsTrue(crate.TryPack(rifle));
        Assert.IsTrue(secondSlots.Grid(CarrySlot.Primary).TryPlace(rifle, 0, 0, false));
        gun.Tick(2);
        Assert.AreEqual(29, gun.Rounds);
        Assert.AreEqual(3, firstAmmo.AmmoCount);
        Assert.AreEqual(5, secondAmmo.AmmoCount);
        Assert.IsTrue(second.RefreshHeldItem());
        second.FinishDraw();
        Assert.IsFalse(gun.BeginReload(first, 3, 1));
        Assert.IsTrue(gun.BeginReload(second, 3, 1));
        gun.Tick(4);
        gun.Tick(5);
        Assert.AreEqual(30, gun.Rounds);
        Assert.AreEqual(3, firstAmmo.AmmoCount);
        Assert.AreEqual(4, secondAmmo.AmmoCount);
    }

    [Test]
    public void HolsteringAndReequippingCannotResumeThePreviousReload()
    {
        var pockets = new GridInventory(1, 1);
        var ammo = new GridItem(ItemCatalog.Get("ammo_556_1"), true, 2);
        Assert.IsTrue(pockets.TryPack(ammo));
        var holder = new WeaponCarry(new WeaponLoadout(), pockets, new WearableLoadout());
        var gun = holder.HeldItem.Magazine;
        Assert.IsTrue(gun.TryFire(0));
        Assert.IsTrue(gun.BeginReload(holder, 1, 1));
        Assert.IsTrue(holder.Select(CarrySlot.Unarmed));
        Assert.IsFalse(gun.IsReloading);
        Assert.IsFalse(gun.BeginReload(holder, 1, 1));
        holder.Handoff();
        Assert.IsTrue(holder.Select(CarrySlot.Primary));
        holder.Handoff();
        holder.FinishDraw();
        gun.Tick(2);
        Assert.AreEqual(29, gun.Rounds);
        Assert.AreEqual(2, ammo.AmmoCount);
    }

    [Test] public void ReloadBlocksShootingAndCannotRestartItsTimer()
    {
        var pockets = new GridInventory(1, 1);
        var holder = new WeaponCarry(new WeaponLoadout(), pockets, new WearableLoadout());
        var gun = holder.HeldItem.Magazine;
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("ammo_556_1"))));
        Assert.IsFalse(gun.BeginReload(holder, 0));
        gun.TryFire(0);
        Assert.IsTrue(gun.BeginReload(holder, .2f));
        Assert.IsFalse(gun.BeginReload(holder, .5f));
        Assert.IsFalse(gun.TryFire(1));
        gun.Tick(1.7f); Assert.AreEqual(29, gun.Rounds);
        gun.Tick(3.01f); Assert.AreEqual(30, gun.Rounds);
        Assert.IsFalse(gun.IsReloading);
        Assert.IsTrue(gun.TryFire(3.01f));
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
        var loadout = new WeaponLoadout();
        var rifles = new[] { loadout.Get(CarrySlot.Primary), loadout.Get(CarrySlot.Secondary), loadout.Reserve };
        var rifle = System.Array.Find(rifles, item => item.Data.MagazineFamily == family);
        Assert.IsTrue(loadout.Grid(CarrySlot.Primary).TryPlace(rifle, 0, 0, false));
        var holder = new WeaponCarry(loadout, pockets, equipment);
        var gun = holder.HeldItem.Magazine;
        for (int i = 0; i < gun.MagazineCapacity; i++) Assert.IsTrue(gun.TryFire(i * .1f));
        var wrong = new GridItem(ItemCatalog.Get("ammo_9_1"));
        Assert.IsTrue(pockets.TryPack(wrong));
        Assert.IsFalse(gun.BeginReload(holder, 5));
        var low = new GridItem(ItemCatalog.Get($"ammo_{id}_2"), true, 1);
        var high = new GridItem(ItemCatalog.Get($"ammo_{id}_6"), true, 2);
        Assert.IsTrue(pockets.TryPack(low));
        Assert.IsTrue(chest.Contents.TryPack(high));
        Assert.IsTrue(gun.BeginReload(holder, 6));
        gun.CancelReload();
        gun.Tick(8);
        Assert.AreEqual(0, gun.Rounds);
        Assert.AreEqual(3, gun.AvailableRounds(holder));
        Assert.IsTrue(gun.BeginReload(holder, 9, 1.6f));
        var ground = new GridInventory(4, 4);
        Assert.IsTrue(equipment.TryUnequip(WearableSlot.ChestRig, ground));
        gun.Tick(11);
        Assert.AreEqual(1, gun.Rounds);
        Assert.AreEqual(2, high.AmmoCount);
        Assert.IsNull(low.Owner);
        Assert.IsTrue(equipment.TryEquip(chest));
        Assert.IsTrue(gun.BeginReload(holder, 12, 1.6f));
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
