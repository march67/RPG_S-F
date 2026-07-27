using BackBase.Domain.Common;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Constants;

public static class LootConstants
{
    public const int DropChancePercent = 25;

    public static readonly IReadOnlyDictionary<QuestRank, IReadOnlyDictionary<ItemRarity, int>> RarityWeightsByRank;

    static LootConstants()
    {
        var weights = new Dictionary<QuestRank, IReadOnlyDictionary<ItemRarity, int>>
        {
            [QuestRank.F] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 100
            },
            [QuestRank.E] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 90,
                [ItemRarity.Rare] = 10
            },
            [QuestRank.D] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 80,
                [ItemRarity.Rare] = 20
            },
            [QuestRank.C] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 70,
                [ItemRarity.Rare] = 30
            },
            [QuestRank.B] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 50,
                [ItemRarity.Rare] = 40,
                [ItemRarity.Legendary] = 10
            },
            [QuestRank.A] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 30,
                [ItemRarity.Rare] = 50,
                [ItemRarity.Legendary] = 20
            },
            [QuestRank.S] = new Dictionary<ItemRarity, int>
            {
                [ItemRarity.Common] = 10,
                [ItemRarity.Rare] = 50,
                [ItemRarity.Legendary] = 40
            }
        };

        foreach (var rankWeights in weights.Values)
        {
            if (rankWeights.Values.Sum() != GameMath.PercentScale)
                throw new DomainException(ItemDomainErrors.RarityWeightsMustSumToHundred);
        }

        RarityWeightsByRank = weights;
    }
}
