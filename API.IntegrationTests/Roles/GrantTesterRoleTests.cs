namespace BackBase.API.IntegrationTests.Roles;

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
public sealed class GrantTesterRoleTests : IntegrationTestBase
{
    private const int ValidLevel = 10;
    private const QuestRank ValidRank = QuestRank.C;

    public GrantTesterRoleTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GrantTester_SuperAdminGrantsToMember_Returns204AndTargetGainsTesterAccess()
    {
        // Arrange — a SuperAdmin and a plain Member target.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        var (targetUserId, targetEmail, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var response = await superAdminClient.PutAsync(
            TestConstants.Urls.UserTesterRole(targetUserId),
            content: null);

        // Assert — idempotent additive grant returns 204.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Prove the grant took effect: target re-logs in (fresh JWT carries the Tester role),
        // owns a character, and can now reach a [TesterAccess] endpoint (200).
        var targetLogin = await LoginUserAsync(targetEmail, TestConstants.ValidPassword);
        var targetClient = CreateAuthenticatedClient(targetLogin.AccessToken);
        await CreateCharacterAsync(targetClient, CharacterClass.Warrior);

        var testerResponse = await targetClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        Assert.Equal(HttpStatusCode.OK, testerResponse.StatusCode);
    }

    [Fact]
    public async Task GrantTester_SuperAdminGrantsToAlreadyTester_Returns204Idempotent()
    {
        // Arrange — a SuperAdmin and a target who is already a Tester.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        var (targetUserId, _, _, _) = await CreateUserWithRoleAsync(AppRoles.Tester);

        // Act — granting an existing Tester role again must be a no-op success.
        var response = await superAdminClient.PutAsync(
            TestConstants.Urls.UserTesterRole(targetUserId),
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GrantTester_SuperAdminGrantsToNonExistentUser_Returns404()
    {
        // Arrange
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act
        var response = await superAdminClient.PutAsync(
            TestConstants.Urls.UserTesterRole(Guid.NewGuid()),
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(AuthErrorMessages.UserNotFound, body.Detail);
    }

    [Fact]
    public async Task GrantTester_SuperAdminGrantsToSelf_Returns403()
    {
        // Arrange
        var (superAdminUserId, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act — caller == target.
        var response = await superAdminClient.PutAsync(
            TestConstants.Urls.UserTesterRole(superAdminUserId),
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(AuthErrorMessages.CannotChangeOwnRole, body.Detail);
    }

    [Fact]
    public async Task GrantTester_AdminCaller_Returns403()
    {
        // Arrange — an Admin (below the required SuperAdmin) and a target.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var response = await adminClient.PutAsync(
            TestConstants.Urls.UserTesterRole(targetUserId),
            content: null);

        // Assert — blocked by [MinimumRole(SuperAdmin)].
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GrantTester_Anonymous_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.PutAsync(
            TestConstants.Urls.UserTesterRole(Guid.NewGuid()),
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
