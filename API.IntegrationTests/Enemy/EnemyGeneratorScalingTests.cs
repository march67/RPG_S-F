namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

[Trait("Category", "Integration")]
public sealed class EnemyGeneratorScalingTests
{
    private const int WarriorClassIndex = 0;

    private static DeterministicRandomSource WarriorDraw() =>
        new(intSequence: [WarriorClassIndex]);

    [Fact]
    public void EnemyFactor_Level1_IsExactlyOne()
    {
        Assert.Equal(1.0, EnemyGenerator.EnemyFactor(1));
    }

    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(5, 1.8)]
    [InlineData(10, 2.8)]
    public void EnemyFactor_FollowsSmoothedAdditiveCurve(int level, double expectedFactor)
    {
        // 1 + 0.20 * (level - 1); NOT a raw "* level" term.
        Assert.Equal(expectedFactor, EnemyGenerator.EnemyFactor(level), precision: 10);
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.S)]
    public void Generate_Level1_BudgetAnchoredAt15(QuestRank rank)
    {
        // At level 1, EnemyFactor == 1.0, so totalBudget = 15 * weaknessFactor(rank).
        var enemy = EnemyGenerator.Generate(1, rank, WarriorDraw());

        var (expectedStrength, expectedAgility, expectedIntelligence) =
            ExpectedAttributeLevels(level: 1, rank, CharacterClass.Warrior);

        Assert.Equal(expectedStrength, enemy.StrengthLevel);
        Assert.Equal(expectedAgility, enemy.AgilityLevel);
        Assert.Equal(expectedIntelligence, enemy.IntelligenceLevel);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(10)]
    public void Generate_HigherLevel_MatchesSmoothedBudget(int level)
    {
        const QuestRank rank = QuestRank.C;
        var enemy = EnemyGenerator.Generate(level, rank, WarriorDraw());

        var (expectedStrength, expectedAgility, expectedIntelligence) =
            ExpectedAttributeLevels(level, rank, CharacterClass.Warrior);

        Assert.Equal(expectedStrength, enemy.StrengthLevel);
        Assert.Equal(expectedAgility, enemy.AgilityLevel);
        Assert.Equal(expectedIntelligence, enemy.IntelligenceLevel);
    }

    [Fact]
    public void Generate_HigherLevel_StrongerThanLevel1ButNotRawLinear()
    {
        const QuestRank rank = QuestRank.C;

        var level1 = EnemyGenerator.Generate(1, rank, WarriorDraw());
        var level10 = EnemyGenerator.Generate(10, rank, WarriorDraw());

        var level1Total = AttributeTotal(level1);
        var level10Total = AttributeTotal(level10);

        Assert.True(level10Total > level1Total,
            $"L10 attribute total {level10Total} should exceed L1 total {level1Total}.");

        // Old curve added a raw "5 * level" term on top of the base 15; at level 10 that base
        // alone would have been 15 + 50 = 65 (~4.3x the level-1 base of 15). The smoothed factor
        // at level 10 is 2.8, so the scaled total must be far below the old raw-linear magnitude.
        const double oldRawLinearBudgetFactorAtLevel10 = (15.0 + 5.0 * 10) / 15.0;
        var smoothedFactorAtLevel10 = EnemyGenerator.EnemyFactor(10);
        Assert.True(smoothedFactorAtLevel10 < oldRawLinearBudgetFactorAtLevel10,
            $"Smoothed factor {smoothedFactorAtLevel10} must be far below old raw-linear factor {oldRawLinearBudgetFactorAtLevel10}.");
        Assert.True(level10Total < level1Total * oldRawLinearBudgetFactorAtLevel10,
            $"L10 total {level10Total} must stay below old raw-linear magnitude {level1Total * oldRawLinearBudgetFactorAtLevel10}.");
    }

    private static int AttributeTotal(GeneratedEnemy enemy) =>
        enemy.StrengthLevel + enemy.AgilityLevel + enemy.IntelligenceLevel;

    private static (int strength, int agility, int intelligence) ExpectedAttributeLevels(
        int level,
        QuestRank rank,
        CharacterClass characterClass)
    {
        var weaknessFactor = ExpectedWeaknessFactor(rank);
        var totalBudget =
            EnemyGenerationConstants.AttributeLevelBudgetBase
            * EnemyGenerationConstants.EnemyBudgetMultiplier
            * EnemyGenerator.EnemyFactor(level)
            * weaknessFactor;

        var primaryBudget = totalBudget * EnemyGenerationConstants.PrimaryAttributeBudgetShare;
        var secondaryBudget = (totalBudget - primaryBudget) / 2.0;

        var primaryLevel = Math.Max(1, (int)Math.Round(primaryBudget, MidpointRounding.AwayFromZero));
        var secondaryLevel = Math.Max(1, (int)Math.Round(secondaryBudget, MidpointRounding.AwayFromZero));

        var primaryAttribute = CharacterClassDefinitions.Profiles[characterClass].PrimaryAttribute;
        return primaryAttribute switch
        {
            PrimaryAttribute.Strength => (primaryLevel, secondaryLevel, secondaryLevel),
            PrimaryAttribute.Agility => (secondaryLevel, primaryLevel, secondaryLevel),
            PrimaryAttribute.Intelligence => (secondaryLevel, secondaryLevel, primaryLevel),
            _ => throw new InvalidOperationException("Unknown primary attribute.")
        };
    }

    private static double ExpectedWeaknessFactor(QuestRank rank)
    {
        var rankIndex = (int)rank - 1;
        return EnemyGenerationConstants.WeaknessFactorAtLowestRank
               + rankIndex / (double)EnemyGenerationConstants.HighestRankIndex
               * EnemyGenerationConstants.WeaknessFactorRankSpan;
    }
}
