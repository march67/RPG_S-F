namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class DeleteItemTests : IntegrationTestBase
{
    public DeleteItemTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task DeleteItem_Returns204_WhenItemOwnedAndNotEquipped()
    {
        // Arrange -- a Tester self-grants an item so the inventory has one row.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Helmet);

        // Act
        var response = await ownerClient.DeleteAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert -- 204 No Content with empty body.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // The item must no longer be visible via the API.
        var inventoryResponse = await ownerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.DoesNotContain(inventory, i => i.Id == grant.Id);

        // The persisted row must also be gone (no soft-delete).
        var stored = await GetStoredItemAsync(grant.Id);
        Assert.Null(stored);
    }

    [Fact]
    public async Task DeleteItem_Returns401_WhenNoAuth()
    {
        // Act -- no Authorization header.
        var response = await Client.DeleteAsync(TestConstants.Urls.ItemById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteItem_Returns400_WhenItemIdIsEmptyGuid()
    {
        // Arrange -- a valid authenticated caller; the validator should trip on Guid.Empty.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.DeleteAsync(TestConstants.Urls.ItemById(Guid.Empty));

        // Assert -- 400 ProblemDetails with the validator's NotEmpty error key.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task DeleteItem_Returns404_WhenItemDoesNotExist()
    {
        // Arrange -- authenticated caller WITH a character; the itemId is random.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.DeleteAsync(TestConstants.Urls.ItemById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    [Fact]
    public async Task DeleteItem_Returns404_WhenItemBelongsToAnotherUser()
    {
        // Arrange -- user B (a Tester) self-grants an item; user A authenticates with a character of its own.
        var (otherClient, otherCharacter) = await CreateTesterClientWithCharacterAsync(CharacterClass.Mage);
        var otherItem = await GrantItemAsync(otherClient, otherCharacter.Id, ItemRarity.Rare, ItemSlot.Chest);

        var (_, _, callerToken, _) = await RegisterAndLoginUserAsync();
        var callerClient = CreateAuthenticatedClient(callerToken);
        await CreateCharacterAsync(callerClient, CharacterClass.Warrior);

        // Act -- the caller tries to delete an item that belongs to user B (anti-IDOR: must be 404).
        var response = await callerClient.DeleteAsync(TestConstants.Urls.ItemById(otherItem.Id));

        // Assert -- 404 (NOT 403), to avoid leaking the existence of the resource.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);

        // The other user's item must still exist in the database.
        var stored = await GetStoredItemAsync(otherItem.Id);
        Assert.NotNull(stored);
        Assert.Equal(otherCharacter.Id, stored!.CharacterId);
    }

    [Fact]
    public async Task DeleteItem_Returns404_WhenCallerHasNoCharacter()
    {
        // Arrange -- a fresh authenticated user with no character at all.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.DeleteAsync(TestConstants.Urls.ItemById(Guid.NewGuid()));

        // Assert -- the handler short-circuits on the missing character with CharacterNotFound.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, problem.Detail);
    }

    [Fact]
    public async Task DeleteItem_Returns409_WhenItemIsEquipped()
    {
        // Arrange -- a Tester self-grants an item; flip IsEquipped directly in DB (Issue #31 not yet implemented).
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Weapon);
        await SetItemEquippedAsync(grant.Id, true);

        // Act
        var response = await ownerClient.DeleteAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(ItemErrorMessages.CannotDeleteEquippedItem, problem.Detail);

        // The equipped item must still exist after the rejected delete.
        var stored = await GetStoredItemAsync(grant.Id);
        Assert.NotNull(stored);
        Assert.True(stored!.IsEquipped);
    }

    [Fact]
    public async Task DeleteItem_Returns404_OnSecondCall()
    {
        // Arrange -- a Tester self-grants an item and then deletes it once successfully.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Ranger);
        var grant = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Common, ItemSlot.Boots);

        var firstResponse = await ownerClient.DeleteAsync(TestConstants.Urls.ItemById(grant.Id));
        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);

        // Act -- a second delete on the same id; the item is gone, so the handler must return 404.
        var secondResponse = await ownerClient.DeleteAsync(TestConstants.Urls.ItemById(grant.Id));

        // Assert -- 404 (delete is NOT idempotent by design; this documents the chosen behavior).
        Assert.Equal(HttpStatusCode.NotFound, secondResponse.StatusCode);
        var problem = await secondResponse.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(ItemErrorMessages.ItemNotFound, problem.Detail);
    }

    private async Task<StoredItem?> GetStoredItemAsync(Guid itemId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var item = await dbContext.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId);
        return item is null ? null : new StoredItem(item.Id, item.CharacterId, item.IsEquipped);
    }

    private async Task SetItemEquippedAsync(Guid itemId, bool isEquipped)
    {
        // Item.IsEquipped has only a private setter and no public mutator (Issue #31 not yet implemented).
        // We bypass the domain by issuing a direct UPDATE so we can simulate an equipped item.
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Items\" SET \"IsEquipped\" = {0} WHERE \"Id\" = {1}",
            isEquipped, itemId);
    }

    private sealed record StoredItem(Guid Id, Guid CharacterId, bool IsEquipped);
}
