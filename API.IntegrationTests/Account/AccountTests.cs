namespace BackBase.API.IntegrationTests.Account;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using Microsoft.AspNetCore.Http;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class AccountTests : IntegrationTestBase
{
    private const string NewPassword = "NewStrongPass2";

    public AccountTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyProfile_AuthenticatedUser_ReturnsOwnProfileWithNullAvatar()
    {
        // Arrange
        var email = GenerateUniqueEmail("profile-me");
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyProfile);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(userId, profile.UserId);
        Assert.Null(profile.AvatarUrl);
        Assert.False(profile.IsDeactivated);
    }

    [Fact]
    public async Task GetMyProfile_Unauthenticated_Returns401()
    {
        // Act
        var response = await Client.GetAsync(TestConstants.Urls.MyProfile);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUserProfile_Unauthenticated_Returns401()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act - no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.UserProfile(userId));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUserProfile_OwnProfile_Returns200WithOwnProfile()
    {
        // Arrange — a non-admin user reads their OWN profile via the by-id endpoint.
        var email = GenerateUniqueEmail("self-by-id");
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.UserProfile(userId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(userId, profile.UserId);
        Assert.False(profile.IsDeactivated);
    }

    [Fact]
    public async Task GetUserProfile_NonAdminReadsAnotherUser_Returns403WithNoPii()
    {
        // Arrange — IDOR guard: a non-admin must not read another user's profile.
        var emailA = GenerateUniqueEmail("idor-a");
        var emailB = GenerateUniqueEmail("idor-b");
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync(emailA, TestConstants.ValidPassword);
        var (userIdB, _, _, _) = await RegisterAndLoginUserAsync(emailB, TestConstants.ValidPassword);
        var clientA = CreateAuthenticatedClient(accessTokenA);

        // Act
        var response = await clientA.GetAsync(TestConstants.Urls.UserProfile(userIdB));

        // Assert — 403 ProblemDetails, and crucially NO profile/PII of user B leaks.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);

        // No PII of user B leaks. (userIdB itself is the caller-supplied path echoed back in
        // the ProblemDetails "instance" per RFC 7807, so it is not asserted against here.)
        var rawBody = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(emailB, rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("avatar", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("isDeactivated", rawBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetUserProfile_NonAdminTargetsNonExistentUser_Returns403NotLeakingExistence()
    {
        // Arrange — check-first guard: a non-admin gets 403 regardless of whether the
        // target exists, so the endpoint cannot be used as an existence oracle.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act — target a random GUID that does not correspond to any user.
        var response = await client.GetAsync(TestConstants.Urls.UserProfile(Guid.NewGuid()));

        // Assert — 403 (forbidden), NOT 404 (not found).
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUserProfile_AdminReadsAnotherUser_Returns200WithTheirProfile()
    {
        // Arrange — admin override: an Admin may read any user's profile.
        var targetEmail = GenerateUniqueEmail("admin-target");
        var (targetUserId, _, _, _) = await RegisterAndLoginUserAsync(targetEmail, TestConstants.ValidPassword);

        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.GetAsync(TestConstants.Urls.UserProfile(targetUserId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(targetUserId, profile.UserId);
    }

    [Fact]
    public async Task GetUserProfile_AdminTargetsNonExistentUser_Returns404()
    {
        // Arrange — for an admin the IDOR guard passes, so a missing target surfaces as 404.
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.GetAsync(TestConstants.Urls.UserProfile(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_ValidData_ReturnsUpdatedProfileAndPersists()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var updateRequest = new UpdateProfileRequestDto("https://example.com/avatar.png");

        // Act - PUT update profile
        var response = await client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);

        // Assert - update response contains new values
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedProfile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(updatedProfile);
        Assert.Equal("https://example.com/avatar.png", updatedProfile.AvatarUrl);

        // Act - GET my profile to verify persistence
        var getResponse = await client.GetAsync(TestConstants.Urls.MyProfile);

        // Assert - persisted values match
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var profile = await getResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal("https://example.com/avatar.png", profile.AvatarUrl);
    }

    [Fact]
    public async Task UpdateProfile_InvalidAvatarUrl_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var updateRequest = new UpdateProfileRequestDto("not-a-url");

        // Act
        var response = await client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("AvatarUrl", body.Errors.Keys);
    }

    [Fact]
    public async Task UpdateProfile_AvatarUrlExceeds500Characters_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Build a syntactically valid absolute URI longer than 500 characters
        var longUrl = "https://example.com/" + new string('a', 520);
        Assert.True(longUrl.Length > 500);
        var updateRequest = new UpdateProfileRequestDto(longUrl);

        // Act
        var response = await client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);

        // Assert - validation 400, not a 500 from a database column overflow
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("AvatarUrl", body.Errors.Keys);
    }

    [Fact]
    public async Task UpdateProfile_Unauthenticated_Returns401()
    {
        // Arrange
        var updateRequest = new UpdateProfileRequestDto("https://example.com/avatar.png");

        // Act - no Authorization header
        var response = await Client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_NullAvatarUrl_Succeeds()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var updateRequest = new UpdateProfileRequestDto(null);

        // Act
        var response = await client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Null(profile.AvatarUrl);
    }

    [Fact]
    public async Task ChangePassword_ValidPasswords_NewWorksAndOldFails()
    {
        // Arrange
        var email = GenerateUniqueEmail("changepw");
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);
        var changeRequest = new ChangePasswordRequestDto(TestConstants.ValidPassword, NewPassword);

        // Act - change password
        var response = await client.PostAsJsonAsync(TestConstants.Urls.ChangePassword, changeRequest);

        // Assert - change succeeded
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert - login with new password works
        var newLoginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, NewPassword));
        Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);

        // Assert - login with old password fails
        var oldLoginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, TestConstants.ValidPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginResponse.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_ReturnsError()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var changeRequest = new ChangePasswordRequestDto("WrongCurrent1", NewPassword);

        // Act
        var response = await client.PostAsJsonAsync(TestConstants.Urls.ChangePassword, changeRequest);

        // Assert
        Assert.NotEqual(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_SameAsCurrentPassword_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var changeRequest = new ChangePasswordRequestDto(TestConstants.ValidPassword, TestConstants.ValidPassword);

        // Act
        var response = await client.PostAsJsonAsync(TestConstants.Urls.ChangePassword, changeRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateAccount_AuthenticatedUser_LoginRejected()
    {
        // Arrange
        var email = GenerateUniqueEmail("deactivate");
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var deactivateResponse = await client.PostAsync(TestConstants.Urls.Deactivate, null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);

        // Verify login is rejected
        var loginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, TestConstants.ValidPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);

        var body = await loginResponse.Content.ReadAsStringAsync();
        Assert.Contains("deactivated", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeactivateAccount_Unauthenticated_Returns401()
    {
        // Act - no Authorization header
        var response = await Client.PostAsync(TestConstants.Urls.Deactivate, null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateAccount_AlreadyDeactivated_Returns409()
    {
        // Arrange
        var email = GenerateUniqueEmail("deactivate-twice");
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // First deactivation
        await client.PostAsync(TestConstants.Urls.Deactivate, null);

        // Act - second deactivation (using same token which is still valid)
        var secondResponse = await client.PostAsync(TestConstants.Urls.Deactivate, null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task ReactivateAccount_AdminReactivates_UserCanLoginAgain()
    {
        // Arrange
        var email = GenerateUniqueEmail("reactivate");
        var (userId, _, userAccessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var userClient = CreateAuthenticatedClient(userAccessToken);

        // Deactivate the user account
        await userClient.PostAsync(TestConstants.Urls.Deactivate, null);

        // Verify login is rejected after deactivation
        var rejectedLogin = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, TestConstants.ValidPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedLogin.StatusCode);

        // Create an admin user
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act - admin reactivates the user
        var reactivateResponse = await adminClient.PostAsync(TestConstants.Urls.ReactivateAccount(userId), null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, reactivateResponse.StatusCode);

        // Verify user can login again
        var loginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, TestConstants.ValidPassword));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task ReactivateAccount_Unauthenticated_Returns401()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act - no Authorization header
        var response = await Client.PostAsync(TestConstants.Urls.ReactivateAccount(userId), null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReactivateAccount_NonAdmin_Returns403()
    {
        // Arrange
        var (userUserId, _, _, _) = await RegisterAndLoginUserAsync();
        var (_, _, memberAccessToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberAccessToken);

        // Act - member tries to reactivate
        var response = await memberClient.PostAsync(TestConstants.Urls.ReactivateAccount(userUserId), null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReactivateAccount_NonExistentTarget_Returns404()
    {
        // Arrange
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act - admin reactivates a user id that does not exist
        var response = await adminClient.PostAsync(TestConstants.Urls.ReactivateAccount(Guid.NewGuid()), null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReactivateAccount_TargetNotDeactivated_Returns409()
    {
        // Arrange - a freshly registered user is active, not deactivated
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act - admin tries to reactivate an account that is not deactivated
        var response = await adminClient.PostAsync(TestConstants.Urls.ReactivateAccount(userId), null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_DeactivatedUser_StillReturnsProfile()
    {
        // Arrange
        var email = GenerateUniqueEmail("deactivated-visible");
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // Deactivate
        await client.PostAsync(TestConstants.Urls.Deactivate, null);

        // An admin views the deactivated user's profile (non-admins are blocked by the IDOR guard)
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);

        // Act
        var response = await adminClient.GetAsync(TestConstants.Urls.UserProfile(userId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(userId, profile.UserId);
        Assert.True(profile.IsDeactivated);
    }

    [Fact]
    public async Task FullLifecycle_RegisterUpdateDeactivateReactivateLogin()
    {
        // Arrange
        var email = GenerateUniqueEmail("lifecycle");

        // Step 1: Register user
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync(email, TestConstants.ValidPassword);
        var client = CreateAuthenticatedClient(accessToken);

        // Step 2: Update profile
        var updateRequest = new UpdateProfileRequestDto("https://example.com/lifecycle.png");
        var updateResponse = await client.PutAsJsonAsync(TestConstants.Urls.MyProfile, updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        // Step 3: Verify profile updated
        var profileResponse = await client.GetAsync(TestConstants.Urls.MyProfile);
        var profile = await profileResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal("https://example.com/lifecycle.png", profile.AvatarUrl);

        // Step 4: Create admin and change user's role to Moderator
        var (_, _, adminAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.SuperAdmin);
        var adminClient = CreateAuthenticatedClient(adminAccessToken);
        var roleChangeResponse = await adminClient.PutAsJsonAsync(
            TestConstants.Urls.UserRole(userId),
            new ChangeUserRoleRequestDto(AppRoles.Moderator));
        Assert.Equal(HttpStatusCode.NoContent, roleChangeResponse.StatusCode);

        // Step 5: Verify role changed
        var roleResponse = await adminClient.GetAsync(TestConstants.Urls.UserRole(userId));
        var roleBody = await roleResponse.Content.ReadFromJsonAsync<UserRoleResponseDto>(JsonOptions);
        Assert.NotNull(roleBody);
        Assert.Equal(AppRoles.Moderator, roleBody.Role);

        // Step 6: User deactivates their account
        await client.PostAsync(TestConstants.Urls.Deactivate, null);

        // Step 7: Login fails
        var rejectedLogin = await Client.PostAsJsonAsync(TestConstants.Urls.Login, new LoginRequestDto(email, TestConstants.ValidPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedLogin.StatusCode);

        // Step 8: Admin reactivates the user
        var reactivateResponse = await adminClient.PostAsync(TestConstants.Urls.ReactivateAccount(userId), null);
        Assert.Equal(HttpStatusCode.NoContent, reactivateResponse.StatusCode);

        // Step 9: User can login again
        var reLogin = await LoginUserAsync(email, TestConstants.ValidPassword);
        Assert.False(string.IsNullOrWhiteSpace(reLogin.AccessToken));

        // Step 10: Profile still has updated data and role is preserved
        var reClient = CreateAuthenticatedClient(reLogin.AccessToken);
        var finalProfile = await reClient.GetAsync(TestConstants.Urls.MyProfile);
        var finalBody = await finalProfile.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(finalBody);
        Assert.Equal("https://example.com/lifecycle.png", finalBody.AvatarUrl);
        Assert.False(finalBody.IsDeactivated);
    }
}
