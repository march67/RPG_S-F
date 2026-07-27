namespace BackBase.API.IntegrationTests.Quest;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

[Trait("Category", "Integration")]
public sealed class QuestGeneratorScalingTests
{
    // First int consumed is the weighted rank roll (in [0, totalWeight-1]), NOT a rank value.
    // roll == 0 deterministically selects rank F (first rank with score > 0) at every level here,
    // because F always occupies the cumulative bucket [0, RankScore(F, level)).
    private const int RollSelectingRankF = 0;
    private const int ExpectedRankMultiplier = (int)QuestRank.F;

    // flavorIndex is drawn immediately after the rank roll (0 picks the first flavor in the rank pool).
    private const int FixedFlavorIndex = 0;
    private const int FixedCost = 2;
    private const int FixedXpSharePercent = 50;
    private const int FixedClassIndex = 0;
    private const int FixedArmorDraw = 0;
    private const double FixedFractionDraw = 0.0;

    // Int draw order per quest: [rankRoll, flavorIndex, cost, xpSharePercent, classIndex],
    // then EnemyLoadoutFactory.BuildGenerated consumes:
    //   1 NextDouble (fraction window draw)
    //   9 NextInt zeros for per-input jitter (strength, agility, intelligence, itemPrim, itemVit,
    //              itemCritPoints, itemCritDamage, weaponMin, weaponMax)
    //   1 NextInt for armor percent of class cap
    private static DeterministicRandomSource FixedDraw() =>
        new(
            intSequence: new[]
            {
                RollSelectingRankF, FixedFlavorIndex, FixedCost, FixedXpSharePercent, FixedClassIndex,
                0, 0, 0, 0, 0, 0, 0, 0, 0,
                FixedArmorDraw
            },
            doubleSequence: new[] { FixedFractionDraw });

    [Fact]
    public void RewardFactor_Level1_IsExactlyOne()
    {
        Assert.Equal(1.0, QuestGenerator.RewardFactor(1));
    }

    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(5, 2.0)]
    [InlineData(10, 3.25)]
    public void RewardFactor_FollowsSmoothedAdditiveCurve(int level, double expectedFactor)
    {
        // 1 + 0.25 * (level - 1); NOT a raw "* level" term.
        Assert.Equal(expectedFactor, QuestGenerator.RewardFactor(level), precision: 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void Generate_RollZero_SelectsRankF(int level)
    {
        var rng = FixedDraw();

        var quest = QuestGenerator.Generate(level, 1, rng)[0];

        Assert.Equal(QuestRank.F, quest.Rank);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void Generate_AppliedRewardFactor_EqualsSmoothedFactor_EmittedRaw(int level)
    {
        var rng = FixedDraw();

        var quest = QuestGenerator.Generate(level, 1, rng)[0];

        var expectedFactor = QuestGenerator.RewardFactor(level);
        Assert.Equal(expectedFactor, quest.AppliedRewardFactor, precision: 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void Generate_RewardsMatchSmoothedFormula(int level)
    {
        var rng = FixedDraw();

        var quest = QuestGenerator.Generate(level, 1, rng)[0];

        var rewardFactor = QuestGenerator.RewardFactor(level);
        var xpShare = FixedXpSharePercent / 100.0;
        var xpMax = QuestRewardConstants.XpPerPlayerLevel * rewardFactor * ExpectedRankMultiplier * FixedCost;
        var goldMax = QuestRewardConstants.GoldPerPlayerLevel * rewardFactor * ExpectedRankMultiplier * FixedCost;

        var expectedXp = (long)Math.Round(xpMax * xpShare, MidpointRounding.AwayFromZero);
        var expectedGold = (long)Math.Round(goldMax * (1 - xpShare), MidpointRounding.AwayFromZero);

        Assert.Equal(expectedXp, quest.Xp);
        Assert.Equal(expectedGold, quest.Gold);
    }

    [Fact]
    public void Generate_Level1_RewardsEqualBaselineWithNoScaling()
    {
        // Baseline at level 1: factor is exactly 1, so reward == base * rank * cost * share.
        var quest = QuestGenerator.Generate(1, 1, FixedDraw())[0];

        var xpShare = FixedXpSharePercent / 100.0;
        var baselineXpMax = QuestRewardConstants.XpPerPlayerLevel * ExpectedRankMultiplier * FixedCost;
        var baselineGoldMax = QuestRewardConstants.GoldPerPlayerLevel * ExpectedRankMultiplier * FixedCost;

        Assert.Equal(1.0, quest.AppliedRewardFactor);
        Assert.Equal((long)Math.Round(baselineXpMax * xpShare, MidpointRounding.AwayFromZero), quest.Xp);
        Assert.Equal((long)Math.Round(baselineGoldMax * (1 - xpShare), MidpointRounding.AwayFromZero), quest.Gold);
    }

    [Fact]
    public void Generate_RewardsIncreaseMonotonicallyAcrossLevels()
    {
        var level1 = QuestGenerator.Generate(1, 1, FixedDraw())[0];
        var level5 = QuestGenerator.Generate(5, 1, FixedDraw())[0];
        var level10 = QuestGenerator.Generate(10, 1, FixedDraw())[0];

        Assert.True(level5.Xp > level1.Xp, $"L5 xp {level5.Xp} should exceed L1 xp {level1.Xp}.");
        Assert.True(level10.Xp > level5.Xp, $"L10 xp {level10.Xp} should exceed L5 xp {level5.Xp}.");
        Assert.True(level5.Gold > level1.Gold, $"L5 gold {level5.Gold} should exceed L1 gold {level1.Gold}.");
        Assert.True(level10.Gold > level5.Gold, $"L10 gold {level10.Gold} should exceed L5 gold {level5.Gold}.");
    }

    [Fact]
    public void Generate_Level10_FarBelowOldRawLinearMagnitude()
    {
        // Old raw-linear curve scaled xpMax by "* level" (factor 10 at level 10).
        // Smoothed factor at level 10 is 3.25, so the reward must be far below the old magnitude.
        var quest = QuestGenerator.Generate(10, 1, FixedDraw())[0];

        var xpShare = FixedXpSharePercent / 100.0;
        var oldRawXpMax = QuestRewardConstants.XpPerPlayerLevel * 10 * ExpectedRankMultiplier * FixedCost;
        var oldRawExpectedXp = (long)Math.Round(oldRawXpMax * xpShare, MidpointRounding.AwayFromZero);

        Assert.True(quest.Xp < oldRawExpectedXp,
            $"Smoothed L10 xp {quest.Xp} must be far below old raw-linear xp {oldRawExpectedXp}.");
    }
}
