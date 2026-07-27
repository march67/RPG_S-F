using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class EnemyGenerator
{
    public static double EnemyFactor(int level) =>
        LevelScaling.Smoothed(EnemyGenerationConstants.EnemyLevelScalingStep, level);

    public static GeneratedEnemy Generate(int playerLevel, QuestRank rank, IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(playerLevel);

        var characterClass = PickRandomClass(rng);
        var weaknessFactor = ResolveWeaknessFactor(rank);

        var totalBudget =
            EnemyGenerationConstants.AttributeLevelBudgetBase
            * EnemyGenerationConstants.EnemyBudgetMultiplier
            * EnemyFactor(playerLevel)
            * weaknessFactor;

        var primaryBudget = totalBudget * EnemyGenerationConstants.PrimaryAttributeBudgetShare;
        var secondaryBudget = (totalBudget - primaryBudget) / 2.0;

        var primaryLevel = ToAttributeLevel(primaryBudget);
        var secondaryLevel = ToAttributeLevel(secondaryBudget);

        var (strengthLevel, agilityLevel, intelligenceLevel) =
            DistributeByPrimary(characterClass, primaryLevel, secondaryLevel);

        // Legacy admin preview path: enemies default to their class natural cap; the per-rank armor
        // ladder lives in EnemyLoadoutFactory.BuildGenerated.
        var profile = CharacterClassDefinitions.Profiles[characterClass];

        return new GeneratedEnemy(
            EnemyNamesByRank.NamesByRank[rank],
            characterClass,
            playerLevel,
            strengthLevel,
            agilityLevel,
            intelligenceLevel,
            CombatBalanceConstants.CritChanceLevel,
            profile.ArmorPercent);
    }

    internal static CharacterClass PickRandomClass(IRandomSource rng)
    {
        var classes = Enum.GetValues<CharacterClass>();
        var index = rng.NextInt(0, classes.Length - 1);
        return classes[index];
    }

    private static double ResolveWeaknessFactor(QuestRank rank)
    {
        var rankIndex = (int)rank - 1;
        return EnemyGenerationConstants.WeaknessFactorAtLowestRank
               + rankIndex / (double)EnemyGenerationConstants.HighestRankIndex
               * EnemyGenerationConstants.WeaknessFactorRankSpan;
    }

    private static (int strength, int agility, int intelligence) DistributeByPrimary(
        CharacterClass characterClass,
        int primaryLevel,
        int secondaryLevel)
    {
        var primaryAttribute = CharacterClassDefinitions.Profiles[characterClass].PrimaryAttribute;
        return primaryAttribute switch
        {
            PrimaryAttribute.Strength => (primaryLevel, secondaryLevel, secondaryLevel),
            PrimaryAttribute.Agility => (secondaryLevel, primaryLevel, secondaryLevel),
            PrimaryAttribute.Intelligence => (secondaryLevel, secondaryLevel, primaryLevel),
            _ => throw new DomainException(CommonDomainErrors.UnknownPrimaryAttribute)
        };
    }

    private static int ToAttributeLevel(double budget) =>
        Math.Max(1, (int)Math.Round(budget, MidpointRounding.AwayFromZero));
}
