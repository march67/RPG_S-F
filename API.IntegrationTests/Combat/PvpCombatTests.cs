namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartPvpCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PvpCombatTests : IntegrationTestBase
{
    public PvpCombatTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PvpCombat_WhenTwoCharactersFight_Returns201WithResultAndResolvableLocation()
    {
        // Arrange -- user A with character A (attacker)
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var nameA = GenerateUniqueCharacterName("AtkA");

        var createA = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(nameA, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createA.StatusCode);
        var characterA = await createA.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(characterA);

        // Arrange -- user B with character B (defender)
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);
        var nameB = GenerateUniqueCharacterName("DefB");

        var createB = await clientB.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(nameB, CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createB.StatusCode);
        var characterB = await createB.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(characterB);

        // Act -- user A challenges character B
        var response = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(characterB.Id));

        // Assert -- 201 Created; the body still carries the combat result.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(characterA.Id, body.Attacker.Id);
        Assert.Equal(characterB.Id, body.Defender.Id);
        Assert.Equal(CombatantKind.Character, body.Attacker.Kind);
        Assert.Equal(CombatantKind.Character, body.Defender.Kind);
        Assert.Contains(body.Outcome, new[]
        {
            CombatOutcome.AttackerWins,
            CombatOutcome.DefenderWins,
            CombatOutcome.Timeout
        });
        Assert.True(body.Turns.Count > 0, "Expected at least one combat turn.");

        // Location header points to the attacker's CombatLog; the attacker can follow it (the
        // defender's mirrored log is a distinct resource, scoped to the defender).
        Assert.NotNull(response.Headers.Location);
        var detailResponse = await clientA.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(nameof(CombatType.Pvp), detail.CombatType);
        Assert.True(detail.IsAttacker);
        Assert.Equal(characterB.Id, detail.OpponentCharacterId);
        Assert.Equal(body.Turns.Count, detail.Turns.Count);
    }

    [Fact]
    public async Task Post_PvpCombat_WhenOpponentIdMissingOrEmpty_Returns400()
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
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(Guid.Empty));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartPvpCombatCommand.OpponentCharacterId)),
            $"Expected validation error key 'OpponentCharacterId' in response. Got: [{string.Join(", ", body.Errors.Keys)}]");
        var messages = body.Errors[nameof(StartPvpCombatCommand.OpponentCharacterId)];
        Assert.Contains(CombatErrorMessages.OpponentCharacterIdRequired, messages);
    }

    [Fact]
    public async Task Post_PvpCombat_WhenNotAuthenticated_Returns401()
    {
        // Arrange -- a valid target character exists
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Tgt");
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var target = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(target);

        // Act -- unauthenticated client
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(target.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_PvpCombat_WhenUserHasNoCharacter_Returns404()
    {
        // Arrange -- user B creates a target character
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);
        var nameB = GenerateUniqueCharacterName("TgtB");
        var createB = await clientB.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(nameB, CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createB.StatusCode);
        var characterB = await createB.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(characterB);

        // Arrange -- user A logs in but has no character
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);

        // Act
        var response = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(characterB.Id));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task Post_PvpCombat_WhenOpponentDoesNotExist_Returns404()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("NoOp");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.OpponentCharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task Post_PvpCombat_WhenAttackingOwnCharacter_Returns409()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Self");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var character = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CombatErrorMessages.CannotFightYourself, body.Detail);
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
