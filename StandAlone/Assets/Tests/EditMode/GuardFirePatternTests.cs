using Nightfall;
using NUnit.Framework;

public class GuardFirePatternTests
{
    [Test]
    public void HeldAimAlternatesShortBurstAndSingleWithRecovery()
    {
        var magazine = new WeaponState();
        var fire = new GuardFirePattern();
        Assert.IsTrue(fire.TryFire(magazine, 0f));
        Assert.IsFalse(fire.TryFire(magazine, .01f));
        Assert.IsTrue(fire.TryFire(magazine, .08f));
        Assert.IsTrue(fire.TryFire(magazine, .16f));
        Assert.IsFalse(fire.TryFire(magazine, .5f));
        Assert.IsTrue(fire.TryFire(magazine, .82f));
        Assert.IsFalse(fire.TryFire(magazine, .91f));
        Assert.AreEqual(26, magazine.Rounds);
    }

    [Test]
    public void BreakingSightCancelsRemainingShots()
    {
        var magazine = new WeaponState();
        var fire = new GuardFirePattern();
        Assert.IsTrue(fire.TryFire(magazine, 0f));
        fire.Interrupt(.03f);
        Assert.IsFalse(fire.TryFire(magazine, .25f));
        Assert.IsTrue(fire.TryFire(magazine, .69f));
        Assert.IsFalse(fire.TryFire(magazine, .8f));
    }
}
