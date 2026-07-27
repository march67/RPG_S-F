namespace BackBase.API.IntegrationTests.Tester;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartTestGeneratedEnemyCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class TesterAccessTests : IntegrationTestBase
{
    private const int ValidLevel = 10;
    private const QuestRank ValidRank = QuestRank.C;

    public TesterAccessTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task TesterEndpoint_SuperAdminWithoutTesterRole_AccessGrantedReturns200()
    {
        // Arrange — a SuperAdmin (ladder top) with NO explicit Tester role, owning a character.
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(superAdminClient, CharacterClass.Warrior);

        // Act
        var response = await superAdminClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert — access granted by [TesterAccess] via SuperAdmin ladder, business path runs (200).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.Turns.Count > 0);
    }

    [Fact]
    public async Task TesterEndpoint_TesterRole_AccessGrantedReturns200()
    {
        // Arrange — a Tester owning a character.
        var (testerClient, _) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.Turns.Count > 0);
    }

    [Fact]
    public async Task TesterEndpoint_AdminWithoutTesterRole_Returns403()
    {
        // Arrange — an Admin (below SuperAdmin) with no Tester role.
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert — denied at authorization, before the handler.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TesterEndpoint_Member_Returns403()
    {
        // Arrange — a plain Member.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TesterEndpoint_Anonymous_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
