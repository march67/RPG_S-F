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
public sealed class UpgradeAttributeTests : IntegrationTestBase
{
    public UpgradeAttributeTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task UpgradeAttribute_ValidInputWithEnoughGold_Returns200_AndIncrementsAttribute()
    {
        // Arrange -- Fresh Warrior: StrengthLevel = 1, cost = 1 (linear formula).
        // Starter gold (5) already covers the upgrade, no extra grant needed.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Upg"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));

        // Assert -- StrengthLevel goes 1 -> 2, resolved Strength = baseStrength (14) + delta (1) = 15.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(15, body.Strength);
        Assert.Equal(CharacterConstants.StarterGold - 1L, body.Gold);
        // Hp recomputes with new mainStat STR 15: floor((5 + 1 + 0) * 15 * 4 / 12) = floor(360 / 12) = 30 (Warrior mult = 4).
        Assert.Equal(30, body.Hp);
        // Warrior primary = STR. After upgrade: mainStat = 15, multiplier = 15/10 = 1.5.
        // Unarmed: Damage = (floor(1.5 * 3), floor(1.5 * 5)) = (4, 7).
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task UpgradeAttribute_Warrior_UpgradesNonPrimaryAgility_LeavesDamageUnchanged()
    {
        // Arrange -- Warrior's primary stat is STR. Upgrading AGI must NOT change damage.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("NonPri"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var beforeUpgrade = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(beforeUpgrade);
        Assert.Equal(4, beforeUpgrade.Damage.Min);
        Assert.Equal(7, beforeUpgrade.Damage.Max);

        // Act -- upgrade Agility (non-primary for Warrior).
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Agility));

        // Assert -- AgilityLevel 1 -> 2, resolved Agility = 6 + 1 = 7. Strength unchanged at 14.
        // Damage still uses STR (mainStat = 14), so multiplier stays 1.4 -> Damage = (4, 7).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(14, body.Strength);
        Assert.Equal(7, body.Agility);
        Assert.NotNull(body.Damage);
        Assert.Equal(4, body.Damage.Min);
        Assert.Equal(7, body.Damage.Max);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
    }

    [Fact]
    public async Task UpgradeAttribute_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpgradeAttribute_InvalidStatValueAsNumber_Returns400()
    {
        // Arrange -- raw JSON with out-of-range numeric enum value. JsonStringEnumConverter still parses
        // numbers, but the FluentValidation IsInEnum() rule rejects undefined values -> 400.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("BadN"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var content = new StringContent("{\"attribute\":999}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(TestConstants.Urls.AttributeUpgrades, content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("attribute", body.Errors.Keys);
    }

    [Fact]
    public async Task UpgradeAttribute_InvalidStatValueAsString_Returns400()
    {
        // Arrange -- raw JSON with an unknown enum NAME. JsonStringEnumConverter rejects undefined names
        // during deserialization, surfacing as a model-binding 400.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("BadS"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var content = new StringContent("{\"attribute\":\"NotAStat\"}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(TestConstants.Urls.AttributeUpgrades, content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpgradeAttribute_MissingAttributeField_Returns400()
    {
        // Arrange -- empty body; the model bind succeeds with Attribute = default(UpgradeableStat) = 0,
        // and IsInEnum() rejects 0 because it's not a defined enum value -> 400.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("BadE"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(TestConstants.Urls.AttributeUpgrades, content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpgradeAttribute_NoCharacter_Returns404()
    {
        // Arrange -- user logs in but never created a character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task UpgradeAttribute_InsufficientGold_Returns409()
    {
        // Arrange -- drain starter gold by upgrading Strength until the next cost exceeds gold.
        // StarterGold = 5. Costs: 1 (5->4, lvl 2), 2 (4->2, lvl 3). Next cost = 3, gold = 2 -> 409.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Poor"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var firstUpgrade = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));
        Assert.Equal(HttpStatusCode.OK, firstUpgrade.StatusCode);

        var secondUpgrade = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));
        Assert.Equal(HttpStatusCode.OK, secondUpgrade.StatusCode);

        // Act -- third upgrade should fail (gold = 2, cost = 3).
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CharacterErrorMessages.InsufficientGold, body.Detail);
    }

    [Fact]
    public async Task UpgradeAttribute_CritChance_ValidInputWithEnoughGold_Returns200_AndIncrementsCritChanceLevel()
    {
        // Arrange -- Fresh Warrior: CritChanceLevel = 1 -> cost = 1. Gold debits to 4.
        // After upgrade: CritChanceLevel = 2 -> critPoints (= CritChanceLevel - 1) = 1.
        // CritChancePercent = critPoints / characterLevel = 1 / 1 = 1.
        // Next upgrade cost = 2 (linear formula at level 2).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Crit"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.CritChance));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterConstants.StarterGold - 1L, body.Gold);
        Assert.Equal(1, body.CritChancePercent);
        Assert.NotNull(body.UpgradeCosts);
        Assert.Equal(2L, body.UpgradeCosts.CritChanceCost);

        // The other three costs stay at 1 (their levels were not touched).
        Assert.Equal(1L, body.UpgradeCosts.StrengthCost);
        Assert.Equal(1L, body.UpgradeCosts.AgilityCost);
        Assert.Equal(1L, body.UpgradeCosts.IntelligenceCost);

        // Verify persistence: subsequent GET reflects the bumped CritChanceLevel via the upgrade-costs endpoint.
        var followUp = await client.GetAsync(TestConstants.Urls.MyUpgradeCosts);
        Assert.Equal(HttpStatusCode.OK, followUp.StatusCode);
        var followUpBody = await followUp.Content.ReadFromJsonAsync<UpgradeCostsResponseDto>(JsonOptions);
        Assert.NotNull(followUpBody);
        Assert.Equal(2L, followUpBody.CritChanceCost);
    }

    [Fact]
    public async Task UpgradeAttribute_CritChance_NoCharacter_Returns404()
    {
        // Arrange -- authenticated user with no character yet.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.CritChance));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task UpgradeAttribute_CritChance_InsufficientGold_Returns409()
    {
        // Arrange -- drain starter gold via STR upgrades.
        // Starter gold = 5. STR upgrades cost 1, 2 -> after two, gold = 2. Third STR costs 3 -> 409.
        // But we want to specifically test that a CritChance upgrade fails when broke.
        // After two STR upgrades, gold = 2 and CritChance cost = 1 (still affordable). So:
        // -- 1st STR (cost 1): gold 5 -> 4
        // -- 2nd STR (cost 2): gold 4 -> 2
        // -- 1st CritChance (cost 1): gold 2 -> 1, CritChanceLevel 1 -> 2
        // -- 2nd CritChance (cost 2): gold 1 < 2 -> 409 InsufficientGold.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Broke"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var firstStr = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));
        Assert.Equal(HttpStatusCode.OK, firstStr.StatusCode);

        var secondStr = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.Strength));
        Assert.Equal(HttpStatusCode.OK, secondStr.StatusCode);

        var firstCrit = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.CritChance));
        Assert.Equal(HttpStatusCode.OK, firstCrit.StatusCode);

        // Act -- second CritChance now needs 2 gold, only 1 left -> 409.
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.AttributeUpgrades,
            new UpgradeAttributeRequestDto(UpgradeableStat.CritChance));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CharacterErrorMessages.InsufficientGold, body.Detail);
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
