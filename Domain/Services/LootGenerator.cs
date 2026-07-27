using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class LootGenerator
{
    public static GeneratedItem? TryGenerateDrop(int level, CharacterClass characterClass, QuestRank rank, IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);

        if (!RollDropGate(rng))
            return null;

        var rarity = RollRarity(rank, rng);
        var slot = PickRandomSlot(rng);

        return ItemGenerator.Generate(level, characterClass, rarity, slot, rng);
    }

    internal static bool RollDropGate(IRandomSource rng) =>
        rng.NextPercent() < LootConstants.DropChancePercent;

    internal static ItemRarity RollRarity(QuestRank rank, IRandomSource rng)
    {
        var weights = LootConstants.RarityWeightsByRank[rank];
        var roll = rng.NextInt(0, GameMath.PercentScale - 1);

        var cumulative = 0;
        foreach (var rarity in Enum.GetValues<ItemRarity>())
        {
            if (!weights.TryGetValue(rarity, out var weight))
                continue;

            cumulative += weight;
            if (roll < cumulative)
                return rarity;
        }

        return ItemRarity.Legendary;
    }

    internal static ItemSlot PickRandomSlot(IRandomSource rng)
    {
        var slots = Enum.GetValues<ItemSlot>();
        return slots[rng.NextInt(0, slots.Length - 1)];
    }
}
