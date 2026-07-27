using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class QuestGenerator
{
    private const int XpSharePercentMin = (int)(QuestRewardConstants.MinXpRewardShare * GameMath.PercentScale);
    private const int XpSharePercentMax = (int)(QuestRewardConstants.MaxXpRewardShare * GameMath.PercentScale);

    private static readonly IReadOnlySet<string> EmptyTitleSet = new HashSet<string>();

    public static double RewardFactor(int level) =>
        LevelScaling.Smoothed(QuestRewardConstants.RewardLevelScalingStep, level);

    public static IReadOnlyList<GeneratedQuest> Generate(int playerLevel, int count, IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(playerLevel);
        EnsureValidCount(count);

        var quests = new List<GeneratedQuest>(count);
        var usedTitles = new HashSet<string>();
        for (var i = 0; i < count; i++)
        {
            var quest = GenerateOneCore(playerLevel, usedTitles, rng);
            usedTitles.Add(quest.Title);
            quests.Add(quest);
        }

        return quests;
    }

    public static GeneratedQuest GenerateOne(int playerLevel, IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(playerLevel);
        return GenerateOneCore(playerLevel, EmptyTitleSet, rng);
    }

    public static GeneratedQuest GenerateOne(int playerLevel, IReadOnlySet<string> excludedTitles, IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(excludedTitles);
        DomainGuards.EnsureValidLevel(playerLevel);
        return GenerateOneCore(playerLevel, excludedTitles, rng);
    }

    private static GeneratedQuest GenerateOneCore(int playerLevel, IReadOnlySet<string> excludedTitles, IRandomSource rng)
    {
        var rank = PickWeightedRank(playerLevel, rng);
        var multiplier = (int)rank;

        var flavor = PickFlavor(rank, excludedTitles, rng);

        var cost = rng.NextInt(QuestRewardConstants.MinCostMultiplier, QuestRewardConstants.MaxCostMultiplier);

        var rewardFactor = RewardFactor(playerLevel);

        var xpMax = QuestRewardConstants.XpPerPlayerLevel * rewardFactor * multiplier * cost;
        var goldMax = QuestRewardConstants.GoldPerPlayerLevel * rewardFactor * multiplier * cost;

        var xpShare = rng.NextInt(XpSharePercentMin, XpSharePercentMax) / (double)GameMath.PercentScale;

        var xp = Math.Max(0L, (long)Math.Round(xpMax * xpShare, MidpointRounding.AwayFromZero));
        var gold = Math.Max(0L, (long)Math.Round(goldMax * (1 - xpShare), MidpointRounding.AwayFromZero));

        var enemyClass = EnemyGenerator.PickRandomClass(rng);
        var enemy = EnemyLoadoutFactory.BuildGenerated(playerLevel, rank, enemyClass, rng);

        return new GeneratedQuest(rank, cost, xp, gold, xpShare, rewardFactor, enemy, flavor.Title, flavor.Description);
    }

    private static QuestFlavor PickFlavor(QuestRank rank, IReadOnlySet<string> excludedTitles, IRandomSource rng)
    {
        var pool = QuestFlavorByRank.FlavorsByRank[rank];
        var source = SelectAvailableFlavors(pool, excludedTitles);
        var index = rng.NextInt(0, source.Count - 1);
        return source[index];
    }

    private static IReadOnlyList<QuestFlavor> SelectAvailableFlavors(
        IReadOnlyList<QuestFlavor> pool, IReadOnlySet<string> excludedTitles)
    {
        if (excludedTitles.Count == 0)
            return pool;

        var available = pool.Where(flavor => !excludedTitles.Contains(flavor.Title)).ToList();
        return available.Count > 0 ? available : pool;
    }

    public static int RankScore(QuestRank rank, int level)
    {
        var unlock = QuestRankWeighting.UnlockTable[rank];
        if (level < unlock.UnlockLevel)
            return 0;

        var points = unlock.StartPoints + (level - unlock.UnlockLevel) * QuestRankWeighting.GrowthPerLevel;
        return Math.Clamp(points, 0, QuestRankWeighting.MaxWeight);
    }

    private static QuestRank PickWeightedRank(int level, IRandomSource rng)
    {
        var totalWeight = 0;
        foreach (var rank in Enum.GetValues<QuestRank>())
            totalWeight += RankScore(rank, level);

        if (totalWeight <= 0)
            throw new DomainException(QuestDomainErrors.NonPositiveRankWeightTotal);

        var roll = rng.NextInt(0, totalWeight - 1);

        var cumulative = 0;
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            cumulative += RankScore(rank, level);
            if (roll < cumulative)
                return rank;
        }

        return QuestRank.F;
    }

    private static void EnsureValidCount(int count)
    {
        if (count < QuestRewardConstants.MinQuestsPerRequest || count > QuestRewardConstants.MaxQuestsPerRequest)
            throw new DomainException(
                $"Count must be between {QuestRewardConstants.MinQuestsPerRequest} and {QuestRewardConstants.MaxQuestsPerRequest}.");
    }
}
