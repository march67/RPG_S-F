namespace BackBase.API.IntegrationTests.Item;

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
public sealed class GetGeneratedItemTests : IntegrationTestBase
{
    public GetGeneratedItemTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetGeneratedItem_WithCharacter_NoLevel_UsesCharacterLevel()
    {
        // Arrange -- fresh character is level 1; omitting level should fall back to it.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Helmet)));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<GeneratedItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        Assert.Equal(character.Level, item.Level);
        Assert.Equal(CharacterClass.Warrior, item.CharacterClass);
        Assert.Equal(ItemRarity.Common, item.Rarity);
        Assert.Equal(ItemSlot.Helmet, item.Slot);
    }

    [Fact]
    public async Task GetGeneratedItem_ExplicitLevel_UsesProvidedLevel()
    {
        // Arrange -- explicit level wins; no character required, but the user is still authenticated.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        const int requestedLevel = 50;

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWithLevel(
            nameof(CharacterClass.Mage), nameof(ItemRarity.Rare), nameof(ItemSlot.Amulet), requestedLevel));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<GeneratedItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        Assert.Equal(requestedLevel, item.Level);
        Assert.Equal(CharacterClass.Mage, item.CharacterClass);
        Assert.Equal(ItemRarity.Rare, item.Rarity);
        Assert.Equal(ItemSlot.Amulet, item.Slot);
    }

    [Fact]
    public async Task GetGeneratedItem_WeaponSlot_ReturnsWeaponDamage()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var item = await GetGeneratedItemAsync(
            client, nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Weapon), level: 20);

        // Assert
        Assert.Equal(ItemSlot.Weapon, item.Slot);
        Assert.NotNull(item.WeaponDamage);
        Assert.True(item.WeaponDamage!.Min >= 1);
        Assert.True(item.WeaponDamage.Min <= item.WeaponDamage.Max);
    }

    [Fact]
    public async Task GetGeneratedItem_NonWeaponSlot_HasNoWeaponDamage()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var item = await GetGeneratedItemAsync(
            client, nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Belt), level: 20);

        // Assert
        Assert.Equal(ItemSlot.Belt, item.Slot);
        Assert.Null(item.WeaponDamage);
    }

    [Fact]
    public async Task GetGeneratedItem_Common_ArmorBearingSlot_ProducesSingleRandomStatPlusArmor()
    {
        // Arrange -- Boots is armor-bearing: Common -> 1 random stat + 1 appended Armor stat.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var item = await GetGeneratedItemAsync(
            client, nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Boots), level: 20);

        // Assert
        Assert.Equal(2, item.Stats.Count);
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
        Assert.Single(item.Stats, s => s.StatType != ItemStatType.Armor);
        Assert.All(item.Stats, s => Assert.True(s.Value >= 1));
    }

    [Fact]
    public async Task GetGeneratedItem_Rare_ArmorBearingSlot_ProducesTwoRandomStatsPlusArmor()
    {
        // Arrange -- Gloves is armor-bearing: Rare -> 2 random stats + 1 appended Armor stat.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var item = await GetGeneratedItemAsync(
            client, nameof(CharacterClass.Ranger), nameof(ItemRarity.Rare), nameof(ItemSlot.Gloves), level: 20);

        // Assert -- 2 distinct random stats + exactly one Armor stat, all types distinct.
        Assert.Equal(3, item.Stats.Count);
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
        Assert.Equal(2, item.Stats.Count(s => s.StatType != ItemStatType.Armor));
        Assert.Equal(item.Stats.Count, item.Stats.Select(s => s.StatType).Distinct().Count());
        Assert.All(item.Stats, s => Assert.True(s.Value >= 1));
    }

    [Fact]
    public async Task GetGeneratedItem_Legendary_ArmorBearingSlot_ProducesThreeRandomStatsPlusArmor()
    {
        // Arrange -- Belt is armor-bearing: Legendary -> 3 random stats + 1 appended Armor stat.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var item = await GetGeneratedItemAsync(
            client, nameof(CharacterClass.Mage), nameof(ItemRarity.Legendary), nameof(ItemSlot.Belt), level: 20);

        // Assert
        Assert.Equal(4, item.Stats.Count);
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
        Assert.Equal(3, item.Stats.Count(s => s.StatType != ItemStatType.Armor));
        Assert.Equal(item.Stats.Count, item.Stats.Select(s => s.StatType).Distinct().Count());
        Assert.All(item.Stats, s => Assert.True(s.Value >= 1));
    }

    [Fact]
    public async Task GetGeneratedItem_InvalidRarity_Returns400()
    {
        // Arrange -- 999 binds to an undefined ItemRarity; FluentValidation IsInEnum rejects it.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            nameof(CharacterClass.Warrior), "999", nameof(ItemSlot.Helmet)));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Fact]
    public async Task GetGeneratedItem_InvalidClass_Returns400()
    {
        // Arrange -- "Z" is not a member of CharacterClass; model binding fails before the validator.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            "Z", nameof(ItemRarity.Common), nameof(ItemSlot.Helmet)));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Fact]
    public async Task GetGeneratedItem_InvalidSlot_Returns400()
    {
        // Arrange -- 999 binds to an undefined ItemSlot; FluentValidation IsInEnum rejects it.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), "999"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(CharacterConstants.MaxLevel + 1)]
    public async Task GetGeneratedItem_LevelOutOfRange_Returns400(int level)
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWithLevel(
            nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Helmet), level));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
    }

    [Fact]
    public async Task GetGeneratedItem_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Helmet)));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetGeneratedItem_NoCharacterAndNoLevel_Returns404()
    {
        // Arrange -- fresh user, no character, no level param -> nothing to derive the level from.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GeneratedItemWith(
            nameof(CharacterClass.Warrior), nameof(ItemRarity.Common), nameof(ItemSlot.Helmet)));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    private async Task<GeneratedItemResponseDto> GetGeneratedItemAsync(
        HttpClient client, string characterClass, string rarity, string slot, int level)
    {
        var response = await client.GetAsync(
            TestConstants.Urls.GeneratedItemWithLevel(characterClass, rarity, slot, level));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<GeneratedItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        return item;
    }
}
