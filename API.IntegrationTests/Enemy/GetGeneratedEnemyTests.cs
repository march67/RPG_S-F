namespace BackBase.API.IntegrationTests.Enemy;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetGeneratedEnemyTests : IntegrationTestBase
{
    private const int ScalingSampleSize = 5;

    public GetGeneratedEnemyTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetGeneratedEnemy_WithCharacter_NoLevel_UsesCharacterLevel()
    {
        // Arrange -- fresh character is level 1; omitting level should fall back to it.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedEnemyWithRank(nameof(QuestRank.B)));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var enemy = await response.Content.ReadFromJsonAsync<GeneratedEnemyResponseDto>(JsonOptions);
        Assert.NotNull(enemy);
        Assert.Equal(character.Level, enemy.Level);
        Assert.False(string.IsNullOrWhiteSpace(enemy.Name));
        Assert.True(enemy.Strength >= 1);
        Assert.True(enemy.Agility >= 1);
        Assert.True(enemy.Intelligence >= 1);
        Assert.True(enemy.Hp > 0);
        Assert.NotNull(enemy.Damage);
        Assert.True(enemy.Damage.Max >= enemy.Damage.Min);
    }

    [Fact]
    public async Task GetGeneratedEnemy_ExplicitLevel_UsesProvidedLevel()
    {
        // Arrange -- explicit level wins; no character is required, but the user is still authenticated.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        const int requestedLevel = 50;

        // Act
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedEnemyWithRankAndLevel(nameof(QuestRank.S), requestedLevel));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var enemy = await response.Content.ReadFromJsonAsync<GeneratedEnemyResponseDto>(JsonOptions);
        Assert.NotNull(enemy);
        Assert.Equal(requestedLevel, enemy.Level);
        Assert.True(enemy.Strength >= 1);
        Assert.True(enemy.Hp > 0);
    }

    [Fact]
    public async Task GetGeneratedEnemy_SRankStrongerThanFRank_OnAverage()
    {
        // Arrange -- same level, compare aggregate strength across several samples to avoid flakiness.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        const int level = 50;

        // Act -- sample N enemies of each rank at the same level.
        var fRankAggregate = 0L;
        var sRankAggregate = 0L;
        for (var i = 0; i < ScalingSampleSize; i++)
        {
            var fEnemy = await GetGeneratedEnemyAsync(client, nameof(QuestRank.F), level);
            var sEnemy = await GetGeneratedEnemyAsync(client, nameof(QuestRank.S), level);
            fRankAggregate += AttributeAndHpAggregate(fEnemy);
            sRankAggregate += AttributeAndHpAggregate(sEnemy);
        }

        // Assert -- S-rank weakness factor (1.1) far exceeds F-rank (0.6), so the aggregate must dominate.
        Assert.True(sRankAggregate > fRankAggregate,
            $"Expected S-rank aggregate ({sRankAggregate}) to exceed F-rank aggregate ({fRankAggregate}) over {ScalingSampleSize} samples each.");
    }

    [Fact]
    public async Task GetGeneratedEnemy_SameRankAndLevel_ProducesVarietyAcrossCalls()
    {
        // Arrange -- class and attribute split are random; several calls should not all be identical.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        const int level = 30;
        const int sampleCount = 8;

        // Act
        var signatures = new List<(CharacterClass, int, int, int, int)>(sampleCount);
        for (var i = 0; i < sampleCount; i++)
        {
            var enemy = await GetGeneratedEnemyAsync(client, nameof(QuestRank.C), level);
            signatures.Add((enemy.Class, enemy.Strength, enemy.Agility, enemy.Intelligence, enemy.Hp));
        }

        // Assert -- across 8 random draws over class(3) the chance of zero variety is negligible.
        var distinct = signatures.Distinct().Count();
        Assert.True(distinct > 1,
            $"Expected variety across {sampleCount} same-rank/level draws, but all were identical.");
    }

    [Fact]
    public async Task GetGeneratedEnemy_InvalidRank_Returns400()
    {
        // Arrange -- "Z" is not a member of QuestRank; model binding fails before the validator.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedEnemyWithRank("Z"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetGeneratedEnemy_LevelOutOfRange_Returns400(int level)
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedEnemyWithRankAndLevel(nameof(QuestRank.B), level));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Fact]
    public async Task GetGeneratedEnemy_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.GeneratedEnemyWithRank(nameof(QuestRank.B)));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetGeneratedEnemy_NoCharacterAndNoLevel_Returns404()
    {
        // Arrange -- fresh user, no character, no level param -> nothing to derive the level from.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedEnemyWithRank(nameof(QuestRank.B)));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    private async Task<GeneratedEnemyResponseDto> GetGeneratedEnemyAsync(HttpClient client, string rank, int level)
    {
        var response = await client.GetAsync(TestConstants.Urls.GeneratedEnemyWithRankAndLevel(rank, level));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var enemy = await response.Content.ReadFromJsonAsync<GeneratedEnemyResponseDto>(JsonOptions);
        Assert.NotNull(enemy);
        return enemy;
    }

    private static long AttributeAndHpAggregate(GeneratedEnemyResponseDto enemy) =>
        enemy.Strength + enemy.Agility + enemy.Intelligence + enemy.Hp;
}
