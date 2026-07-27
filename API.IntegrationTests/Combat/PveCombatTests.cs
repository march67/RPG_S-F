namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartPveCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PveCombatTests : IntegrationTestBase
{
    // Seeded enemy (Infrastructure/Data/Configurations/EnemyConfiguration.cs HasData): Goblin Grunt — Warrior lvl 1.
    private static readonly Guid SeededEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    public PveCombatTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PveCombat_WhenAuthenticatedWithValidEnemy_Returns201WithResultAndResolvableLocation()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Fight");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var character = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));

        // Assert -- 201 Created; the body still carries the combat result.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains(body.Outcome, new[]
        {
            CombatOutcome.AttackerWins,
            CombatOutcome.DefenderWins,
            CombatOutcome.Timeout
        });
        Assert.True(body.Turns.Count > 0, "Expected at least one combat turn.");
        Assert.Equal(character.Id, body.Attacker.Id);
        Assert.Equal(SeededEnemyId, body.Defender.Id);

        // Location header points to the newly created CombatLog; following it returns the detail.
        Assert.NotNull(response.Headers.Location);
        var detailResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(nameof(BackBase.Domain.Enums.CombatType.Pve), detail.CombatType);
        Assert.Equal(SeededEnemyId, detail.MonsterId);
        Assert.Equal(body.Turns.Count, detail.Turns.Count);
    }

    [Fact]
    public async Task Post_PveCombat_WhenEnemyIdMissingOrEmpty_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Empty");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(Guid.Empty));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartPveCombatCommand.EnemyId)),
            $"Expected validation error key 'EnemyId' in response. Got: [{string.Join(", ", body.Errors.Keys)}]");
        var enemyIdMessages = body.Errors[nameof(StartPveCombatCommand.EnemyId)];
        Assert.Contains(CombatErrorMessages.EnemyIdRequired, enemyIdMessages);
    }

    [Fact]
    public async Task Post_PveCombat_WhenNotAuthenticated_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_PveCombat_WhenUserHasNoCharacter_Returns404()
    {
        // Arrange -- fresh user, no character created
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task Post_PveCombat_WhenEnemyDoesNotExist_Returns404()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("NoEn");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.EnemyNotFound, body.Detail);
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
