namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetCharacterByIdTests : IntegrationTestBase
{
    public GetCharacterByIdTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetCharacterById_OwnerRequests_Returns200()
    {
        // Arrange -- user A creates a character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Own");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterById(created.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal(CharacterClass.Mage, body.Class);
        // Mage lvl 1, mainStat = INT 14 -> Hp = floor((5 + 1 + 0) * 14 * 1 / 12) = floor(84 / 12) = 7 (Mage mult = 1)
        Assert.Equal(7, body.Hp);
        Assert.False(string.IsNullOrWhiteSpace(body.HpFormula));
        // Mage lvl 1: mainStat = INT 14, multiplier = 1.4, Damage = (4, 7).
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
        Assert.Equal("(mainStat / 10) × weaponDamage", body.Damage.Formula);
    }

    [Fact]
    public async Task GetCharacterById_Warrior_Returns200_WithDamage4To7()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("War");
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterById(created.Id));

        // Assert -- Warrior lvl 1: mainStat = STR 14, multiplier = 1.4, Damage = (4, 7).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task GetCharacterById_Ranger_Returns200_WithDamage4To7()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Rng");
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Ranger));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterById(created.Id));

        // Assert -- Ranger lvl 1: mainStat = AGI 14, multiplier = 1.4, Damage = (4, 7).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task GetCharacterById_NoToken_Returns401()
    {
        // Act -- random id, no auth
        var response = await Client.GetAsync(TestConstants.Urls.CharacterById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCharacterById_OtherUser_Returns403()
    {
        // Arrange -- user A creates a character
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var createResponse = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("A"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // User B logs in and tries to access user A's character
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);

        // Act
        var response = await clientB.GetAsync(TestConstants.Urls.CharacterById(created.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterAccessForbidden, body.Detail);
    }

    [Fact]
    public async Task GetCharacterById_NonexistentId_Returns404()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterById(Guid.NewGuid()));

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
