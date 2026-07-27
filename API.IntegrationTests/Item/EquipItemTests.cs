namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class EquipItemTests : IntegrationTestBase
{
    public EquipItemTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task EquipItem_Returns204_WhenItemValidAndOwnedAndMatchingClass()
    {
        // Arrange -- Tester grants themselves a same-class item, then equips it.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);

        // Act
        var response = await ownerClient.PatchAsync(EquipUrl(grant.Id), content: null);

        // Assert -- 204 No Content with empty body.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task EquipItem_PersistsIsEquippedTrue_WhenSuccess()
    {
        // Arrange
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Ranger);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Rare, ItemSlot.Chest);

        // Act
        var response = await ownerClient.PatchAsync(EquipUrl(grant.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert -- GET inventory now reports the item as equipped.
        var inventoryResponse = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);

        var item = Assert.Single(inventory, i => i.Id == grant.Id);
        Assert.True(item.IsEquipped);
    }

    [Fact]
    public async Task EquipItem_Returns401_WhenNoAuth()
    {
        // Act -- no Authorization header.
        var response = await Client.PatchAsync(EquipUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EquipItem_Returns400_WhenItemIdIsEmptyGuid()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act -- Guid.Empty trips the validator NotEmpty rule.
        var response = await client.PatchAsync(EquipUrl(Guid.Empty), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task EquipItem_Returns404_WhenItemDoesNotExist()
    {
        // Arrange -- authenticated caller WITH a character; random unknown itemId.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.PatchAsync(EquipUrl(Guid.NewGuid()), content: null);

        // Assert -- 404 ProblemDetails surfaces ItemNotFound.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    [Fact]
    public async Task EquipItem_Returns404_WhenItemBelongsToAnotherCharacter()
    {
        // Arrange -- user B (Tester) owns an item; user A authenticates with a separate character.
        var (otherClient, otherCharacter) = await CreateTesterClientWithCharacterAsync(CharacterClass.Mage);
        var otherItem = await GrantItemAsync(otherClient, otherCharacter.Id, ItemRarity.Rare, ItemSlot.Chest);

        var (_, _, callerToken, _) = await RegisterAndLoginUserAsync();
        var callerClient = CreateAuthenticatedClient(callerToken);
        await CreateCharacterAsync(callerClient, CharacterClass.Warrior);

        // Act -- the caller tries to equip an item that does NOT belong to its character.
        var response = await callerClient.PatchAsync(EquipUrl(otherItem.Id), content: null);

        // Assert -- 404 to avoid leaking the existence of the resource (anti-IDOR).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    [Fact]
    public async Task EquipItem_Returns404_WhenCallerHasNoCharacter()
    {
        // Arrange -- fresh authenticated user with NO character.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PatchAsync(EquipUrl(Guid.NewGuid()), content: null);

        // Assert -- short-circuit on missing character with CharacterNotFound.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, problem.Detail);
    }

    [Fact]
    public async Task EquipItem_Returns409_WhenItemClassDoesNotMatchCharacterClass()
    {
        // Arrange -- Warrior character; we seed a Mage-class item directly into their inventory.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var foreignItemId = await SeedItemAsync(character.Id, CharacterClass.Mage, ItemSlot.Helmet, isEquipped: false);

        // Act
        var response = await ownerClient.PatchAsync(EquipUrl(foreignItemId), content: null);

        // Assert -- 409 from EquipmentConflictDomainException translation.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(BackBase.Domain.Constants.ItemDomainErrors.CannotEquipForeignClassItem, problem.Detail);

        // And the item must still be unequipped.
        var stored = await GetStoredItemAsync(foreignItemId);
        Assert.NotNull(stored);
        Assert.False(stored!.IsEquipped);
    }

    [Fact]
    public async Task EquipItem_Returns409_WhenAnotherItemAlreadyEquippedInSameSlot()
    {
        // Arrange -- two same-slot items; first one is equipped, second one cannot be equipped.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var first = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);
        var second = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);

        var firstEquip = await ownerClient.PatchAsync(EquipUrl(first.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, firstEquip.StatusCode);

        // Act -- the second helmet collides with the first one's slot.
        var response = await ownerClient.PatchAsync(EquipUrl(second.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(BackBase.Domain.Constants.ItemDomainErrors.SlotAlreadyOccupied, problem.Detail);

        // The second item must NOT have been equipped.
        var stored = await GetStoredItemAsync(second.Id);
        Assert.NotNull(stored);
        Assert.False(stored!.IsEquipped);
    }

    [Fact]
    public async Task EquipItem_Returns409_WhenItemAlreadyEquipped()
    {
        // Arrange -- equip once successfully, then attempt to equip the SAME item again (idempotency check).
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var item = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        var firstEquip = await ownerClient.PatchAsync(EquipUrl(item.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, firstEquip.StatusCode);

        // Act
        var secondEquip = await ownerClient.PatchAsync(EquipUrl(item.Id), content: null);

        // Assert -- second equip is rejected with 409.
        Assert.Equal(HttpStatusCode.Conflict, secondEquip.StatusCode);
        var problem = await secondEquip.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(BackBase.Domain.Constants.ItemDomainErrors.SlotAlreadyOccupied, problem.Detail);
    }

    [Fact]
    public async Task EquipItem_PropagatesStrengthBonusToCharacterStats()
    {
        // Arrange -- baseline character stats (no equipment).
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        var beforeResponse = await ownerClient.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, beforeResponse.StatusCode);
        var beforeStats = await beforeResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(beforeStats);

        // Seed a same-class, deterministic +N Strength helmet directly in the DB.
        const int strengthBonus = 25;
        var itemId = await SeedItemAsync(
            character.Id,
            CharacterClass.Warrior,
            ItemSlot.Helmet,
            isEquipped: false,
            stats: new[] { new ItemStatBonus(ItemStatType.Strength, strengthBonus) });

        // Act -- equip it.
        var equip = await ownerClient.PatchAsync(EquipUrl(itemId), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Assert -- stats reflect the bonus.
        var afterResponse = await ownerClient.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, afterResponse.StatusCode);
        var afterStats = await afterResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(afterStats);

        Assert.Equal(beforeStats.Strength + strengthBonus, afterStats.Strength);
    }

    // ----- helpers -----

    private static string EquipUrl(Guid itemId) => $"{TestConstants.Urls.ItemsBase}/{itemId}/equip";

    private async Task<StoredItem?> GetStoredItemAsync(Guid itemId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var item = await dbContext.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId);
        return item is null ? null : new StoredItem(item.Id, item.CharacterId, item.IsEquipped);
    }

    private async Task<Guid> SeedItemAsync(
        Guid characterId,
        CharacterClass itemClass,
        ItemSlot slot,
        bool isEquipped,
        IReadOnlyList<ItemStatBonus>? stats = null)
    {
        // Build a real domain Item through the generator (only safe public path), then if the requested
        // class differs from the generator's, rewrite the Class column directly to bypass the generator
        // constraint (Generator always uses character.Class).
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var rng = new MaxRollRandomSource();
        var generated = ItemGenerator.Generate(
            level: 1,
            characterClass: itemClass,
            rarity: ItemRarity.Common,
            slot: slot,
            rng: rng);

        // If specific stats are provided, build a GeneratedItem replacing the stat list.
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
        if (isEquipped)
        {
            // MarkEquipped is internal -- can't call it directly from tests. Persist as unequipped, then UPDATE.
        }

        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync();

        if (isEquipped)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "UPDATE \"Items\" SET \"IsEquipped\" = TRUE WHERE \"Id\" = {0}",
                item.Id);
        }

        return item.Id;
    }

    private sealed record StoredItem(Guid Id, Guid CharacterId, bool IsEquipped);
}
