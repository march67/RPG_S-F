namespace BackBase.Domain.Constants;

public static class QuestRewardConstants
{
    public const int XpPerPlayerLevel = 100;
    public const int GoldPerPlayerLevel = 4;

    public const double RewardLevelScalingStep = 0.25;

    public const double MinXpRewardShare = 0.20;
    public const double MaxXpRewardShare = 0.80;

    public const int MinQuestsPerRequest = 1;
    public const int MaxQuestsPerRequest = 4;
    public const int DefaultQuestsPerRequest = 3;

    public const int MinCostMultiplier = 1;
    public const int MaxCostMultiplier = 4;
}
