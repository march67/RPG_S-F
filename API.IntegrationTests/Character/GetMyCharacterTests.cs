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
public sealed class GetMyCharacterTests : IntegrationTestBase
{
    public GetMyCharacterTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyCharacter_AfterCreate_Returns200()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Mine");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Ranger));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal(CharacterClass.Ranger, body.Class);
        Assert.Equal(1, body.Level);
        // Ranger lvl 1, mainStat = AGI 14 -> Hp = floor((5 + 1 + 0) * 14 * 2 / 12) = floor(168 / 12) = 14
        Assert.Equal(14, body.Hp);
        // Ranger lvl 1: mainStat = AGI 14, multiplier = 1.4, Damage = (4, 7).
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
        Assert.Equal("(mainStat / 10) × weaponDamage", body.Damage.Formula);
    }

    [Fact]
    public async Task GetMyCharacter_MageLevel1_ReturnsDamage4To7AndFormula()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Mag");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- Mage lvl 1: mainStat = INT 14, multiplier = 1.4, Damage = (4, 7).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task GetMyCharacter_WarriorLevel1_ReturnsDamage4To7AndFormula()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("WarD");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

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
    public async Task GetMyCharacter_WarriorLevel1_ReturnsHp28AndFormula()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("War");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        // Warrior lvl 1, mainStat = STR 14 -> Hp = floor((5 + 1 + 0) * 14 * 4 / 12) = floor(336 / 12) = 28
        Assert.Equal(28, body.Hp);
        Assert.Contains("mainStat", body.HpFormula);
        Assert.Contains("classMultiplier", body.HpFormula);
    }

    [Fact]
    public async Task GetMyCharacter_WarriorLevel1_ReturnsDefenseCritFloorAndFormulas()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("WarDC");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- Warrior AGI = 6, lvl 1, item = 0 -> CritDamage = 100 + floor(12 * 6 / 1) = 172.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(0, body.DefensePercent);
        Assert.Equal(DerivedStatsFormulas.DefenseFormulaTemplate, body.DefenseFormula);
        Assert.Equal("equipmentDefense / level", body.DefenseFormula);
        Assert.Equal(0, body.CritChancePercent);
        Assert.Equal(DerivedStatsFormulas.CritChanceFormulaTemplate, body.CritChanceFormula);
        Assert.Equal("critPoints / level", body.CritChanceFormula);
        Assert.Equal(172, body.CritDamagePercent);
        Assert.Equal(DerivedStatsFormulas.CritDamageFormulaTemplate, body.CritDamageFormula);
        Assert.Equal("100 + 12 × agi / level + 2.5 × item / level", body.CritDamageFormula);
        // CritDamageVariables sub-object exposes the formula inputs.
        Assert.NotNull(body.CritDamageVariables);
        Assert.Equal(6, body.CritDamageVariables.Agi);
        Assert.Equal(0, body.CritDamageVariables.Item);
        Assert.Equal(1, body.CritDamageVariables.Level);
        // UpgradeCosts embedded directly; fresh character -> all 4 costs equal 1.
        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(1L, body.UpgradeCosts.CritChanceCost);
    }

    [Fact]
    public async Task GetMyCharacter_RangerLevel1_ReturnsDefenseCritFloorAndFormulas()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("RngDC");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Ranger));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- Ranger AGI = 14, lvl 1, item = 0 -> CritDamage = 100 + floor(12 * 14 / 1) = 268.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(0, body.DefensePercent);
        Assert.Equal(DerivedStatsFormulas.DefenseFormulaTemplate, body.DefenseFormula);
        Assert.Equal("equipmentDefense / level", body.DefenseFormula);
        Assert.Equal(0, body.CritChancePercent);
        Assert.Equal(DerivedStatsFormulas.CritChanceFormulaTemplate, body.CritChanceFormula);
        Assert.Equal("critPoints / level", body.CritChanceFormula);
        Assert.Equal(268, body.CritDamagePercent);
        Assert.Equal(DerivedStatsFormulas.CritDamageFormulaTemplate, body.CritDamageFormula);
        Assert.Equal("100 + 12 × agi / level + 2.5 × item / level", body.CritDamageFormula);
        Assert.NotNull(body.CritDamageVariables);
        Assert.Equal(14, body.CritDamageVariables.Agi);
        Assert.Equal(0, body.CritDamageVariables.Item);
        Assert.Equal(1, body.CritDamageVariables.Level);
        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(1L, body.UpgradeCosts.CritChanceCost);
    }

    [Fact]
    public async Task GetMyCharacter_MageLevel1_ReturnsDefenseCritFloorAndFormulas()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("MagDC");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- Mage AGI = 7, lvl 1, item = 0 -> CritDamage = 100 + floor(12 * 7 / 1) = 184.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(0, body.DefensePercent);
        Assert.Equal(DerivedStatsFormulas.DefenseFormulaTemplate, body.DefenseFormula);
        Assert.Equal("equipmentDefense / level", body.DefenseFormula);
        Assert.Equal(0, body.CritChancePercent);
        Assert.Equal(DerivedStatsFormulas.CritChanceFormulaTemplate, body.CritChanceFormula);
        Assert.Equal("critPoints / level", body.CritChanceFormula);
        Assert.Equal(184, body.CritDamagePercent);
        Assert.Equal(DerivedStatsFormulas.CritDamageFormulaTemplate, body.CritDamageFormula);
        Assert.Equal("100 + 12 × agi / level + 2.5 × item / level", body.CritDamageFormula);
        Assert.NotNull(body.CritDamageVariables);
        Assert.Equal(7, body.CritDamageVariables.Agi);
        Assert.Equal(0, body.CritDamageVariables.Item);
        Assert.Equal(1, body.CritDamageVariables.Level);
        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(1L, body.UpgradeCosts.CritChanceCost);
    }

    [Fact]
    public async Task GetMyCharacter_FreshCharacter_ResponseIncludesUpgradeCostsAndCritDamageVariables()
    {
        // Arrange -- new feature: CharacterResponseDto now embeds UpgradeCosts and CritDamageVariables sub-objects.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Full");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- both sub-objects present and well-formed.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);

        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(1L, body.UpgradeCosts.StrengthCost);
        Assert.Equal(1L, body.UpgradeCosts.AgilityCost);
        Assert.Equal(1L, body.UpgradeCosts.IntelligenceCost);
        Assert.Equal(1L, body.UpgradeCosts.CritChanceCost);

        Assert.NotNull(body.CritDamageVariables);
        // Warrior AGI = 6, item = 0 (no items yet), level = 1.
        Assert.Equal(6, body.CritDamageVariables.Agi);
        Assert.Equal(0, body.CritDamageVariables.Item);
        Assert.Equal(1, body.CritDamageVariables.Level);
    }

    [Fact]
    public async Task GetMyCharacter_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMyCharacter_NoCharacterYet_Returns404()
    {
        // Arrange -- fresh user, no character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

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
