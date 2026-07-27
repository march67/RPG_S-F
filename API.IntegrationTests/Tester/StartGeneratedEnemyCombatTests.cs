namespace BackBase.API.IntegrationTests.Tester;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartTestGeneratedEnemyCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class StartGeneratedEnemyCombatTests : IntegrationTestBase
{
    private const int ValidLevel = 10;
    private const QuestRank ValidRank = QuestRank.C;

    public StartGeneratedEnemyCombatTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_TesterWithCharacter_Returns200WithWellFormedCombat()
    {
        // Arrange — a Tester owning a character (self-only endpoint).
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert — 200 with a well-formed CombatResponseDto. We assert on the DETERMINISTIC
        // shape only (status, fields, turns present), NOT on who wins (RNG-driven).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);

        Assert.Contains(body.Outcome, new[]
        {
            CombatOutcome.AttackerWins,
            CombatOutcome.DefenderWins,
            CombatOutcome.Timeout
        });

        // Attacker is the caller's character.
        Assert.NotNull(body.Attacker);
        Assert.Equal(character.Id, body.Attacker.Id);
        Assert.Equal(CombatantKind.Character, body.Attacker.Kind);
        Assert.Equal(character.Name, body.Attacker.Name);
        Assert.Equal(character.Level, body.Attacker.Level);

        // Defender is the on-the-fly generated enemy.
        Assert.NotNull(body.Defender);
        Assert.Equal(CombatantKind.Enemy, body.Defender.Kind);
        Assert.Equal(ValidLevel, body.Defender.Level);
        Assert.True(body.Defender.MaxHp > 0, "Generated enemy must have positive HP.");
        Assert.True(body.Defender.DamageMax >= body.Defender.DamageMin, "Enemy damage range must be valid.");

        // Combat actually ran.
        Assert.True(body.Turns.Count > 0, "Expected at least one combat turn.");
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_DoesNotMutateCharacterState()
    {
        // Arrange — capture the character's full state BEFORE the combat.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        var beforeResponse = await testerClient.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, beforeResponse.StatusCode);
        var before = await beforeResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(before);

        // Act — run the combat. This must NOT persist or mutate the character.
        var combatResponse = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));
        Assert.Equal(HttpStatusCode.OK, combatResponse.StatusCode);

        // Assert — reload the character and verify it is byte-for-byte unchanged.
        var afterResponse = await testerClient.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, afterResponse.StatusCode);
        var after = await afterResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(after);

        Assert.Equal(before.Id, after.Id);
        Assert.Equal(before.Level, after.Level);
        Assert.Equal(before.Xp, after.Xp);
        Assert.Equal(before.Gold, after.Gold);
        Assert.Equal(before.Strength, after.Strength);
        Assert.Equal(before.Agility, after.Agility);
        Assert.Equal(before.Intelligence, after.Intelligence);
        Assert.Equal(before.Hp, after.Hp);
        // Energy must be untouched: combat-vs-generated-enemy does not spend energy.
        Assert.Equal(before.Energy.Current, after.Energy.Current);
        Assert.Equal(before.LevelProgression.XpIntoCurrentLevel, after.LevelProgression.XpIntoCurrentLevel);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_InvalidRankEnum_Returns400WithRankError()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — Rank = 999 is outside the defined QuestRank enum range.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto((QuestRank)999, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartTestGeneratedEnemyCombatCommand.Rank)),
            $"Expected validation error key 'Rank'. Got: [{string.Join(", ", body.Errors.Keys)}]");
        Assert.Contains(QuestErrorMessages.InvalidRank, body.Errors[nameof(StartTestGeneratedEnemyCombatCommand.Rank)]);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_LevelBelowMinimum_Returns400WithLevelError()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — level 0 is below the inclusive [1, MaxLevel] range.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, 0));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartTestGeneratedEnemyCombatCommand.Level)),
            $"Expected validation error key 'Level'. Got: [{string.Join(", ", body.Errors.Keys)}]");
        Assert.Contains(QuestErrorMessages.LevelOutOfRange, body.Errors[nameof(StartTestGeneratedEnemyCombatCommand.Level)]);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_LevelAboveMaximum_Returns400WithLevelError()
    {
        // Arrange
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act — level above MaxLevel is out of the inclusive range.
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, CharacterConstants.MaxLevel + 1));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartTestGeneratedEnemyCombatCommand.Level)),
            $"Expected validation error key 'Level'. Got: [{string.Join(", ", body.Errors.Keys)}]");
        Assert.Contains(QuestErrorMessages.LevelOutOfRange, body.Errors[nameof(StartTestGeneratedEnemyCombatCommand.Level)]);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_Unauthenticated_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_AuthenticatedUserWithoutTesterRole_Returns403()
    {
        // Arrange — a plain Member (no Tester role) owning a character.
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        await CreateCharacterAsync(memberClient, CharacterClass.Warrior);

        // Act — hit the [Authorize(Roles=Tester)] endpoint without the Tester role.
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StartGeneratedEnemyCombat_TesterWithoutCharacter_Returns404()
    {
        // Arrange — a Tester who has NOT created a character.
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.Tester);
        var testerClient = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.CharacterNotFound, body.Detail);
    }
}
