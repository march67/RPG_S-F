namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartSimulationCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class SimulationCombatTests : IntegrationTestBase
{
    // Seeded enemies (Infrastructure/Data/Configurations/EnemyConfiguration.cs HasData).
    private static readonly Guid SeededAttackerEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid SeededDefenderEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    public SimulationCombatTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_Simulation_AsAdmin_WithTwoValidEnemies_Returns200WithResult()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededAttackerEnemyId, SeededDefenderEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(SeededAttackerEnemyId, body.Attacker.Id);
        Assert.Equal(SeededDefenderEnemyId, body.Defender.Id);
        Assert.Equal(CombatantKind.Enemy, body.Attacker.Kind);
        Assert.Equal(CombatantKind.Enemy, body.Defender.Kind);
        Assert.Contains(body.Outcome, new[]
        {
            CombatOutcome.AttackerWins,
            CombatOutcome.DefenderWins,
            CombatOutcome.Timeout
        });
        Assert.True(body.Turns.Count > 0, "Expected at least one combat turn.");
    }

    [Fact]
    public async Task Post_Simulation_AsAdmin_WhenEitherIdMissingOrEmpty_Returns400()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act -- attacker id missing
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(Guid.Empty, SeededDefenderEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(StartSimulationCombatCommand.AttackerEnemyId)),
            $"Expected validation error key 'AttackerEnemyId' in response. Got: [{string.Join(", ", body.Errors.Keys)}]");
        var messages = body.Errors[nameof(StartSimulationCombatCommand.AttackerEnemyId)];
        Assert.Contains(CombatErrorMessages.AttackerEnemyIdRequired, messages);
    }

    [Fact]
    public async Task Post_Simulation_WhenNotAuthenticated_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededAttackerEnemyId, SeededDefenderEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_Simulation_AsRegularPlayer_Returns403()
    {
        // Arrange -- a plain member-level user
        var (_, _, memberAccessToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberAccessToken);

        // Act
        var response = await memberClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededAttackerEnemyId, SeededDefenderEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_Simulation_AsAdmin_WhenAttackerEnemyDoesNotExist_Returns404()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(Guid.NewGuid(), SeededDefenderEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.AttackerEnemyNotFound, body.Detail);
    }

    [Fact]
    public async Task Post_Simulation_AsAdmin_WhenDefenderEnemyDoesNotExist_Returns404()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededAttackerEnemyId, Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatErrorMessages.DefenderEnemyNotFound, body.Detail);
    }

    [Fact]
    public async Task Post_Simulation_AsAdmin_WhenSameEnemyTwice_Returns409()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededAttackerEnemyId, SeededAttackerEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CombatErrorMessages.CannotSimulateSameEnemy, body.Detail);
    }
}
