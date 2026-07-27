namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class UnequipItemTests : IntegrationTestBase
{
    public UnequipItemTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task UnequipItem_Returns204_WhenItemIsEquipped()
    {
        // Arrange -- grant a same-class item and equip it.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var item = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);

        var equip = await ownerClient.PatchAsync(EquipUrl(item.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act
        var response = await ownerClient.PatchAsync(UnequipUrl(item.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task UnequipItem_PersistsIsEquippedFalse_WhenSuccess()
    {
        // Arrange
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Ranger);
        var item = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Chest);

        var equip = await ownerClient.PatchAsync(EquipUrl(item.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act
        var unequip = await ownerClient.PatchAsync(UnequipUrl(item.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, unequip.StatusCode);

        // Assert -- inventory exposes IsEquipped == false.
        var inventoryResponse = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        var dto = Assert.Single(inventory, i => i.Id == item.Id);
        Assert.False(dto.IsEquipped);
    }

    [Fact]
    public async Task UnequipItem_Returns401_WhenNoAuth()
    {
        // Act -- no Authorization header.
        var response = await Client.PatchAsync(UnequipUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnequipItem_Returns400_WhenItemIdIsEmptyGuid()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PatchAsync(UnequipUrl(Guid.Empty), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task UnequipItem_Returns404_WhenItemDoesNotExist()
    {
        // Arrange -- authenticated user WITH a character, random unknown item id.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.PatchAsync(UnequipUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    [Fact]
    public async Task UnequipItem_Returns404_WhenItemBelongsToAnotherCharacter()
    {
        // Arrange -- user B owns and equips an item; user A authenticates with their own character.
        var (otherClient, otherCharacter) = await CreateTesterClientWithCharacterAsync(CharacterClass.Mage);
        var otherItem = await GrantItemAsync(otherClient, otherCharacter.Id, ItemRarity.Common, ItemSlot.Helmet);
        var otherEquip = await otherClient.PatchAsync(EquipUrl(otherItem.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, otherEquip.StatusCode);

        var (_, _, callerToken, _) = await RegisterAndLoginUserAsync();
        var callerClient = CreateAuthenticatedClient(callerToken);
        await CreateCharacterAsync(callerClient, CharacterClass.Warrior);

        // Act -- the caller tries to unequip someone else's item.
        var response = await callerClient.PatchAsync(UnequipUrl(otherItem.Id), content: null);

        // Assert -- 404 to avoid leaking existence.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    [Fact]
    public async Task UnequipItem_Returns404_WhenCallerHasNoCharacter()
    {
        // Arrange -- fresh authenticated user with NO character.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PatchAsync(UnequipUrl(Guid.NewGuid()), content: null);

        // Assert -- short-circuit on missing character with CharacterNotFound.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, problem.Detail);
    }

    [Fact]
    public async Task UnequipItem_Returns409_WhenItemIsNotEquipped()
    {
        // Arrange -- item exists in inventory but is NOT equipped.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var item = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        // Act -- attempt to unequip an unequipped item.
        var response = await ownerClient.PatchAsync(UnequipUrl(item.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(ItemDomainErrors.ItemNotEquipped, problem.Detail);
    }

    [Fact]
    public async Task EquipThenUnequip_RestoresInitialCharacterStats()
    {
        // Arrange -- baseline stats.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        var baselineResponse = await ownerClient.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, baselineResponse.StatusCode);
        var baseline = await baselineResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(baseline);

        // Seed a same-class item with a deterministic +N Strength bonus.
        const int strengthBonus = 30;
        var itemId = await SeedItemAsync(
            character.Id,
            CharacterClass.Warrior,
            ItemSlot.Helmet,
            stats: new[] { new BackBase.Domain.ValueObjects.ItemStatBonus(ItemStatType.Strength, strengthBonus) });

        // Equip -> stats grow.
        var equip = await ownerClient.PatchAsync(EquipUrl(itemId), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        var equippedResponse = await ownerClient.GetAsync(TestConstants.Urls.MyCharacter);
        var equipped = await equippedResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(equipped);
        Assert.Equal(baseline.Strength + strengthBonus, equipped.Strength);

        // Act -- Unequip the item.
        var unequip = await ownerClient.PatchAsync(UnequipUrl(itemId), content: null);
        Assert.Equal(HttpStatusCode.NoContent, unequip.StatusCode);

        // Assert -- stats return to baseline.
        var afterResponse = await ownerClient.GetAsync(TestConstants.Urls.MyCharacter);
        var after = await afterResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(after);
        Assert.Equal(baseline.Strength, after.Strength);
    }

    [Fact]
    public async Task UnequipItem_CapBehavior_UnequippingAt17_BlocksFurtherGrants()
    {
        // This test pins down Character.TryAddItem: the inventory cap counts only unequipped items.
        // Flow:
        //   1. Grant 1 item, equip it (now 0 unequipped + 1 equipped = 1 total).
        //   2. Grant 16 items (the cap of MaxUnequippedItems). Total = 17 (16 unequipped + 1 equipped).
        //   3. Unequip the original item -> it becomes the 17th UNEQUIPPED item.
        //   4. Trying to grant another item must now fail with 409 InventoryFull.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // 1. Grant + equip a Helmet.
        var equippedItem = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);
        var equip = await ownerClient.PatchAsync(EquipUrl(equippedItem.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // 2. Fill the unequipped cap to MaxUnequippedItems.
        for (var i = 0; i < BackBase.Domain.Constants.ItemConstants.MaxUnequippedItems; i++)
        {
            await GrantItemAsync(ownerClient, character.Id);
        }

        // Sanity -- one extra grant should already be rejected.
        var fullGrant = await ownerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Boots));
        Assert.Equal(HttpStatusCode.Conflict, fullGrant.StatusCode);

        // 3. Unequip the original helmet -- it becomes the 17th UNEQUIPPED row.
        var unequip = await ownerClient.PatchAsync(UnequipUrl(equippedItem.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, unequip.StatusCode);

        // 4. A further grant must still be rejected with 409 InventoryFull.
        var response = await ownerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Boots));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(ItemErrorMessages.InventoryFull, problem.Detail);

        // Inventory now contains exactly 17 items (16 originally unequipped + the formerly-equipped one).
        var inventoryResponse = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Equal(BackBase.Domain.Constants.ItemConstants.MaxUnequippedItems + 1, inventory.Count);
        Assert.All(inventory, i => Assert.False(i.IsEquipped));
    }

    // ----- helpers -----

    private static string EquipUrl(Guid itemId) => $"{TestConstants.Urls.ItemsBase}/{itemId}/equip";
    private static string UnequipUrl(Guid itemId) => $"{TestConstants.Urls.ItemsBase}/{itemId}/unequip";

    private async Task<Guid> SeedItemAsync(
        Guid characterId,
        CharacterClass itemClass,
        ItemSlot slot,
        IReadOnlyList<BackBase.Domain.ValueObjects.ItemStatBonus>? stats = null)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var rng = new MaxRollRandomSource();
        var generated = ItemGenerator.Generate(
            level: 1,
            characterClass: itemClass,
            rarity: ItemRarity.Common,
            slot: slot,
            rng: rng);

        if (stats is not null)
        {
            generated = new BackBase.Domain.ValueObjects.GeneratedItem(
                generated.Level,
                generated.CharacterClass,
                generated.Rarity,
                generated.Slot,
                generated.WeaponDamage,
                stats);
        }

        var item = Item.FromGenerated(generated, characterId);
        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync();
        return item.Id;
    }
}
