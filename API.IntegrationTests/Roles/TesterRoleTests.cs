namespace BackBase.API.IntegrationTests.Roles;

// The actual [Authorize(Roles="Tester")] gate test is deferred to land with the first real cheat endpoint.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class TesterRoleTests : IntegrationTestBase
{
    public TesterRoleTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Seeding_OnBoot_TesterRoleExists()
    {
        // Arrange — role seeding runs in Program.cs at startup, seeding every AppRoles.All entry.
        using var scope = Factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Act
        var exists = await roleManager.RoleExistsAsync(AppRoles.Tester);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task AssignRole_AdminAdditivelyGrantedTester_TokenCarriesBothRoleClaims()
    {
        // Arrange — create a base Admin user (CreateUserWithRoleAsync sets the ladder role),
        // then ADDITIVELY grant Tester via AssignRoleAsync (NOT ReplaceRoleAsync, which would wipe Admin).
        var (userId, email, _, _) = await CreateUserWithRoleAsync(AppRoles.Admin);

        using (var scope = Factory.Services.CreateScope())
        {
            var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();
            await identityService.AssignRoleAsync(userId, AppRoles.Tester);
        }

        // Act — log in fresh so the issued token reflects both roles.
        var login = await LoginUserAsync(email, TestConstants.ValidPassword);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        var roleClaims = token.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        // Assert
        Assert.Contains(AppRoles.Admin, roleClaims);
        Assert.Contains(AppRoles.Tester, roleClaims);
    }

    [Fact]
    public async Task LadderIsolation_TesterOnlyUser_TreatedAsMember_Returns403OnAdminGatedEndpoint()
    {
        // Arrange — a user holding ONLY Tester. Tester is off-ladder, so the user stays Member-level.
        var (userId, email, _, _) = await RegisterAndLoginUserAsync();

        using (var scope = Factory.Services.CreateScope())
        {
            var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();
            // Replace the default Member role with Tester only, so no ladder role is present.
            await identityService.ReplaceRoleAsync(userId, AppRoles.Tester);
        }

        var login = await LoginUserAsync(email, TestConstants.ValidPassword);
        var testerClient = CreateAuthenticatedClient(login.AccessToken);

        // Act — hit the existing [MinimumRole(Admin)]-gated endpoint from RoleController.
        var response = await testerClient.GetAsync(TestConstants.Urls.UserRole(Guid.NewGuid()));

        // Assert — Tester confers no ladder level, so MinimumRole(Admin) denies access.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
