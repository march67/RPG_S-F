namespace BackBase.API.IntegrationTests.Tester;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class SetTestLevelTests : IntegrationTestBase
{
    public SetTestLevelTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SetLevel_TesterWithCharacter_Returns200WithLevelAndXpAtTierStart()
    {
        // Arrange
        const int targetLevel = 42;
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(targetLevel));

        // Assert — 200, level set, Xp recalibrated to the start of the tier.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var character = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);
        Assert.Equal(targetLevel, character.Level);
        Assert.Equal(Character.ExperienceForLevel(targetLevel), character.Xp);
        // Xp sits exactly at the tier floor -> zero progress into the current level.
        Assert.Equal(0L, character.LevelProgression.XpIntoCurrentLevel);

        // Persistence — re-read the character.
        var reread = await testerClient.GetFromJsonAsync<CharacterResponseDto>(
            TestConstants.Urls.MyCharacter, JsonOptions);
        Assert.NotNull(reread);
        Assert.Equal(targetLevel, reread.Level);
        Assert.Equal(Character.ExperienceForLevel(targetLevel), reread.Xp);
    }

    [Fact]
    public async Task SetLevel_IncreaseThenDecrease_AppliesAbsoluteValueAndXpStaysConsistent()
    {
        // Arrange — fresh L1 character, set-absolute level (up then down).
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — climb to L50.
        var up = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(50));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        var leveledUp = await up.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(leveledUp);
        Assert.Equal(50, leveledUp.Level);
        Assert.Equal(Character.ExperienceForLevel(50), leveledUp.Xp);

        // Act — drop to L5.
        var down = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(5));

        // Assert — level descends and Xp realigns to the L5 floor.
        Assert.Equal(HttpStatusCode.OK, down.StatusCode);
        var leveledDown = await down.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(leveledDown);
        Assert.Equal(5, leveledDown.Level);
        Assert.Equal(Character.ExperienceForLevel(5), leveledDown.Xp);
        Assert.Equal(0L, leveledDown.LevelProgression.XpIntoCurrentLevel);
    }

    [Fact]
    public async Task SetLevel_BelowMinimum_Returns400()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — level 0 is below the inclusive range (1..100).
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(0));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task SetLevel_AboveMaximum_Returns400()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — level 101 is above the inclusive range (1..100).
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(101));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task SetLevel_TesterWithoutCharacter_Returns404()
    {
        // Arrange — Tester role but no character.
        var testerClient = await CreateTesterClientWithoutCharacterAsync();

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(10));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetLevel_AuthenticatedWithoutTesterRole_Returns403()
    {
        // Arrange — a plain Member owning a character.
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        await CreateCharacterAsync(memberClient, CharacterClass.Warrior);

        // Act
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(10));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SetLevel_Unauthenticated_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestSetLevel,
            new SetTestLevelRequestDto(10));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
