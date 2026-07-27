using BackBase.Domain.Enums;

namespace BackBase.Domain.Constants;

public static class QuestSlotConstants
{
    public const int SlotCount = 6;

    public const int CooldownMinutesPerRankPoint = 5;

    public const int RerollCooldownMultiplier = 2;

    public static TimeSpan CooldownFor(QuestRank rank) =>
        TimeSpan.FromMinutes(CooldownMinutesPerRankPoint * (int)rank);

    public static TimeSpan RerollCooldownFor(QuestRank rank) =>
        CooldownFor(rank) * RerollCooldownMultiplier;
}
