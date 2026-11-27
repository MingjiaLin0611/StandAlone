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
        var gun = new WeaponState();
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
}
