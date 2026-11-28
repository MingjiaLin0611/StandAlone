using Nightfall;
using NUnit.Framework;

public class WeaponCarryTests
{
    [Test]
    public void EmptySlotsAndRepeatedRequestsLeavePossessionUnchanged()
    {
        var carry = new WeaponCarry(false);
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
    public void SecondaryExchangeCommitsOnlyWhenTheOldWeaponHasHolstered()
    {
        var carry = new WeaponCarry();
        Assert.IsTrue(carry.Select(CarrySlot.Secondary));
        Assert.AreEqual(CarrySlot.Primary, carry.Active);
        carry.Handoff();
        carry.FinishDraw();
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        Assert.AreEqual(CarriedWeapon.Akmn, carry.Get(carry.Active));
        Assert.IsFalse(carry.Select(CarrySlot.Primary));
        carry.Handoff();
        Assert.AreEqual(CarriedWeapon.McxSpear, carry.Get(carry.Active));
        Assert.IsFalse(carry.Select(CarrySlot.Secondary, true));
        carry.FinishDraw();
        Assert.IsTrue(carry.Select(CarrySlot.Secondary, true));
        carry.Handoff();
        Assert.AreEqual(CarriedWeapon.Akmn, carry.Get(carry.Active));
    }
}
