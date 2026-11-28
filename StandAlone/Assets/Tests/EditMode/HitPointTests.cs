using System.Collections;
using Nightfall;
using NUnit.Framework;

public class HitPointTests
{
    static IEnumerable LevelPairs()
    {
        float[] expectedLoss = { 20f, 5f, 4f, 3f, 2f, 1f };
        for (int roundLevel = 1; roundLevel <= 6; roundLevel++)
        for (int armorLevel = 1; armorLevel <= 6; armorLevel++)
        {
            int difference = System.Math.Max(0, armorLevel - roundLevel);
            yield return new TestCaseData(roundLevel, armorLevel, expectedLoss[difference], difference > 0 ? 20f : 2f)
                .SetName($"Round{roundLevel}_Armor{armorLevel}");
        }
    }

    static GridItem Armor(int level) => new GridItem(new ItemData("fixture", "Fixture", "Fixture",
        ItemQuality.White, 1, 1, "", WearableSlot.Armor, armorLevel: level));

    [TestCaseSource(nameof(LevelPairs))]
    public void LevelPairUsesPreHitDurability(int roundLevel, int armorLevel, float healthLoss, float wear)
    {
        var health = new HitPointState();
        var armor = Armor(armorLevel);
        health.ApplyHit(20f, roundLevel, armor);
        Assert.AreEqual(100f - healthLoss, health.Current);
        Assert.AreEqual(100f - wear, armor.Durability);
    }

    [TestCase(1f)]
    [TestCase(20f)]
    public void BreakingHitKeepsProtectionUntilFollowingHit(float remainingDurability)
    {
        var health = new HitPointState();
        var armor = Armor(3);
        armor.Durability = remainingDurability;
        health.ApplyHit(20f, 1, armor);
        Assert.AreEqual(96f, health.Current);
        Assert.AreEqual(0f, armor.Durability);
        health.ApplyHit(20f, 1, armor);
        Assert.AreEqual(76f, health.Current);
        Assert.AreEqual(0f, armor.Durability);
    }

    [Test]
    public void UnarmoredHitsApplyFullDamageAndStopAtZero()
    {
        var health = new HitPointState();
        health.ApplyHit(35f, 3, null);
        Assert.AreEqual(65f, health.Current);
        health.ApplyHit(100f, 1, null);
        Assert.AreEqual(0f, health.Current);
    }
}
