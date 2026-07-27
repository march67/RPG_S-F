namespace BackBase.API.IntegrationTests.Auth;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class RefreshTokenTests : IntegrationTestBase
{
    public RefreshTokenTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task RefreshToken_ValidToken_ReturnsNewUsableTokenPair()
    {
        // Arrange
        var (_, _, originalAccessToken, originalRefreshToken) = await RegisterAndLoginUserAsync();

        var request = new RefreshTokenRequestDto(originalRefreshToken);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RefreshTokenResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body.RefreshToken));
        Assert.True(body.AccessTokenExpiresAt > DateTime.UtcNow);
        Assert.NotEqual(originalAccessToken, body.AccessToken);
        Assert.NotEqual(originalRefreshToken, body.RefreshToken);

        // Assert new access token is usable on an authenticated endpoint
        var authenticatedClient = CreateAuthenticatedClient(body.AccessToken);
        var meResponse = await authenticatedClient.GetAsync(TestConstants.Urls.MyProfile);

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_InvalidFormat_Returns401()
    {
        // Arrange
        var request = new RefreshTokenRequestDto("this-is-not-a-valid-jwt-token");

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Invalid refresh token", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshToken_EmptyToken_Returns400()
    {
        // Arrange
        var request = new RefreshTokenRequestDto("");

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("RefreshToken", body.Errors.Keys);
    }

    [Fact]
    public async Task RefreshToken_ReusingRotatedToken_Returns401()
    {
        // Arrange — login, then perform one successful refresh which rotates (revokes) the old token.
        var (_, _, _, originalRefreshToken) = await RegisterAndLoginUserAsync();

        var firstRefresh = await Client.PostAsJsonAsync(
            TestConstants.Urls.RefreshToken,
            new RefreshTokenRequestDto(originalRefreshToken));
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);

        var firstBody = await firstRefresh.Content.ReadFromJsonAsync<RefreshTokenResponseDto>(JsonOptions);
        Assert.NotNull(firstBody);
        Assert.NotEqual(originalRefreshToken, firstBody.RefreshToken);

        // Act — replay the ORIGINAL (now-rotated) refresh token a second time.
        var replay = await Client.PostAsJsonAsync(
            TestConstants.Urls.RefreshToken,
            new RefreshTokenRequestDto(originalRefreshToken));

        // Assert — replay is rejected because the old token was revoked on rotation.
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var body = await replay.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("revoked", body.Detail, StringComparison.OrdinalIgnoreCase);

        // Assert — the new token issued by the first refresh is still usable (rotation, not lockout).
        var secondRefresh = await Client.PostAsJsonAsync(
            TestConstants.Urls.RefreshToken,
            new RefreshTokenRequestDto(firstBody.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, secondRefresh.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_RevokedToken_Returns401()
    {
        // Arrange - login then logout to revoke the refresh token
        var (_, _, accessToken, refreshToken) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);
        var logoutRequest = new LogoutRequestDto(refreshToken);
        var logoutResponse = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.Logout, logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        // Act - try to use the revoked refresh token
        var refreshRequest = new RefreshTokenRequestDto(refreshToken);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("revoked", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshToken_DeactivatedUser_Returns401AndIssuesNoTokens()
    {
        // Arrange - user obtains a valid refresh token, then deactivates their account.
        var (_, _, accessToken, refreshToken) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);
        var deactivateResponse = await authenticatedClient.PostAsync(TestConstants.Urls.Deactivate, null);
        Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);

        // Act - the (still well-formed, non-revoked) refresh token is presented after deactivation.
        var refreshRequest = new RefreshTokenRequestDto(refreshToken);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, refreshRequest);

        // Assert - revalidation rejects the deactivated account, no new tokens are emitted.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("deactivated", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshToken_BannedUser_Returns401()
    {
        // Arrange - user obtains a valid refresh token, then gets banned.
        var (userId, _, _, refreshToken) = await RegisterAndLoginUserAsync();
        await BanUserAsync(userId);

        // Act
        var refreshRequest = new RefreshTokenRequestDto(refreshToken);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("banned", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshToken_DeletedUser_Returns401()
    {
        // Arrange - user obtains a valid refresh token, then the account is hard-deleted.
        var (userId, _, _, refreshToken) = await RegisterAndLoginUserAsync();
        await HardDeleteUserAsync(userId);

        // Act - the refresh token references a user that no longer exists.
        var refreshRequest = new RefreshTokenRequestDto(refreshToken);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Invalid refresh token", body.Detail, StringComparison.OrdinalIgnoreCase);
    }
}
