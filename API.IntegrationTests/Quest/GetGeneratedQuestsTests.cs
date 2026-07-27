namespace BackBase.API.IntegrationTests.Quest;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetGeneratedQuestsTests : IntegrationTestBase
{
    public GetGeneratedQuestsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetGeneratedQuests_AuthenticatedWithCharacter_DefaultCount_Returns200WithThreeQuests()
    {
        // Arrange -- a user with a character; default count is 3.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);
        Assert.Equal(QuestRewardConstants.DefaultQuestsPerRequest, quests.Count);
        Assert.All(quests, quest => Assert.NotNull(quest.Enemy));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public async Task GetGeneratedQuests_AuthenticatedWithCharacter_ExplicitCount_ReturnsExactlyThatMany(int count)
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Mage);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedQuestsWithCount(count));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);
        Assert.Equal(count, quests.Count);
    }

    [Fact]
    public async Task GetGeneratedQuests_MaxCount_NotAllQuestsIdentical()
    {
        // Arrange -- robustness: count=4 (the max) in one call; assert the batch is not a single repeated value.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));

        // Assert -- across 4 random draws over rank(7)*cost(4)*xpShare(61)*class(3) space, all-identical is astronomically unlikely.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);
        Assert.Equal(QuestRewardConstants.MaxQuestsPerRequest, quests.Count);

        var distinctSignatures = quests
            .Select(q => (q.Rank, q.Cost, q.Xp, q.Gold, q.XpShare, q.Enemy.Class, q.Enemy.Strength, q.Enemy.Agility))
            .Distinct()
            .Count();
        Assert.True(distinctSignatures > 1,
            $"Expected variety across {QuestRewardConstants.MaxQuestsPerRequest} generated quests, but all were identical. Signature count: {distinctSignatures}.");
    }

    [Fact]
    public async Task GetGeneratedQuests_TwoSeparateCalls_ProduceDifferentResults()
    {
        // Arrange -- two count=4 calls; their combined variety must exceed a single call (robust to rare coincidence).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Ranger);

        // Act
        var firstResponse = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));
        var secondResponse = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));

        // Assert
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        var second = await secondResponse.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(first);
        Assert.NotNull(second);

        // Combine 8 draws; if the generator were deterministic both lists would be identical and the union would collapse.
        var combined = first.Concat(second)
            .Select(q => (q.Rank, q.Cost, q.Xp, q.Gold, q.XpShare))
            .Distinct()
            .Count();
        Assert.True(combined > 1,
            $"Expected randomness across two calls, but combined variety was {combined}.");
    }

    [Fact]
    public async Task GetGeneratedQuests_RewardBounds_AreExactGivenRankCostAndXpShare()
    {
        // Arrange -- fresh character is level 1; smoothed reward math:
        //   xpMax   = 100 * RewardFactor(L) * (int)rank * cost
        //   goldMax = 4   * RewardFactor(L) * (int)rank * cost
        //   xp = round(xpMax * xpShare), gold = round(goldMax * (1 - xpShare)).
        // At level 1, RewardFactor == 1.0, so AppliedRewardFactor must be exactly 1.0.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);
        var level = character.Level;
        Assert.Equal(1, level); // fresh character starts at level 1.

        // Act -- sample the full batch to exercise every quest.
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);

        var rewardFactor = QuestGenerator.RewardFactor(level);
        Assert.Equal(1.0, rewardFactor);

        foreach (var quest in quests)
        {
            // Per-quest bound invariants.
            Assert.InRange(quest.Cost, QuestRewardConstants.MinCostMultiplier, QuestRewardConstants.MaxCostMultiplier);
            Assert.InRange(quest.XpShare, QuestRewardConstants.MinXpRewardShare, QuestRewardConstants.MaxXpRewardShare);

            // At level 1 the smoothed factor is exactly the baseline (1.0), emitted RAW.
            Assert.Equal(1.0, quest.AppliedRewardFactor);

            var multiplier = (int)quest.Rank;
            var xpMax = QuestRewardConstants.XpPerPlayerLevel * rewardFactor * multiplier * quest.Cost;
            var goldMax = QuestRewardConstants.GoldPerPlayerLevel * rewardFactor * multiplier * quest.Cost;

            // Exact reward given all returned fields (rank, cost, xpShare); anti-correlated xp vs gold.
            var expectedXp = (long)Math.Round(xpMax * quest.XpShare, MidpointRounding.AwayFromZero);
            var expectedGold = (long)Math.Round(goldMax * (1 - quest.XpShare), MidpointRounding.AwayFromZero);
            Assert.True(Math.Abs(quest.Xp - expectedXp) <= 1,
                $"Rank {quest.Rank}, cost {quest.Cost}: xp {quest.Xp} should be ~{expectedXp} for xpShare {quest.XpShare}.");
            Assert.True(Math.Abs(quest.Gold - expectedGold) <= 1,
                $"Rank {quest.Rank}, cost {quest.Cost}: gold {quest.Gold} should be ~{expectedGold} for xpShare {quest.XpShare}.");
        }
    }

    [Fact]
    public async Task GetGeneratedQuests_EmbeddedEnemy_IsCoherentWithCharacterLevel()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Ranger);

        // Act
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedQuestsWithCount(QuestRewardConstants.MaxQuestsPerRequest));

        // Assert -- every quest carries a coherent enemy at the character's level.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quests = await response.Content.ReadFromJsonAsync<List<GeneratedQuestResponseDto>>(JsonOptions);
        Assert.NotNull(quests);

        foreach (var quest in quests)
        {
            var enemy = quest.Enemy;
            Assert.NotNull(enemy);
            Assert.Equal(character.Level, enemy.Level);
            Assert.False(string.IsNullOrWhiteSpace(enemy.Name));
            Assert.True(enemy.Strength >= 1, $"Strength {enemy.Strength} should be >= 1.");
            Assert.True(enemy.Agility >= 1, $"Agility {enemy.Agility} should be >= 1.");
            Assert.True(enemy.Intelligence >= 1, $"Intelligence {enemy.Intelligence} should be >= 1.");
            Assert.True(enemy.Hp > 0, $"Hp {enemy.Hp} should be > 0.");
            Assert.NotNull(enemy.Damage);
            Assert.True(enemy.Damage.Max >= enemy.Damage.Min,
                $"Damage max {enemy.Damage.Max} should be >= min {enemy.Damage.Min}.");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(11)]
    public async Task GetGeneratedQuests_CountOutOfRange_Returns400(int count)
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedQuestsWithCount(count));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(BackBase.Application.Queries.GetGeneratedQuests.GetGeneratedQuestsQuery.Count)),
            $"Expected validation error key 'Count'. Got: [{string.Join(", ", body.Errors.Keys)}]");
        Assert.Contains(QuestErrorMessages.CountOutOfRange,
            body.Errors[nameof(BackBase.Application.Queries.GetGeneratedQuests.GetGeneratedQuestsQuery.Count)]);
    }

    [Fact]
    public async Task GetGeneratedQuests_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.GeneratedQuests);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetGeneratedQuests_AuthenticatedWithoutCharacter_Returns404()
    {
        // Arrange -- fresh user, no character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedQuests);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }
}
