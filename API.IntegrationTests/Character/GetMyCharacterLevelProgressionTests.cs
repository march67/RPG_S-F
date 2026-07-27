namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Covers the LevelProgression contract exposed on GET /api/characters/me (Issue #817).
// XpIntoCurrentLevel = Xp - ExperienceForLevel(Level); XpForNextLevel = ExperienceForLevel(Level+1)
// - ExperienceForLevel(Level) and is 0 at MaxLevel; IsMaxLevel = Level >= MaxLevel.
// All levels/XP are parked via deterministic SQL writes -- no reliance on random data.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetMyCharacterLevelProgressionTests : IntegrationTestBase
{
    private const int IntermediateLevel = 10;
    private const long IntermediateXpIntoLevel = 750L;

    public GetMyCharacterLevelProgressionTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyCharacter_FreshLevel1Character_ReturnsLevelProgressionBaseline()
    {
        // Arrange -- a brand new character is Level 1 with 0 stored XP.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(1, body.Level);
        Assert.Equal(0L, body.Xp);

        Assert.NotNull(body.LevelProgression);
        // ExperienceForLevel(1) = 0 -> XpIntoCurrentLevel = 0 - 0 = 0.
        Assert.Equal(0L, body.LevelProgression.XpIntoCurrentLevel);
        // ExperienceForLevel(2) - ExperienceForLevel(1) = 200 - 0 = 200.
        Assert.Equal(200L, body.LevelProgression.XpForNextLevel);
        Assert.False(body.LevelProgression.IsMaxLevel);
        Assert.Equal(Character.ExperienceForLevel(2) - Character.ExperienceForLevel(1), body.LevelProgression.XpForNextLevel);
    }

    [Fact]
    public async Task GetMyCharacter_IntermediateLevel_ReturnsXpIntoLevelAndNextLevelSize()
    {
        // Arrange -- park the character at a known intermediate level with a precise XP offset into it.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var levelFloor = Character.ExperienceForLevel(IntermediateLevel);
        var storedXp = levelFloor + IntermediateXpIntoLevel;
        await SetStoredLevelAndXpAsync(character.Id, IntermediateLevel, storedXp);

        var expectedXpForNextLevel =
            Character.ExperienceForLevel(IntermediateLevel + 1) - Character.ExperienceForLevel(IntermediateLevel);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(IntermediateLevel, body.Level);
        Assert.Equal(storedXp, body.Xp);

        Assert.NotNull(body.LevelProgression);
        // XpIntoCurrentLevel = Xp - ExperienceForLevel(Level).
        Assert.Equal(body.Xp - levelFloor, body.LevelProgression.XpIntoCurrentLevel);
        Assert.Equal(IntermediateXpIntoLevel, body.LevelProgression.XpIntoCurrentLevel);
        // XpForNextLevel = size of the current level band (ExperienceForLevel(11) - ExperienceForLevel(10) = 2000).
        Assert.Equal(expectedXpForNextLevel, body.LevelProgression.XpForNextLevel);
        Assert.Equal(2000L, body.LevelProgression.XpForNextLevel);
        Assert.False(body.LevelProgression.IsMaxLevel);
        // Invariant: 0 <= XpIntoCurrentLevel < XpForNextLevel.
        Assert.True(body.LevelProgression.XpIntoCurrentLevel >= 0);
        Assert.True(body.LevelProgression.XpIntoCurrentLevel < body.LevelProgression.XpForNextLevel);
    }

    [Fact]
    public async Task GetMyCharacter_MaxLevel_ReportsIsMaxLevelTrueAndZeroXpForNextLevel()
    {
        // Arrange -- park the character at MaxLevel (100) with XP at the max-level floor. This is forced
        // deterministically via SQL; at the cap there is no next band, so XpForNextLevel must be 0 (no
        // division-by-zero trap for any consumer).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var maxLevelFloor = Character.ExperienceForLevel(CharacterConstants.MaxLevel);
        await SetStoredLevelAndXpAsync(character.Id, CharacterConstants.MaxLevel, maxLevelFloor);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterConstants.MaxLevel, body.Level);

        Assert.NotNull(body.LevelProgression);
        Assert.True(body.LevelProgression.IsMaxLevel);
        Assert.Equal(0L, body.LevelProgression.XpForNextLevel);
        // At the floor of the max level, XpIntoCurrentLevel = Xp - ExperienceForLevel(MaxLevel) = 0.
        Assert.Equal(0L, body.LevelProgression.XpIntoCurrentLevel);
    }

    private async Task SetStoredLevelAndXpAsync(Guid characterId, int level, long xp)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"Xp\" = {1} WHERE \"Id\" = {2}",
            level, xp, characterId);
    }
}
