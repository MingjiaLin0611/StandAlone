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
        Assert.AreEqual(Vector3.right, brain.LastSeen);
        brain.Observe(true, Vector3.forward, .01f);
        Assert.AreEqual(GuardState.Engage, brain.State);
        Assert.AreEqual(Vector3.forward, brain.LastSeen);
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
