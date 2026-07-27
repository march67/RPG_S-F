namespace BackBase.API.IntegrationTests.Roles;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class RoleTests : IntegrationTestBase
{
    public RoleTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ChangeRole_SuperAdminPromotesToAdmin_Succeeds()
    {
        // Arrange
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var adminClient = CreateAuthenticatedClient(superAdminAccessToken);

        // Act
        var response = await adminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(targetUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Verify role changed
        var roleResponse = await adminClient.GetAsync(TestConstants.Urls.UserRole(targetUserId));
        var roleBody = await roleResponse.Content.ReadFromJsonAsync<UserRoleResponseDto>(JsonOptions);
        Assert.NotNull(roleBody);
        Assert.Equal(AppRoles.Admin, roleBody.Role);
    }

    [Fact]
    public async Task ChangeRole_AdminPromotesToModerator_Succeeds()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // First, make a separate admin (promoted by superadmin)
        var (adminUserId, adminUserEmail, _, _) = await RegisterAndLoginUserAsync();
        var superAdminClient = CreateAuthenticatedClient(adminAccessToken);
        await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(adminUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Login the admin user to get a token with the Admin role
        var adminUserLogin = await LoginUserAsync(adminUserEmail, TestConstants.ValidPassword);
        var adminClient = CreateAuthenticatedClient(adminUserLogin.AccessToken);

        // Act - Admin promotes member to Moderator
        var response = await adminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(targetUserId),
            new ChangeUserRoleRequestDto(AppRoles.Moderator));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Verify with superadmin
        var roleResponse = await superAdminClient.GetAsync(TestConstants.Urls.UserRole(targetUserId));
        var roleBody = await roleResponse.Content.ReadFromJsonAsync<UserRoleResponseDto>(JsonOptions);
        Assert.NotNull(roleBody);
        Assert.Equal(AppRoles.Moderator, roleBody.Role);
    }

    [Fact]
    public async Task ChangeRole_AdminCannotPromoteToAdmin_Returns403()
    {
        // Arrange — create a SuperAdmin and use them to promote another user to Admin
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        var (adminUserId, adminEmail, _, _) = await RegisterAndLoginUserAsync();
        await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(adminUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));
        var adminLogin = await LoginUserAsync(adminEmail, TestConstants.ValidPassword);
        var adminClient = CreateAuthenticatedClient(adminLogin.AccessToken);

        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act — Admin tries to promote member to Admin (same level)
        var response = await adminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(targetUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Insufficient", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangeRole_MemberCannotChangeRoles_Returns403()
    {
        // Arrange
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var (_, _, memberAccessToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberAccessToken);

        // Act
        var response = await memberClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(targetUserId),
            new ChangeUserRoleRequestDto(AppRoles.Moderator));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_CannotChangeOwnRole_Returns403()
    {
        // Arrange
        var (superAdminUserId, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        // Act — SuperAdmin tries to change their own role
        var response = await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(superAdminUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("own role", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetUserRole_AdminGetsRole_ReturnsRole()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.GetAsync(TestConstants.Urls.UserRole(targetUserId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var roleBody = await response.Content.ReadFromJsonAsync<UserRoleResponseDto>(JsonOptions);
        Assert.NotNull(roleBody);
        Assert.Equal(targetUserId, roleBody.UserId);
        Assert.Equal(AppRoles.Member, roleBody.Role);
    }

    [Fact]
    public async Task GetUserRole_MemberCannotGetRole_Returns403()
    {
        // Arrange
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var (_, _, memberAccessToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberAccessToken);

        // Act
        var response = await memberClient.GetAsync(TestConstants.Urls.UserRole(targetUserId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUserRole_Unauthenticated_Returns401()
    {
        // Act
        var response = await Client.GetAsync(TestConstants.Urls.UserRole(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_AdminCannotDemoteOtherAdmin_Returns403()
    {
        // Arrange — create a SuperAdmin and two admins
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        var (admin1UserId, admin1Email, _, _) = await RegisterAndLoginUserAsync();
        await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(admin1UserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));
        var admin1Login = await LoginUserAsync(admin1Email, TestConstants.ValidPassword);
        var admin1Client = CreateAuthenticatedClient(admin1Login.AccessToken);

        var (admin2UserId, _, _, _) = await RegisterAndLoginUserAsync();
        await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(admin2UserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Act — Admin1 tries to demote Admin2 to Member (same level target)
        var response = await admin1Client.PutAsJsonAsync(
            TestConstants.Urls.UserRole(admin2UserId),
            new ChangeUserRoleRequestDto(AppRoles.Member));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_SuperAdminDemotesAdminToMember_Succeeds()
    {
        // Arrange
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        var (adminUserId, _, _, _) = await RegisterAndLoginUserAsync();
        await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(adminUserId),
            new ChangeUserRoleRequestDto(AppRoles.Admin));

        // Act — SuperAdmin demotes Admin to Member
        var response = await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(adminUserId),
            new ChangeUserRoleRequestDto(AppRoles.Member));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var roleResponse = await superAdminClient.GetAsync(TestConstants.Urls.UserRole(adminUserId));
        var roleBody = await roleResponse.Content.ReadFromJsonAsync<UserRoleResponseDto>(JsonOptions);
        Assert.NotNull(roleBody);
        Assert.Equal(AppRoles.Member, roleBody.Role);
    }

    [Fact]
    public async Task ChangeRole_NonExistentUser_Returns404()
    {
        // Arrange
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        // Act
        var response = await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(Guid.NewGuid()),
            new ChangeUserRoleRequestDto(AppRoles.Moderator));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_InvalidRole_Returns403()
    {
        // Arrange
        var (_, _, superAdminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var superAdminClient = CreateAuthenticatedClient(superAdminAccessToken);

        // Act
        var response = await superAdminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(targetUserId),
            new ChangeUserRoleRequestDto("NonExistentRole"));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
