namespace BackBase.API.IntegrationTests.Admin;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class DeletePlayerTests : IntegrationTestBase
{
    public DeletePlayerTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    private static string DeletePlayerUrl(Guid userId) => $"/api/admin/players/{userId}";

    [Fact]
    public async Task DeletePlayer_SuperAdminDeletesMemberWithCharacter_Returns204AndCascadeDeletesUserAndCharacter()
    {
        // Arrange — SuperAdmin caller, plus a Member who owns a character.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        var (targetUserId, _, targetToken, _) = await RegisterAndLoginUserAsync();
        var targetClient = CreateAuthenticatedClient(targetToken);
        var character = await CreateCharacterAsync(targetClient, CharacterClass.Warrior);

        // Sanity — both rows exist before the delete.
        Assert.True(await UserExistsAsync(targetUserId));
        Assert.True(await CharacterExistsAsync(character.Id));

        // Act
        var response = await superAdminClient.DeleteAsync(DeletePlayerUrl(targetUserId));

        // Assert — 204 and BOTH the account and its character are gone (cascade).
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await UserExistsAsync(targetUserId));
        Assert.False(await CharacterExistsAsync(character.Id));
    }

    [Fact]
    public async Task DeletePlayer_NoToken_Returns401()
    {
        // Act
        var response = await Client.DeleteAsync(DeletePlayerUrl(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeletePlayer_NonAdminMember_Returns403()
    {
        // Arrange
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var response = await memberClient.DeleteAsync(DeletePlayerUrl(targetUserId));

        // Assert — blocked by the [MinimumRole(Admin)] policy.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeletePlayer_AdminDeletesSelf_Returns403AndKeepsAccount()
    {
        // Arrange
        var (adminUserId, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        // Act
        var response = await adminClient.DeleteAsync(DeletePlayerUrl(adminUserId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Contains("own account", problem.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.True(await UserExistsAsync(adminUserId));
    }

    [Fact]
    public async Task DeletePlayer_AdminDeletesAnotherAdmin_Returns403()
    {
        // Arrange — caller and target are both Admin (equal rank).
        var (_, _, callerToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var callerClient = CreateAuthenticatedClient(callerToken);
        var (targetAdminUserId, _, _, _) = await CreateUserWithRoleAsync(AppRoles.Admin);

        // Act
        var response = await callerClient.DeleteAsync(DeletePlayerUrl(targetAdminUserId));

        // Assert — caller level <= target level is forbidden, target survives.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await UserExistsAsync(targetAdminUserId));
    }

    [Fact]
    public async Task DeletePlayer_AdminDeletesSuperAdmin_Returns403()
    {
        // Arrange — Admin caller targets a higher-ranked SuperAdmin.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);
        var (superAdminUserId, _, _, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);

        // Act
        var response = await adminClient.DeleteAsync(DeletePlayerUrl(superAdminUserId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await UserExistsAsync(superAdminUserId));
    }

    [Fact]
    public async Task DeletePlayer_SuperAdminTarget_AlwaysForbiddenByHierarchy_Returns403()
    {
        // A SuperAdmin target can never be deleted: the strict hierarchy check
        // (if callerLevel <= targetLevel throw Forbidden) blocks every caller, since
        // no role ranks strictly above SuperAdmin — not even another SuperAdmin (equal rank).
        // This test pins that observable invariant: a SuperAdmin target cannot be deleted.

        // Two SuperAdmins in the system; one targets the other (equal rank).
        var (callerUserId, _, callerToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var callerClient = CreateAuthenticatedClient(callerToken);

        var (targetUserId, _, _, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);

        // Act
        var response = await callerClient.DeleteAsync(DeletePlayerUrl(targetUserId));

        // Assert — forbidden, and the (effectively final) SuperAdmin survives.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await UserExistsAsync(targetUserId));
        Assert.True(await UserExistsAsync(callerUserId));
    }

    [Fact]
    public async Task DeletePlayer_NonExistentUser_Returns404()
    {
        // Arrange
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act — valid guid, no such user.
        var response = await superAdminClient.DeleteAsync(DeletePlayerUrl(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Contains("not found", problem.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeletePlayer_MalformedGuid_Returns404FromRouteConstraint()
    {
        // Arrange — the route uses {userId:guid}; a non-guid segment fails route matching,
        // so 400-from-validator is NOT reachable via this route. Documented behavior: 404.
        var (_, _, superAdminToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminToken);

        // Act
        var response = await superAdminClient.DeleteAsync("/api/admin/players/not-a-guid");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<bool> UserExistsAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Users.AsNoTracking().AnyAsync(u => u.Id == userId);
    }

    private async Task<bool> CharacterExistsAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Characters.AsNoTracking().AnyAsync(c => c.Id == characterId);
    }
}
