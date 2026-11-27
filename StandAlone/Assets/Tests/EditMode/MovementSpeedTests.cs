using NUnit.Framework;
using Nightfall;
public class MovementSpeedTests
{
    [TestCase(false,false,3.5f)]
    [TestCase(true,false,6f)]
    [TestCase(false,true,1.5f)]
    [TestCase(true,true,1.5f)]
    public void HeldModifiersChooseExpectedSpeed(bool sprint,bool quiet,float expected)
    { Assert.AreEqual(expected,MovementSpeed.Resolve(sprint,quiet)); }
}
