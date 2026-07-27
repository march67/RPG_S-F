namespace BackBase.API.IntegrationTests.Item;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class TesterGrantItemTests : IntegrationTestBase
{
    public TesterGrantItemTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GrantItem_TesterOnOwnCharacter_Returns201WithLocationAndItemBody()
    {
        // Arrange — a Tester with their own character (self-only endpoint).
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Rare, ItemSlot.Chest));

        // Assert — 201 Created.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var item = await response.Content.ReadFromJsonAsync<ItemResponseDto>(JsonOptions);
        Assert.NotNull(item);
        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal(character.Id, item.CharacterId);
        Assert.Equal(ItemSlot.Chest, item.Slot);
        Assert.Equal(ItemRarity.Rare, item.Rarity);
        Assert.False(item.IsEquipped);

        // Location header must point to GET /api/items/{itemId}.
        Assert.NotNull(response.Headers.Location);
        Assert.Contains($"/api/items/{item.Id}", response.Headers.Location!.ToString());

        // The Location must resolve to a readable item resource (200).
        var locationResponse = await testerClient.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, locationResponse.StatusCode);
        var fetched = await locationResponse.Content.ReadFromJsonAsync<ItemResponseDto>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(item.Id, fetched.Id);
        Assert.Equal(character.Id, fetched.CharacterId);

        // The granted item must now be present in the character inventory.
        var inventoryResponse = await testerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Contains(inventory, i => i.Id == item.Id);
    }

    [Fact]
    public async Task GrantItem_InventoryFull_Returns409AndInventoryStaysAtCap()
    {
        // Arrange — a Tester whose inventory we fill to the cap (deterministic count).
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        for (var i = 0; i < ItemConstants.MaxUnequippedItems; i++)
        {
            await GrantItemAsync(testerClient, character.Id);
        }

        // Act — the 17th grant exceeds the cap.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Helmet));

        // Assert — 409 Conflict (ProblemDetails).
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);

        // The rejected grant must NOT have been persisted: inventory stays at exactly the cap.
        var inventoryResponse = await testerClient.GetAsync(TestConstants.Urls.CharacterInventory(character.Id));
        Assert.Equal(HttpStatusCode.OK, inventoryResponse.StatusCode);
        var inventory = await inventoryResponse.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions);
        Assert.NotNull(inventory);
        Assert.Equal(ItemConstants.MaxUnequippedItems, inventory.Count);
    }

    [Fact]
    public async Task GrantItem_TesterOnAnotherUsersCharacter_Returns403()
    {
        // Arrange — a Tester, and a SEPARATE user owning a different character.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        var (_, _, otherToken, _) = await RegisterAndLoginUserAsync();
        var otherClient = CreateAuthenticatedClient(otherToken);
        var otherCharacter = await CreateCharacterAsync(otherClient, CharacterClass.Mage);

        // Act — the Tester tries to grant onto someone else's character (self-only).
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(otherCharacter.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Helmet));

        // Assert — character exists but is not owned by the requester.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GrantItem_AuthenticatedUserWithoutTesterRole_Returns403()
    {
        // Arrange — a plain Member (no Tester role) owning a character.
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        var character = await CreateCharacterAsync(memberClient, CharacterClass.Warrior);

        // Act — hit the [Authorize(Roles=Tester)] endpoint without the Tester role.
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Helmet));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GrantItem_Unauthenticated_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(Guid.NewGuid()),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Helmet));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GrantItem_UnknownCharacter_Returns404()
    {
        // Arrange — a valid Tester targeting a character id that does not exist.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — handler loads the character first (404) before the owner check (403).
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(Guid.NewGuid()),
            new TestGrantItemRequestDto(ItemRarity.Common, ItemSlot.Helmet));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GrantItem_InvalidRarityEnum_Returns400()
    {
        // Arrange
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — Rarity = 999 is outside the defined enum range.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto((ItemRarity)999, ItemSlot.Helmet));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.NotEmpty(body.Errors);
    }

    [Fact]
    public async Task GrantItem_InvalidSlotEnum_Returns400()
    {
        // Arrange
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — Slot = 999 is outside the defined enum range.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(character.Id),
            new TestGrantItemRequestDto(ItemRarity.Common, (ItemSlot)999));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.NotEmpty(body.Errors);
    }
}
