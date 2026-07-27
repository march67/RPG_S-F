namespace BackBase.API.IntegrationTests.Tester;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class SetTestGoldTests : IntegrationTestBase
{
    public SetTestGoldTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SetGold_TesterWithCharacter_Returns200WithUpdatedGoldAndPersists()
    {
        // Arrange — a Tester with their own character (self-only, loaded by JWT userId).
        const long targetGold = 123_456L;
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(targetGold));

        // Assert — 200 with the absolute value echoed back.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var character = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);
        Assert.Equal(targetGold, character.Gold);

        // Persistence — re-read the character through GET /api/characters/me.
        var reread = await testerClient.GetFromJsonAsync<CharacterResponseDto>(
            TestConstants.Urls.MyCharacter, JsonOptions);
        Assert.NotNull(reread);
        Assert.Equal(targetGold, reread.Gold);
    }

    [Fact]
    public async Task SetGold_Zero_Returns200WithZeroGold()
    {
        // Arrange — set-absolute allows zero.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(0L));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var character = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(character);
        Assert.Equal(0L, character.Gold);
    }

    [Fact]
    public async Task SetGold_IncreaseThenDecrease_AppliesAbsoluteValue()
    {
        // Arrange — set-absolute semantics: gold can go up AND down.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — first set high.
        var increase = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(9_999L));
        Assert.Equal(HttpStatusCode.OK, increase.StatusCode);
        var increased = await increase.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(increased);
        Assert.Equal(9_999L, increased.Gold);

        // Act — then set low.
        var decrease = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(10L));

        // Assert — the second value fully replaces the first.
        Assert.Equal(HttpStatusCode.OK, decrease.StatusCode);
        var decreased = await decrease.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(decreased);
        Assert.Equal(10L, decreased.Gold);
    }

    [Fact]
    public async Task SetGold_NegativeValue_Returns400()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — gold must be >= 0.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(-1L));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task SetGold_TesterWithoutCharacter_Returns404()
    {
        // Arrange — Tester role but no character; handler loads by userId and fails.
        var testerClient = await CreateTesterClientWithoutCharacterAsync();

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(100L));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetGold_AuthenticatedWithoutTesterRole_Returns403()
    {
        // Arrange — a plain Member (no Tester role) owning a character.
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        await CreateCharacterAsync(memberClient, CharacterClass.Warrior);

        // Act — hit the [Authorize(Roles=Tester)] endpoint without the Tester role.
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(100L));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SetGold_Unauthenticated_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestSetGold,
            new SetTestGoldRequestDto(100L));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
