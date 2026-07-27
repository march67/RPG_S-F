namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using System.Text;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CreateCharacterTests : IntegrationTestBase
{
    private const string JsonContentType = "application/json";

    public CreateCharacterTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateCharacter_ValidInput_Returns201WithLocationAndBody()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Hero");

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal(CharacterClass.Warrior, body.Class);
        Assert.Equal(1, body.Level);
        Assert.Equal(0L, body.Xp);
        Assert.Equal(CharacterConstants.StarterGold, body.Gold);
        Assert.Equal(14, body.Strength); // Warrior base Strength
        Assert.Equal(6, body.Agility);   // Warrior base Agility
        Assert.Equal(4, body.Intelligence); // Warrior base Intelligence
        // Warrior lvl 1, mainStat = STR 14 -> Hp = floor((5 + 1 + 0) * 14 * 4 / 12) = floor(336 / 12) = 28
        Assert.Equal(28, body.Hp);
        Assert.False(string.IsNullOrWhiteSpace(body.HpFormula));
        // Warrior lvl 1: mainStat = STR 14, multiplier = 14/10 = 1.4
        // Unarmed weapon: min=3, max=5 -> Damage = (floor(1.4*3), floor(1.4*5)) = (4, 7)
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
        Assert.Equal("(mainStat / 10) × weaponDamage", body.Damage.Formula);

        // New sub-objects exposed on the create response (Issue #571).
        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(1L, body.UpgradeCosts.CritChanceCost);
        Assert.NotNull(body.CritDamageVariables);

        // Location should end with /api/characters/{id}
        Assert.EndsWith($"/api/characters/{body.Id}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateCharacter_Ranger_Returns201_WithDamage4To7()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Rng");

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Ranger));

        // Assert -- Ranger lvl 1: AGI 14 is the primary, multiplier = 1.4, Min=4, Max=7.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterClass.Ranger, body.Class);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task CreateCharacter_Mage_Returns201_WithDamage4To7()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Mag");

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Mage));

        // Assert -- Mage lvl 1: INT 14 is the primary, multiplier = 1.4, Min=4, Max=7.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterClass.Mage, body.Class);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task CreateCharacter_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Anon"), CharacterClass.Warrior));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCharacter_EmptyName_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(string.Empty, CharacterClass.Warrior));

        // Assert -- validator rejects empty name (FluentValidation -> ValidationException -> 400 with errors map)
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task CreateCharacter_NameTooShort_Returns400()
    {
        // Arrange -- 2 chars passes the validator but fails the domain rule (min = 3)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto("ab", CharacterClass.Warrior));

        // Assert -- DomainException rewrapped to ValidationException -> 400 with errors[ValidationErrorKeys.Domain]
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.TryGetValue(ValidationErrorKeys.Domain, out var domainErrors));
        Assert.Contains(domainErrors!, m =>
            m.Contains($"{CharacterConstants.MinNameLength}")
            && m.Contains($"{CharacterConstants.MaxNameLength}"));
    }

    [Fact]
    public async Task CreateCharacter_NameTooLong_Returns400()
    {
        // Arrange -- 17 chars violates the MaxNameLength rule (max = 16)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var tooLong = new string('a', CharacterConstants.MaxNameLength + 1);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(tooLong, CharacterClass.Warrior));

        // Assert -- DomainException rewrapped to ValidationException -> 400 with errors[ValidationErrorKeys.Domain]
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.TryGetValue(ValidationErrorKeys.Domain, out var domainErrors));
        Assert.Contains(domainErrors!, m =>
            m.Contains($"{CharacterConstants.MinNameLength}")
            && m.Contains($"{CharacterConstants.MaxNameLength}"));
    }

    [Fact]
    public async Task CreateCharacter_InvalidClassEnum_Returns400()
    {
        // Arrange -- raw JSON with an out-of-range class value
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var rawJson = $"{{\"name\":\"{GenerateUniqueCharacterName("Bad")}\",\"class\":999}}";
        using var content = new StringContent(rawJson, Encoding.UTF8, JsonContentType);

        // Act
        var response = await client.PostAsync(TestConstants.Urls.CharactersBase, content);

        // Assert -- validator IsInEnum fails -> 400
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCharacter_UserAlreadyHasCharacter_Returns409()
    {
        // Arrange -- create a first character for the user
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var firstResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("First"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act -- same user tries to create a second character with a different name
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Second"), CharacterClass.Mage));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CharacterErrorMessages.UserAlreadyHasCharacter, body.Detail);
    }

    [Fact]
    public async Task CreateCharacter_NameAlreadyTaken_Returns409()
    {
        // Arrange -- user A creates "Hero{...}"
        var sharedName = GenerateUniqueCharacterName("Hero");

        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var createA = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(sharedName.ToUpperInvariant(), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createA.StatusCode);

        // Act -- user B tries the same name in a different case (collides on normalized name)
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);
        var response = await clientB.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(sharedName.ToLowerInvariant(), CharacterClass.Ranger));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CharacterErrorMessages.NameAlreadyTaken, body.Detail);
    }

    // Name max length = 16. Short prefix + 8 hex chars keeps total <= 16.
    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
