namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetUpgradeCostsTests : IntegrationTestBase
{
    public GetUpgradeCostsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetUpgradeCosts_WarriorBaseAttributes_ReturnsCorrectCosts()
    {
        // Arrange -- Fresh character: all four upgrade-stat levels = 1.
        // Linear formula: cost = 1 * level -> all four costs = 1.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Cost"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyUpgradeCosts);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<UpgradeCostsResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(1L, body.StrengthCost);
        Assert.Equal(1L, body.AgilityCost);
        Assert.Equal(1L, body.IntelligenceCost);
        Assert.Equal(1L, body.CritChanceCost);
    }

    [Fact]
    public async Task GetUpgradeCosts_FreshCharacter_ReturnsAllFourCostsEqualToOne()
    {
        // Arrange -- regression guard: the response shape now exposes 4 fields, all = 1 for a fresh character.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Four"), CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyUpgradeCosts);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<UpgradeCostsResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(1L, body.StrengthCost);
        Assert.Equal(1L, body.AgilityCost);
        Assert.Equal(1L, body.IntelligenceCost);
        Assert.Equal(1L, body.CritChanceCost);
    }

    [Fact]
    public async Task GetUpgradeCosts_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.MyUpgradeCosts);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUpgradeCosts_NoCharacter_Returns404()
    {
        // Arrange -- fresh user, no character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyUpgradeCosts);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
