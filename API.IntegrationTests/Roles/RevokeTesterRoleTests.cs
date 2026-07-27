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
public sealed class RevokeTesterRoleTests : IntegrationTestBase
{
    private const int ValidLevel = 10;
    private const QuestRank ValidRank = QuestRank.C;

    public RevokeTesterRoleTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task RevokeTester_SuperAdminRevokesTester_Returns204AndTargetLosesTesterAccess()
    {
        // Arrange — a SuperAdmin and a non-ladder Tester target.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        var (targetUserId, targetEmail, targetToken, _) = await CreateUserWithRoleAsync(AppRoles.Tester);

        // Sanity: the target currently has Tester access.
        var targetClient = CreateAuthenticatedClient(targetToken);
        await CreateCharacterAsync(targetClient, CharacterClass.Warrior);
        var beforeResponse = await targetClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));
        Assert.Equal(HttpStatusCode.OK, beforeResponse.StatusCode);

        // Act
        var response = await superAdminClient.DeleteAsync(TestConstants.Urls.UserTesterRole(targetUserId));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Prove revocation: target re-logs in (fresh JWT, no Tester role) and is now denied (403).
        var targetLogin = await LoginUserAsync(targetEmail, TestConstants.ValidPassword);
        var revokedClient = CreateAuthenticatedClient(targetLogin.AccessToken);
        var afterResponse = await revokedClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(ValidRank, ValidLevel));

        Assert.Equal(HttpStatusCode.Forbidden, afterResponse.StatusCode);
    }

    [Fact]
    public async Task RevokeTester_SuperAdminRevokesNonTester_Returns204Idempotent()
    {
        // Arrange — a SuperAdmin and a plain Member (no Tester role) target.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act — revoking a role the target does not have must be a no-op success.
        var response = await superAdminClient.DeleteAsync(TestConstants.Urls.UserTesterRole(targetUserId));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task RevokeTester_SuperAdminRevokesNonExistentUser_Returns404()
    {
        // Arrange
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act
        var response = await superAdminClient.DeleteAsync(TestConstants.Urls.UserTesterRole(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(AuthErrorMessages.UserNotFound, body.Detail);
    }

    [Fact]
    public async Task RevokeTester_SuperAdminRevokesSelf_Returns403()
    {
        // Arrange
        var (superAdminUserId, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act — caller == target.
        var response = await superAdminClient.DeleteAsync(TestConstants.Urls.UserTesterRole(superAdminUserId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(AuthErrorMessages.CannotChangeOwnRole, body.Detail);
    }

    [Fact]
    public async Task RevokeTester_AdminCaller_Returns403()
    {
        // Arrange — an Admin (below the required SuperAdmin) and a Tester target.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (targetUserId, _, _, _) = await CreateUserWithRoleAsync(AppRoles.Tester);

        // Act
        var response = await adminClient.DeleteAsync(TestConstants.Urls.UserTesterRole(targetUserId));

        // Assert — blocked by [MinimumRole(SuperAdmin)].
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RevokeTester_Anonymous_Returns401()
    {
        // Act — no Authorization header.
        var response = await Client.DeleteAsync(TestConstants.Urls.UserTesterRole(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
