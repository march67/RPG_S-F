namespace BackBase.API.IntegrationTests.Quest;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Combat;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

/// <summary>
/// AB#879 — generated quests carry French flavor Title + Description drawn from a per-rank pool.
/// The flavor index is the second int drawn per quest, immediately after the weighted rank roll:
/// [rankRoll, flavorIndex, cost, xpSharePercent, classIndex, &lt;enemy draws&gt;].
/// </summary>
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class QuestFlavorTests : IntegrationTestBase
{
    private const int ExpectedFlavorsPerRank = 5;

    public QuestFlavorTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    // -------------------------------------------------------------------------
    // Pool integrity — pure data assertions, no server needed
    // -------------------------------------------------------------------------

    [Fact]
    public void FlavorPool_EveryRank_IsPresent()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
            Assert.True(
                QuestFlavorByRank.FlavorsByRank.ContainsKey(rank),
                $"Rank {rank} is missing from the flavor pool.");
    }

    [Fact]
    public void FlavorPool_EveryRank_HasExactlyFiveEntries()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            var pool = QuestFlavorByRank.FlavorsByRank[rank];
            Assert.Equal(ExpectedFlavorsPerRank, pool.Count);
        }
    }

    [Fact]
    public void FlavorPool_NoNullOrWhitespaceTitleOrDescription()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            foreach (var flavor in QuestFlavorByRank.FlavorsByRank[rank])
            {
                Assert.False(string.IsNullOrWhiteSpace(flavor.Title),
                    $"Rank {rank} has a null/empty/whitespace Title.");
                Assert.False(string.IsNullOrWhiteSpace(flavor.Description),
                    $"Rank {rank} has a null/empty/whitespace Description.");
            }
        }
    }

    [Fact]
    public void FlavorPool_TitlesAreUniqueWithinEachRank()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            var titles = QuestFlavorByRank.FlavorsByRank[rank].Select(f => f.Title).ToList();
            var distinctCount = titles.Distinct().Count();
            Assert.True(distinctCount == titles.Count,
                $"Rank {rank} has duplicate titles: [{string.Join(", ", titles)}].");
        }
    }

    [Fact]
    public void FlavorPool_TitlesAndDescriptions_WithinMaxLengths()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            foreach (var flavor in QuestFlavorByRank.FlavorsByRank[rank])
            {
                Assert.True(flavor.Title.Length <= QuestFlavorConstants.TitleMaxLength,
                    $"Rank {rank} title '{flavor.Title}' exceeds {QuestFlavorConstants.TitleMaxLength} chars.");
                Assert.True(flavor.Description.Length <= QuestFlavorConstants.DescriptionMaxLength,
                    $"Rank {rank} description for '{flavor.Title}' exceeds {QuestFlavorConstants.DescriptionMaxLength} chars.");
            }
        }
    }

    // -------------------------------------------------------------------------
    // Generator — deterministic draw lands a flavor from the drawn rank's pool
    // -------------------------------------------------------------------------

    [Fact]
    public void GenerateOne_DeterministicDraw_ProducesFlavorFromDrawnRankPool()
    {
        // Level 1: only F and E are drawable; rankRoll == 0 selects F.
        // flavorIndex == 2 picks the third entry of the F pool.
        const int flavorIndex = 2;
        var rng = SeededQuestDraw(rankRoll: 0, flavorIndex: flavorIndex);

        var quest = QuestGenerator.GenerateOne(playerLevel: 1, rng);

        Assert.Equal(QuestRank.F, quest.Rank);
        Assert.False(string.IsNullOrWhiteSpace(quest.Title));
        Assert.False(string.IsNullOrWhiteSpace(quest.Description));

        var expected = QuestFlavorByRank.FlavorsByRank[QuestRank.F][flavorIndex];
        Assert.Equal(expected.Title, quest.Title);
        Assert.Equal(expected.Description, quest.Description);
    }

    [Fact]
    public void GenerateOne_FlavorBelongsToDrawnRankPool_AcrossAllPoolIndices()
    {
        // For every index of the F pool (drawable at level 1), the produced flavor must match the pool entry.
        var pool = QuestFlavorByRank.FlavorsByRank[QuestRank.F];
        for (var index = 0; index < pool.Count; index++)
        {
            var rng = SeededQuestDraw(rankRoll: 0, flavorIndex: index);

            var quest = QuestGenerator.GenerateOne(playerLevel: 1, rng);

            Assert.Equal(QuestRank.F, quest.Rank);
            Assert.Equal(pool[index].Title, quest.Title);
            Assert.Equal(pool[index].Description, quest.Description);
            Assert.Contains(
                pool,
                f => f.Title == quest.Title && f.Description == quest.Description);
        }
    }

    // -------------------------------------------------------------------------
    // Distinct-within-batch — Generate avoids repeating titles when the pool allows
    // -------------------------------------------------------------------------

    [Fact]
    public void Generate_BatchWithinPoolSize_ProducesDistinctTitles_ForForcedSingleRank()
    {
        // Force every quest to rank F (rankRoll == 0 at level 1). flavorIndex always draws 0, but the
        // generator excludes already-used titles, so 4 quests must yield 4 distinct titles from the F pool.
        const int count = 4;
        var rng = SeededQuestBatch(count, rankRoll: 0, flavorIndex: 0);

        var quests = QuestGenerator.Generate(playerLevel: 1, count, rng);

        Assert.Equal(count, quests.Count);
        var distinctTitles = quests.Select(q => q.Title).Distinct().Count();
        Assert.Equal(count, distinctTitles);
        Assert.All(quests, q => Assert.Equal(QuestRank.F, q.Rank));
    }

    [Fact]
    public void Generate_CountAtPoolSize_ConsumesEntirePool_WithoutThrowing()
    {
        // Pool size is exactly 5; a 4-quest batch is the legal maximum (MaxQuestsPerRequest) and must
        // not throw and must not repeat a title (pool has more entries than the batch).
        var rng = SeededQuestBatch(QuestRewardConstants.MaxQuestsPerRequest, rankRoll: 0, flavorIndex: 0);

        var quests = QuestGenerator.Generate(playerLevel: 1, QuestRewardConstants.MaxQuestsPerRequest, rng);

        Assert.Equal(QuestRewardConstants.MaxQuestsPerRequest, quests.Count);
        Assert.Equal(quests.Count, quests.Select(q => q.Title).Distinct().Count());
    }

    // -------------------------------------------------------------------------
    // Reroll exclusion — GenerateOne avoids excluded titles when alternatives exist
    // -------------------------------------------------------------------------

    [Fact]
    public void GenerateOne_WithExcludedTitles_AvoidsExcluded_WhenAlternativesExist()
    {
        // Exclude the first F-pool title. With flavorIndex == 0 the generator would normally pick that
        // excluded entry; the exclusion filter must shift the pool so the drawn title is NOT excluded.
        var pool = QuestFlavorByRank.FlavorsByRank[QuestRank.F];
        var excludedTitle = pool[0].Title;
        var excluded = new HashSet<string> { excludedTitle };

        var rng = SeededQuestDraw(rankRoll: 0, flavorIndex: 0);
        var quest = QuestGenerator.GenerateOne(playerLevel: 1, excluded, rng);

        Assert.Equal(QuestRank.F, quest.Rank);
        Assert.NotEqual(excludedTitle, quest.Title);
        Assert.Contains(pool, f => f.Title == quest.Title);
    }

    [Fact]
    public void GenerateOne_WhenAllTitlesExcluded_DegradesToFullPool_WithoutThrowing()
    {
        // Excluding every title leaves no alternative; the generator must fall back to the full pool
        // rather than throwing (graceful degradation).
        var pool = QuestFlavorByRank.FlavorsByRank[QuestRank.F];
        var excluded = pool.Select(f => f.Title).ToHashSet();

        var rng = SeededQuestDraw(rankRoll: 0, flavorIndex: 0);
        var quest = QuestGenerator.GenerateOne(playerLevel: 1, excluded, rng);

        Assert.Equal(QuestRank.F, quest.Rank);
        Assert.Contains(pool, f => f.Title == quest.Title);
    }

    // -------------------------------------------------------------------------
    // Persistence round-trip — end-to-end via HTTP against real Postgres
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetGeneratedQuests_PopulateTitleAndDescription_InResponse()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);
        Assert.NotEmpty(quests);
        Assert.All(quests, quest =>
        {
            Assert.False(string.IsNullOrWhiteSpace(quest.Title));
            Assert.False(string.IsNullOrWhiteSpace(quest.Description));
            // The flavor must belong to the quest's own rank pool.
            Assert.Contains(
                QuestFlavorByRank.FlavorsByRank[quest.Rank],
                f => f.Title == quest.Title && f.Description == quest.Description);
        });
    }

    [Fact]
    public async Task GetMyQuests_SeededSlots_CarryPersistedTitleAndDescription()
    {
        // Arrange -- creating a character seeds and persists the slot quests, flavor included.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Mage);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        Assert.NotEmpty(payload.Quests);
        Assert.All(payload.Quests, quest =>
        {
            Assert.False(string.IsNullOrWhiteSpace(quest.Title));
            Assert.False(string.IsNullOrWhiteSpace(quest.Description));
            Assert.Contains(
                QuestFlavorByRank.FlavorsByRank[quest.Rank],
                f => f.Title == quest.Title && f.Description == quest.Description);
        });
    }

    [Fact]
    public async Task RerollQuest_RefreshedSlot_StillCarriesNonEmptyTitleAndDescription()
    {
        // Arrange -- a fresh character; pick a seeded (available) slot to reroll.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Ranger);

        var board = await client.GetAsync(TestConstants.Urls.MyQuests);
        Assert.Equal(HttpStatusCode.OK, board.StatusCode);
        var initial = await board.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(initial);
        var slot = initial.Quests.First(q => q.State == QuestSlotState.Available);

        // Act -- reroll the slot, then re-read the board.
        var reroll = await client.PostAsync($"{TestConstants.Urls.MyQuests}/{slot.Id}/reroll", content: null);
        Assert.Equal(HttpStatusCode.OK, reroll.StatusCode);

        var refreshedBoard = await client.GetAsync(TestConstants.Urls.MyQuests);
        Assert.Equal(HttpStatusCode.OK, refreshedBoard.StatusCode);
        var refreshed = await refreshedBoard.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);

        // Assert -- the regenerated slot still has populated flavor from its (possibly new) rank pool.
        Assert.NotNull(refreshed);
        var rerolledSlot = refreshed.Quests.Single(q => q.Id == slot.Id);
        Assert.False(string.IsNullOrWhiteSpace(rerolledSlot.Title));
        Assert.False(string.IsNullOrWhiteSpace(rerolledSlot.Description));
        Assert.Contains(
            QuestFlavorByRank.FlavorsByRank[rerolledSlot.Rank],
            f => f.Title == rerolledSlot.Title && f.Description == rerolledSlot.Description);
    }

    // -------------------------------------------------------------------------
    // Deterministic draw builders
    // -------------------------------------------------------------------------

    // Single quest int draw order: [rankRoll, flavorIndex, cost, xpSharePercent, classIndex],
    // then EnemyLoadoutFactory.BuildGenerated consumes 9 zero-jitter ints + 1 armor int (+ 1 double).
    private static int[] SingleQuestInts(int rankRoll, int flavorIndex) => new[]
    {
        rankRoll, flavorIndex, FixedCost, FixedXpSharePercent, FixedClassIndex,
        0, 0, 0, 0, 0, 0, 0, 0, 0,
        FixedArmorDraw
    };

    private static DeterministicRandomSource SeededQuestDraw(int rankRoll, int flavorIndex) =>
        new(
            intSequence: SingleQuestInts(rankRoll, flavorIndex),
            doubleSequence: new[] { FixedFractionDraw });

    private static DeterministicRandomSource SeededQuestBatch(int count, int rankRoll, int flavorIndex)
    {
        var ints = new List<int>(count * SingleQuestInts(rankRoll, flavorIndex).Length);
        var doubles = new List<double>(count);
        for (var i = 0; i < count; i++)
        {
            ints.AddRange(SingleQuestInts(rankRoll, flavorIndex));
            doubles.Add(FixedFractionDraw);
        }

        return new DeterministicRandomSource(
            intSequence: ints.ToArray(),
            doubleSequence: doubles.ToArray());
    }

    private const int FixedCost = 2;
    private const int FixedXpSharePercent = 50;
    private const int FixedClassIndex = 0;
    private const int FixedArmorDraw = 0;
    private const double FixedFractionDraw = 0.0;
}
