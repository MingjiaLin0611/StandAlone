using Nightfall;
using NUnit.Framework;
using UnityEngine;

public class EnemyBrainTests
{
    [Test]
    public void BriefSightingsMustBeContinuousBeforeEngaging()
    {
        var brain = new EnemyBrain();
        brain.Observe(true, Vector3.right, .3f);
        brain.Observe(false, default, .1f);
        brain.Observe(true, Vector3.right, .3f);
        Assert.AreEqual(GuardState.Patrol, brain.State);
        brain.Observe(true, Vector3.right, .2f);
        Assert.AreEqual(GuardState.Engage, brain.State);
    }

    [Test]
    public void LastSightingIsFrozenUntilReacquisition()
    {
        var brain = new EnemyBrain();
        brain.Observe(true, Vector3.right, .5f);
        brain.Observe(false, Vector3.left, .1f);
        brain.Investigate(false, true, 10f);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        Assert.AreEqual(Vector3.right, brain.LastKnownPosition);
        brain.Observe(true, Vector3.forward, .01f);
        Assert.AreEqual(GuardState.Engage, brain.State);
        Assert.AreEqual(Vector3.forward, brain.LastKnownPosition);
    }

    [Test]
    public void HiddenNearbyPlayerIsTrackedUntilLeavingAwarenessRange()
    {
        var brain = new EnemyBrain();
        brain.Observe(false, Vector3.left, .02f, nearby: true);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        Assert.AreEqual(Vector3.left, brain.LastKnownPosition);
        brain.Investigate(true, true, 2f);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        brain.Observe(false, Vector3.right, .02f, nearby: true);
        brain.Investigate(false, false, .02f);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        Assert.AreEqual(Vector3.right, brain.LastKnownPosition);

        brain.Observe(false, Vector3.forward, .02f);
        brain.Investigate(true, true, 1f);
        Assert.AreEqual(Vector3.right, brain.LastKnownPosition);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        brain.Investigate(true, true, .6f);
        Assert.AreEqual(GuardState.Patrol, brain.State);
    }

    [Test]
    public void NearbyPlayerIsEngagedImmediatelyOnlyWhileVisible()
    {
        var brain = new EnemyBrain();
        brain.Observe(true, Vector3.forward, .02f, nearby: true);
        Assert.AreEqual(GuardState.Engage, brain.State);
        brain.Observe(false, Vector3.left, .02f, nearby: true);
        Assert.AreEqual(GuardState.Investigate, brain.State);
        Assert.AreEqual(Vector3.left, brain.LastKnownPosition);
    }

    [TestCase(false, 0f, GuardState.Patrol)]
    [TestCase(true, .1f, GuardState.Investigate)]
    [TestCase(true, 2f, GuardState.Patrol)]
    public void InvestigationEndsAfterWaitingOrOnPathFailure(bool reachable, float wait, GuardState expected)
    {
        var brain = new EnemyBrain();
        brain.Observe(true, Vector3.one, .5f);
        brain.Observe(false, default, .1f);
        brain.Investigate(true, reachable, wait);
        Assert.AreEqual(expected, brain.State);
    }
}
