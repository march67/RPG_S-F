using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Constants;

public static class QuestRankWeighting
{
    public const int MaxWeight = 100;
    public const int GrowthPerLevel = 1;

    public static readonly IReadOnlyDictionary<QuestRank, QuestRankUnlock> UnlockTable =
        new Dictionary<QuestRank, QuestRankUnlock>
        {
            [QuestRank.F] = new QuestRankUnlock(UnlockLevel: 1, StartPoints: 80),
            [QuestRank.E] = new QuestRankUnlock(UnlockLevel: 1, StartPoints: 20),
            [QuestRank.D] = new QuestRankUnlock(UnlockLevel: 1, StartPoints: 0),
            [QuestRank.C] = new QuestRankUnlock(UnlockLevel: 6, StartPoints: 0),
            [QuestRank.B] = new QuestRankUnlock(UnlockLevel: 11, StartPoints: 0),
            [QuestRank.A] = new QuestRankUnlock(UnlockLevel: 16, StartPoints: 0),
            [QuestRank.S] = new QuestRankUnlock(UnlockLevel: 21, StartPoints: 0)
        };
}
