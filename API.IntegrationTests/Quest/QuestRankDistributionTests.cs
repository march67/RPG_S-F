namespace BackBase.API.IntegrationTests.Quest;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

[Trait("Category", "Integration")]
public sealed class QuestRankDistributionTests
{
    // RNG consumption order in Generate: [rankRoll, flavorIndex, cost, xpSharePercent, classIndex],
    // followed by EnemyLoadoutFactory.BuildGenerated which consumes 1 NextDouble (fraction window)
    // + 9 NextInt zeros (per-input jitter) + 1 NextInt (armor percent of class cap).
    // Only the first int (rankRoll) drives rank selection; the rest keep Generate happy.
    // flavorIndex is drawn immediately after the rank roll (0 picks the first flavor in the rank pool).
    private const int FixedFlavorIndex = 0;
    private const int FixedCost = 2;
    private const int FixedXpSharePercent = 50;
    private const int FixedClassIndex = 0;
    private const int FixedArmorDraw = 0;
    private const double FixedFractionDraw = 0.0;

    private static DeterministicRandomSource DrawWithRoll(int rankRoll) =>
        new(
            intSequence: new[]
            {
                rankRoll, FixedFlavorIndex, FixedCost, FixedXpSharePercent, FixedClassIndex,
                0, 0, 0, 0, 0, 0, 0, 0, 0,
                FixedArmorDraw
            },
            doubleSequence: new[] { FixedFractionDraw });

    // -------------------------------------------------------------------------
    // RankScore — pure function, direct assertions
    // -------------------------------------------------------------------------

    [Fact]
    public void RankScore_Level1_OnlyFAndEAreDrawable()
    {
        Assert.Equal(80, QuestGenerator.RankScore(QuestRank.F, 1));
        Assert.Equal(20, QuestGenerator.RankScore(QuestRank.E, 1));
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.D, 1));
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.C, 1));
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.B, 1));
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.A, 1));
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.S, 1));
    }

    [Fact]
    public void RankScore_RankD_UnlocksAtLevel2_NotLevel1()
    {
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.D, 1));
        Assert.Equal(1, QuestGenerator.RankScore(QuestRank.D, 2));
    }

    [Fact]
    public void RankScore_RankC_StartsAtZeroOnUnlockLevel_DrawableNextLevel()
    {
        // C unlocks at level 6 with 0 start points => not drawable at 6, drawable at 7.
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.C, 6));
        Assert.Equal(1, QuestGenerator.RankScore(QuestRank.C, 7));
    }

    [Fact]
    public void RankScore_RankS_StartsAtZeroOnUnlockLevel_DrawableNextLevel()
    {
        // S unlocks at level 21 with 0 start points => not drawable at 21, drawable at 22.
        Assert.Equal(0, QuestGenerator.RankScore(QuestRank.S, 21));
        Assert.Equal(1, QuestGenerator.RankScore(QuestRank.S, 22));
    }

    [Fact]
    public void RankScore_RankF_ClampsAtMaxWeight()
    {
        // 80 + (21 - 1) = 100 exactly; level 100 stays clamped at 100.
        Assert.Equal(100, QuestGenerator.RankScore(QuestRank.F, 21));
        Assert.Equal(100, QuestGenerator.RankScore(QuestRank.F, 100));
    }

    [Fact]
    public void RankScore_Level100_EveryRankIsDrawable()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
            Assert.True(
                QuestGenerator.RankScore(rank, 100) > 0,
                $"Rank {rank} must be drawable at level 100 (score was {QuestGenerator.RankScore(rank, 100)}).");
    }

    // -------------------------------------------------------------------------
    // Weighted draw — end-to-end via Generate + DeterministicRandomSource
    // -------------------------------------------------------------------------

    [Fact]
    public void Generate_Level1_RollZero_SelectsRankF()
    {
        // L1 cumulatives: F[0,80), E[80,100). totalWeight = 100.
        var quest = QuestGenerator.Generate(1, 1, DrawWithRoll(0))[0];

        Assert.Equal(QuestRank.F, quest.Rank);
    }

    [Fact]
    public void Generate_Level1_RollAtMaxWeight_SelectsRankE()
    {
        // L1 cumulatives: F[0,80), E[80,100). totalWeight = 100 => max roll = 99 lands in E.
        var quest = QuestGenerator.Generate(1, 1, DrawWithRoll(99))[0];

        Assert.Equal(QuestRank.E, quest.Rank);
    }

    [Fact]
    public void Generate_Level7_RollInsideDBucket_SelectsRankD()
    {
        // L7 scores: F=86, E=26, D=6, C=1, B/A/S=0. totalWeight = 119.
        // Cumulatives: F[0,86), E[86,112), D[112,118), C[118,119).
        // roll = 112 is the first index of the D bucket.
        var quest = QuestGenerator.Generate(7, 1, DrawWithRoll(112))[0];

        Assert.Equal(QuestRank.D, quest.Rank);
    }

    [Fact]
    public void Generate_Level7_RollAtTopOfRange_SelectsNewlyUnlockedRankC()
    {
        // L7 cumulatives: F[0,86), E[86,112), D[112,118), C[118,119).
        // roll = 118 (= totalWeight-1) is the single C slot, proving C just became drawable.
        var quest = QuestGenerator.Generate(7, 1, DrawWithRoll(118))[0];

        Assert.Equal(QuestRank.C, quest.Rank);
    }
}
