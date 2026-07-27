namespace BackBase.API.IntegrationTests.Quest;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Authentication;
using BackBase.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class QuestSlotPersistenceTests : IntegrationTestBase
{
    public QuestSlotPersistenceTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateCharacter_PersistsExactlySixQuestSlots()
    {
        // Arrange -- a fresh user creates a character via the real endpoint/handler.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Slots"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act -- read the persisted quests back through the repository in a fresh scope.
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var persisted = await repository.GetByIdWithQuestsAsync(created.Id, CancellationToken.None);

        // Assert
        Assert.NotNull(persisted);
        Assert.Equal(QuestSlotConstants.SlotCount, persisted.Quests.Count);
    }

    [Fact]
    public async Task GetByIdWithQuestsAsync_LoadsQuestsWithNonNullEnemySnapshot()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Enem"), CharacterClass.Ranger));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var persisted = await repository.GetByIdWithQuestsAsync(created.Id, CancellationToken.None);

        // Assert -- every quest carries an owned, non-null enemy snapshot with a name and valid level.
        Assert.NotNull(persisted);
        Assert.Equal(QuestSlotConstants.SlotCount, persisted.Quests.Count);
        Assert.All(persisted.Quests, quest =>
        {
            Assert.NotNull(quest.Enemy);
            Assert.False(string.IsNullOrWhiteSpace(quest.Enemy.Name));
            Assert.True(quest.Enemy.Level >= 1);
            Assert.Equal(created.Id, quest.CharacterId);
        });
    }

    [Fact]
    public async Task GetByIdWithQuestsAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        var unknownId = Guid.NewGuid();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var result = await repository.GetByIdWithQuestsAsync(unknownId, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CascadeDelete_RemovesQuests_WhenCharacterDeleted()
    {
        // Arrange -- create a user + character (which seeds 6 quests).
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Casc"), CharacterClass.Mage));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Sanity -- the quests exist before deletion.
        using (var preScope = Factory.Services.CreateScope())
        {
            var preDbContext = preScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var preCount = await preDbContext.Quests.AsNoTracking()
                .CountAsync(q => q.CharacterId == created.Id, CancellationToken.None);
            Assert.Equal(QuestSlotConstants.SlotCount, preCount);
        }

        // Act -- delete the owning character row directly (FK cascade should remove its quests).
        using (var deleteScope = Factory.Services.CreateScope())
        {
            var dbContext = deleteScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var character = await dbContext.Characters.FirstAsync(c => c.Id == created.Id);
            dbContext.Characters.Remove(character);
            await dbContext.SaveChangesAsync();
        }

        // Assert -- no quests remain for the deleted character.
        using var verifyScope = Factory.Services.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var remaining = await verifyDbContext.Quests.AsNoTracking()
            .AnyAsync(q => q.CharacterId == created.Id, CancellationToken.None);

        Assert.False(remaining);
    }

    [Fact]
    public async Task CascadeDelete_RemovesQuests_WhenUserDeleted()
    {
        // Arrange -- user + character (6 quests) ; deleting the user cascades to character then quests.
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("UCasc"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        using (var deleteScope = Factory.Services.CreateScope())
        {
            var userManager = deleteScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            var deleteResult = await userManager.DeleteAsync(user);
            Assert.True(deleteResult.Succeeded);
        }

        // Assert
        using var verifyScope = Factory.Services.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var remaining = await verifyDbContext.Quests.AsNoTracking()
            .AnyAsync(q => q.CharacterId == created.Id, CancellationToken.None);

        Assert.False(remaining);
    }

    // Name max length = 16. Short prefix + 8 hex chars keeps total <= 16.
    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
