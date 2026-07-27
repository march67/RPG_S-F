namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetCharacterInventoryTests : IntegrationTestBase
{
    public GetCharacterInventoryTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetInventory_Owner_Returns200WithItems()
    {
        // Arrange — the owner is a Tester so they can self-grant an item to seed the inventory.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Single(inventory);

        var item = inventory[0];
        Assert.Equal(grant.Id, item.Id);
        Assert.Equal(character.Id, item.CharacterId);
        Assert.Equal(ItemSlot.Helmet, item.Slot);
        Assert.Equal(ItemRarity.Common, item.Rarity);
        Assert.False(item.IsEquipped);
        Assert.NotEmpty(item.Stats);
    }

    [Fact]
    public async Task GetInventory_OwnerWithNoItems_Returns200EmptyList()
    {
        // Arrange
        var (_, _, ownerToken, _) = await RegisterAndLoginUserAsync();
        var ownerClient = CreateAuthenticatedClient(ownerToken);
        var character = await CreateCharacterAsync(ownerClient, CharacterClass.Mage);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Empty(inventory);
    }

    [Fact]
    public async Task GetInventory_OtherPlayer_Returns403()
    {
        // Arrange — owner creates a character, a different player tries to read it.
        var (_, _, ownerToken, _) = await RegisterAndLoginUserAsync();
        var ownerClient = CreateAuthenticatedClient(ownerToken);
        var character = await CreateCharacterAsync(ownerClient, CharacterClass.Warrior);

        var (_, _, otherToken, _) = await RegisterAndLoginUserAsync();
        var otherClient = CreateAuthenticatedClient(otherToken);

        // Act
        var response = await otherClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_Admin_CanReadAnyInventory_Returns200()
    {
        // Arrange — the owner (a Tester) self-grants one item; an admin then reads that inventory.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Ranger);
        await GrantItemAsync(ownerClient, character.Id, ItemRarity.Rare, ItemSlot.Chest);

        var adminClient = await CreateAdminClientAsync();

        // Act — admin reads someone else's inventory.
        var response = await adminClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Single(inventory);
        Assert.Equal(character.Id, inventory[0].CharacterId);
    }

    [Fact]
    public async Task GetInventory_UnknownCharacter_Returns404()
    {
        // Arrange
        var (_, _, ownerToken, _) = await RegisterAndLoginUserAsync();
        var ownerClient = CreateAuthenticatedClient(ownerToken);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_Unauthenticated_Returns401()
    {
        // Act
        var response = await Client.GetAsync(TestConstants.Urls.CharacterInventory(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_NoFilter_ReturnsAllItems()
    {
        // Arrange -- two items, one equipped, one not. No filter -> both must be returned.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var equipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);
        var unequipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        var equip = await ownerClient.PatchAsync(EquipUrl(equipped.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act
        var response = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Equal(2, inventory.Count);
        Assert.Contains(inventory, i => i.Id == equipped.Id && i.IsEquipped);
        Assert.Contains(inventory, i => i.Id == unequipped.Id && !i.IsEquipped);
    }

    [Fact]
    public async Task GetInventory_EquippedOnlyTrue_ReturnsOnlyEquippedItems()
    {
        // Arrange
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var equipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);
        var unequipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        var equip = await ownerClient.PatchAsync(EquipUrl(equipped.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act -- ?equippedOnly=true.
        var response = await ownerClient.GetAsync(
            TestConstants.Urls.CharacterInventory(character.Id) + "?equippedOnly=true");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Single(inventory);
        Assert.Equal(equipped.Id, inventory[0].Id);
        Assert.True(inventory[0].IsEquipped);
        Assert.DoesNotContain(inventory, i => i.Id == unequipped.Id);
    }

    [Fact]
    public async Task GetInventory_EquippedOnlyFalse_ReturnsOnlyUnequippedItems()
    {
        // Arrange
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var equipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);
        var unequipped = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        var equip = await ownerClient.PatchAsync(EquipUrl(equipped.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act -- ?equippedOnly=false.
        var response = await ownerClient.GetAsync(
            TestConstants.Urls.CharacterInventory(character.Id) + "?equippedOnly=false");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var inventory = await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Single(inventory);
        Assert.Equal(unequipped.Id, inventory[0].Id);
        Assert.False(inventory[0].IsEquipped);
        Assert.DoesNotContain(inventory, i => i.Id == equipped.Id);
    }

    private static string EquipUrl(Guid itemId) => $"{TestConstants.Urls.ItemsBase}/{itemId}/equip";
}
