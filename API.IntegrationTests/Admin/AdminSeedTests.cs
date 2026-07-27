namespace BackBase.API.IntegrationTests.Admin;

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class AdminSeedTests : IntegrationTestBase
{
    public AdminSeedTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SeedAdmin_OnBoot_CreatesAdminUserWithConfirmedEmailAndAdminRole()
    {
        // Arrange — the factory boots with AdminSeed config, seeding runs in Program.cs at startup.
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Act
        var admin = await userManager.FindByEmailAsync(CustomWebApplicationFactory.TestAdminEmail);

        // Assert
        Assert.NotNull(admin);
        Assert.Equal(CustomWebApplicationFactory.TestAdminEmail, admin.Email);
        Assert.True(admin.EmailConfirmed);

        var isAdmin = await userManager.IsInRoleAsync(admin, AppRoles.Admin);
        Assert.True(isAdmin);
    }

    [Fact]
    public async Task SeedAdmin_CalledAgain_IsNoOpAndDoesNotDuplicateOrOverwrite()
    {
        // Arrange — capture the seeded admin's stable identity before re-seeding.
        Guid adminIdBeforeReseed;
        using (var scope = Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var existing = await userManager.FindByEmailAsync(CustomWebApplicationFactory.TestAdminEmail);
            Assert.NotNull(existing);
            adminIdBeforeReseed = existing.Id;
        }

        // Act — re-run the seeding routine; an admin already exists so it must be a no-op.
        await Factory.Services.SeedAdminAsync();

        // Assert — still exactly one user with the seed email, same identity, still Admin.
        using (var scope = Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var matching = userManager.Users
                .Where(u => u.Email == CustomWebApplicationFactory.TestAdminEmail)
                .ToList();

            Assert.Single(matching);
            Assert.Equal(adminIdBeforeReseed, matching[0].Id);

            var isAdmin = await userManager.IsInRoleAsync(matching[0], AppRoles.Admin);
            Assert.True(isAdmin);
        }

        // Assert — the password was NOT overwritten; the original credentials still log in.
        var loginRequest = new LoginRequestDto(
            CustomWebApplicationFactory.TestAdminEmail,
            CustomWebApplicationFactory.TestAdminPassword);
        var loginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, loginRequest);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task SeededAdmin_CanLogin_AndReceivesTokenWithAdminRole()
    {
        // Arrange
        var loginRequest = new LoginRequestDto(
            CustomWebApplicationFactory.TestAdminEmail,
            CustomWebApplicationFactory.TestAdminPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, loginRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));

        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
        var roleClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role);

        Assert.NotNull(roleClaim);
        Assert.Equal(AppRoles.Admin, roleClaim.Value);
    }
}
