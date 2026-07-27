namespace BackBase.API.IntegrationTests.Domain;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

// Direct, fully-deterministic unit tests for the LootGenerator seams (#825). The seams are internal;
// the Domain project exposes them to this assembly via InternalsVisibleTo. Every draw is fed through a
// queue-based DeterministicRandomSource so there is zero statistical assertion.
public sealed class LootGeneratorTests
{
    private const int DropChancePercent = LootConstants.DropChancePercent;
    private const int PercentMax = GameMath.PercentScale - 1;

    // ----- RollDropGate: strict < DropChancePercent boundary -----

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(DropChancePercent - 1)]
    public void RollDropGate_PercentBelowDropChance_ReturnsTrue(int percent)
    {
        var rng = new DeterministicRandomSource(percentSequence: [percent]);

        Assert.True(LootGenerator.RollDropGate(rng));
    }

    [Theory]
    [InlineData(DropChancePercent)]
    [InlineData(DropChancePercent + 1)]
    [InlineData(PercentMax)]
    public void RollDropGate_PercentAtOrAboveDropChance_ReturnsFalse(int percent)
    {
        var rng = new DeterministicRandomSource(percentSequence: [percent]);

        Assert.False(LootGenerator.RollDropGate(rng));
    }

    // ----- RollRarity: cumulative-weight boundaries per rank -----

    [Fact]
    public void RollRarity_RankF_AnyRoll_IsAlwaysCommon()
    {
        // Rank F is Common = 100, so the lowest and highest rolls both fall in the Common band.
        AssertRarity(QuestRank.F, roll: 0, ItemRarity.Common);
        AssertRarity(QuestRank.F, roll: PercentMax, ItemRarity.Common);
    }

    [Theory]
    // Rank S weights: Common 10 (0..9), Rare 50 (10..59), Legendary 40 (60..99).
    [InlineData(0, ItemRarity.Common)]
    [InlineData(9, ItemRarity.Common)]
    [InlineData(10, ItemRarity.Rare)]
    [InlineData(59, ItemRarity.Rare)]
    [InlineData(60, ItemRarity.Legendary)]
    [InlineData(PercentMax, ItemRarity.Legendary)]
    public void RollRarity_RankS_LandsInExpectedBand(int roll, ItemRarity expected)
        => AssertRarity(QuestRank.S, roll, expected);

    [Theory]
    // Rank B weights: Common 50 (0..49), Rare 40 (50..89), Legendary 10 (90..99).
    [InlineData(0, ItemRarity.Common)]
    [InlineData(49, ItemRarity.Common)]
    [InlineData(50, ItemRarity.Rare)]
    [InlineData(89, ItemRarity.Rare)]
    [InlineData(90, ItemRarity.Legendary)]
    [InlineData(PercentMax, ItemRarity.Legendary)]
    public void RollRarity_RankB_LandsInExpectedBand(int roll, ItemRarity expected)
        => AssertRarity(QuestRank.B, roll, expected);

    [Theory]
    // Rank E weights: Common 90 (0..89), Rare 10 (90..99); no Legendary band exists for E.
    [InlineData(0, ItemRarity.Common)]
    [InlineData(89, ItemRarity.Common)]
    [InlineData(90, ItemRarity.Rare)]
    [InlineData(PercentMax, ItemRarity.Rare)]
    public void RollRarity_RankE_NeverYieldsLegendary(int roll, ItemRarity expected)
        => AssertRarity(QuestRank.E, roll, expected);

    // ----- PickRandomSlot: always a defined ItemSlot across the whole index range -----

    [Fact]
    public void PickRandomSlot_OverEveryIndex_AlwaysReturnsDefinedSlot()
    {
        var slotCount = Enum.GetValues<ItemSlot>().Length;

        for (var index = 0; index < slotCount; index++)
        {
            var rng = new DeterministicRandomSource(intSequence: [index]);

            var slot = LootGenerator.PickRandomSlot(rng);

            Assert.True(Enum.IsDefined(slot), $"PickRandomSlot returned undefined slot for index {index}.");
        }
    }

    // ----- LootConstants: every rank's rarity weights sum to 100 (the static guard invariant) -----

    [Fact]
    public void RarityWeightsByRank_EveryRank_SumsToHundred()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            Assert.True(LootConstants.RarityWeightsByRank.ContainsKey(rank), $"Missing weights for rank {rank}.");
            var sum = LootConstants.RarityWeightsByRank[rank].Values.Sum();
            Assert.Equal(GameMath.PercentScale, sum);
        }
    }

    private static void AssertRarity(QuestRank rank, int roll, ItemRarity expected)
    {
        var rng = new DeterministicRandomSource(intSequence: [roll]);

        Assert.Equal(expected, LootGenerator.RollRarity(rank, rng));
    }
}
