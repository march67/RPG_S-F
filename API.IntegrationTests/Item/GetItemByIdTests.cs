namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetItemByIdTests : IntegrationTestBase
{
    public GetItemByIdTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetItemById_Owner_Returns200WithItem()
    {
        // Arrange — the owner is a Tester so they can self-grant the item under test.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Legendary, ItemSlot.Weapon);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var item = await response.Content.ReadFromJsonAsync<ItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        Assert.Equal(grant.Id, item.Id);
        Assert.Equal(character.Id, item.CharacterId);
        Assert.Equal(ItemSlot.Weapon, item.Slot);
        Assert.Equal(ItemRarity.Legendary, item.Rarity);
        Assert.False(item.IsEquipped);
        Assert.NotNull(item.WeaponDamage);
        Assert.NotEmpty(item.Stats);
    }

    [Fact]
    public async Task GetItemById_OtherPlayer_Returns403()
    {
        // Arrange — the owner (a Tester) self-grants an item; a different player tries to read it.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id);

        var (_, _, otherToken, _) = await RegisterAndLoginUserAsync();
        var otherClient = CreateAuthenticatedClient(otherToken);

        // Act
        var response = await otherClient.GetAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetItemById_Admin_CanReadAnyItem_Returns200()
    {
        // Arrange — the owner (a Tester) self-grants an item; an admin then reads it.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Mage);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Rare, ItemSlot.Amulet);

        var adminClient = await CreateAdminClientAsync();

        // Act — admin reads an item owned by someone else.
        var response = await adminClient.GetAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var item = await response.Content.ReadFromJsonAsync<ItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        Assert.Equal(grant.Id, item.Id);
        Assert.Equal(character.Id, item.CharacterId);
    }

    [Fact]
    public async Task GetItemById_UnknownItem_Returns404()
    {
        // Arrange
        var (_, _, ownerToken, _) = await RegisterAndLoginUserAsync();
        var ownerClient = CreateAuthenticatedClient(ownerToken);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.ItemById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetItemById_Unauthenticated_Returns401()
    {
        // Act
        var response = await Client.GetAsync(TestConstants.Urls.ItemById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
