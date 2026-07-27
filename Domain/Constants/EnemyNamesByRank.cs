using BackBase.Domain.Enums;

namespace BackBase.Domain.Constants;

public static class EnemyNamesByRank
{
    public static readonly IReadOnlyDictionary<QuestRank, string> NamesByRank =
        new Dictionary<QuestRank, string>
        {
            [QuestRank.F] = "Rat",
            [QuestRank.E] = "Goblin",
            [QuestRank.D] = "Bandit",
            [QuestRank.C] = "Ogre",
            [QuestRank.B] = "Troll",
            [QuestRank.A] = "Wyvern",
            [QuestRank.S] = "Dragon"
        };
}
