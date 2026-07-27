namespace BackBase.Domain.Constants;

public static class PvpConstants
{
    public static readonly TimeSpan PvpCombatCooldown = TimeSpan.FromMinutes(5);
    public const int MaxRewardedWinsPerDay = 10;
    public const double PvpRewardShareOfRankF = 0.5;
}
