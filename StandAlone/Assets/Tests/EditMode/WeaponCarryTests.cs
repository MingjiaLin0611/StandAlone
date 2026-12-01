using Nightfall;
using NUnit.Framework;

public class WeaponCarryTests
{
    [Test]
    public void EmptySlotsAndRepeatedRequestsLeavePossessionUnchanged()
    {
        var loadout = new WeaponLoadout();
        Assert.IsTrue(new GridInventory(5, 2).TryPack(loadout.Get(CarrySlot.Primary)));
        var carry = new WeaponCarry(loadout, new GridInventory(4, 1), new WearableLoadout());
        Assert.AreEqual(CarrySlot.Unarmed, carry.Active);
        Assert.IsFalse(carry.Select(CarrySlot.Primary));
        Assert.IsFalse(carry.Select(CarrySlot.Unarmed));
        Assert.IsTrue(carry.Select(CarrySlot.Sidearm));
        carry.Handoff();
        Assert.AreEqual(CarrySlot.Sidearm, carry.Active);
        Assert.IsTrue(carry.IsSwitching);
        Assert.IsFalse(carry.Select(CarrySlot.Melee));
        carry.FinishDraw();
        Assert.IsFalse(carry.Select(CarrySlot.Sidearm));
        Assert.IsTrue(carry.Select(CarrySlot.Unarmed));
        carry.Handoff();
        Assert.IsFalse(carry.IsSwitching);
    }

    [Test]
    public void SwappingThroughAnEmptySecondarySlotReturnsTheSameItemToReserve()
    {
        var loadout = new WeaponLoadout();
        var standby = loadout.Reserve;
        Assert.IsTrue(new GridInventory(5, 2).TryPack(loadout.Get(CarrySlot.Secondary)));
        var carry = new WeaponCarry(loadout, new GridInventory(4, 1), new WearableLoadout());
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        carry.Handoff();
        carry.FinishDraw();
        Assert.AreSame(standby, carry.HeldItem);
        Assert.IsNull(loadout.Reserve);
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        carry.Handoff();
        Assert.AreSame(standby, loadout.Reserve);
        Assert.AreEqual(CarrySlot.Unarmed, carry.Active);
        Assert.IsFalse(carry.IsSwitching);
    }

    [Test]
    public void SecondaryExchangeCommitsOnlyWhenTheOldWeaponHasHolstered()
    {
        var loadout = new WeaponLoadout();
        var carry = new WeaponCarry(loadout, new GridInventory(4, 1), new WearableLoadout());
        Assert.IsTrue(carry.Select(CarrySlot.Secondary));
        Assert.AreEqual(CarrySlot.Primary, carry.Active);
        carry.Handoff();
        carry.FinishDraw();
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        Assert.AreEqual(CarriedWeapon.Akmn, carry.HeldItem.Data.Weapon);
        Assert.IsFalse(carry.Select(CarrySlot.Primary));
        carry.Handoff();
        Assert.AreEqual(CarriedWeapon.McxSpear, carry.HeldItem.Data.Weapon);
        Assert.IsFalse(carry.Select(CarrySlot.Secondary, true));
        carry.FinishDraw();
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        carry.Handoff();
        Assert.AreEqual(CarriedWeapon.Akmn, carry.HeldItem.Data.Weapon);
    }
}
