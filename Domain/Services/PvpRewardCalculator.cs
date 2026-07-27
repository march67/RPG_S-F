using BackBase.Domain.Constants;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class PvpRewardCalculator
{
    public static PvpReward ForAttackerLevel(int level)
    {
        var rewardFactor = QuestGenerator.RewardFactor(level);
        var xpMaxRankF = QuestRewardConstants.XpPerPlayerLevel * rewardFactor;
        var goldMaxRankF = QuestRewardConstants.GoldPerPlayerLevel * rewardFactor;
        var xp = (long)Math.Round(xpMaxRankF * PvpConstants.PvpRewardShareOfRankF, MidpointRounding.AwayFromZero);
        var gold = (long)Math.Round(goldMaxRankF * PvpConstants.PvpRewardShareOfRankF, MidpointRounding.AwayFromZero);
        return new PvpReward(xp, gold);
    }
}
