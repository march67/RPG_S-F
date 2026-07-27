namespace BackBase.API.IntegrationTests.Auth;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class LogoutTests : IntegrationTestBase
{
    public LogoutTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken_Returns204AndPreventsRefresh()
    {
        // Arrange
        var (_, _, accessToken, refreshToken) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);
        var logoutRequest = new LogoutRequestDto(refreshToken);

        // Act - logout
        var logoutResponse = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.Logout, logoutRequest);

        // Assert - logout returns 204
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        // Act - try to use the revoked refresh token for refresh
        var refreshRequest = new RefreshTokenRequestDto(refreshToken);
        var refreshResponse = await Client.PostAsJsonAsync(TestConstants.Urls.RefreshToken, refreshRequest);

        // Assert - refresh with revoked token returns 401
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);

        var body = await refreshResponse.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("revoked", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Logout_Unauthenticated_Returns401()
    {
        // Arrange - send without Bearer token
        // The endpoint has [Authorize], so the auth middleware rejects the request before the handler.
        var request = new LogoutRequestDto("not-a-valid-refresh-token");

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Logout, request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_EmptyRefreshToken_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);
        var request = new LogoutRequestDto("");

        // Act
        var response = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.Logout, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("RefreshToken", body.Errors.Keys);
    }
}
