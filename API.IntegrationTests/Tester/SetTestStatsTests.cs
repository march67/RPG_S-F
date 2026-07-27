namespace BackBase.API.IntegrationTests.Tester;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class SetTestStatsTests : IntegrationTestBase
{
    private const CharacterClass TestClass = CharacterClass.Warrior;

    [Fact]
    public async Task SetStats_TesterWithCharacter_Returns200WithResolvedAttributesAndPersists()
    {
        // Arrange — attribute LEVELS sent; resolved attribute = BaseAttribute + (level - 1).
        const int strengthLevel = 30;
        const int agilityLevel = 20;
        const int intelligenceLevel = 15;
        const int critChanceLevel = 12;

        var profile = CharacterClassDefinitions.Profiles[TestClass];
        var expectedStrength = profile.BaseStrength + (strengthLevel - 1);
        var expectedAgility = profile.BaseAgility + (agilityLevel - 1);
        var expectedIntelligence = profile.BaseIntelligence + (intelligenceLevel - 1);

        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(TestClass);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(strengthLevel, agilityLevel, intelligenceLevel, critChanceLevel));

        // Assert — 200 with the resolved attributes reflecting the new levels.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var character = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);
        Assert.Equal(expectedStrength, character.Strength);
        Assert.Equal(expectedAgility, character.Agility);
        Assert.Equal(expectedIntelligence, character.Intelligence);

        // Persistence — re-read the character.
        var reread = await testerClient.GetFromJsonAsync<CharacterResponseDto>(
            TestConstants.Urls.MyCharacter, JsonOptions);
        Assert.NotNull(reread);
        Assert.Equal(expectedStrength, reread.Strength);
        Assert.Equal(expectedAgility, reread.Agility);
        Assert.Equal(expectedIntelligence, reread.Intelligence);
    }

    [Fact]
    public async Task SetStats_StrengthBelowMinimum_Returns400()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(TestClass);

        // Act — strength level must be >= 1.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(0, 5, 5, 5));

        // Assert
        await AssertValidationBadRequestAsync(response);
    }

    [Fact]
    public async Task SetStats_AgilityBelowMinimum_Returns400()
    {
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(TestClass);

        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 0, 5, 5));

        await AssertValidationBadRequestAsync(response);
    }

    [Fact]
    public async Task SetStats_IntelligenceBelowMinimum_Returns400()
    {
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(TestClass);

        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 5, 0, 5));

        await AssertValidationBadRequestAsync(response);
    }

    [Fact]
    public async Task SetStats_CritChanceBelowMinimum_Returns400()
    {
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(TestClass);

        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 5, 5, 0));

        await AssertValidationBadRequestAsync(response);
    }

    [Fact]
    public async Task SetStats_TesterWithoutCharacter_Returns404()
    {
        // Arrange — Tester role but no character.
        var testerClient = await CreateTesterClientWithoutCharacterAsync();

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 5, 5, 5));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetStats_AuthenticatedWithoutTesterRole_Returns403()
    {
        // Arrange — a plain Member owning a character.
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        await CreateCharacterAsync(memberClient, TestClass);

        // Act
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 5, 5, 5));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SetStats_Unauthenticated_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestSetStats,
            new SetTestStatsRequestDto(5, 5, 5, 5));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public SetTestStatsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    private async Task AssertValidationBadRequestAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }
}
