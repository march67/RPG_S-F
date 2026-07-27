namespace BackBase.API.IntegrationTests.Auth;

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class LoginTests : IntegrationTestBase
{
    private const string InvalidCredentialsError = "Invalid credentials";

    public LoginTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithCorrectTokens()
    {
        // Arrange
        var email = GenerateUniqueEmail("login-valid");
        var registered = await RegisterUserAsync(email, TestConstants.ValidPassword);

        var request = new LoginRequestDto(email, TestConstants.ValidPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body.RefreshToken));
        Assert.True(body.AccessTokenExpiresAt > DateTime.UtcNow);

        // Assert claims
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(body.AccessToken);

        var userIdClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        var emailClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email);
        var roleClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role);

        Assert.NotNull(userIdClaim);
        Assert.Equal(registered.UserId.ToString(), userIdClaim.Value);
        Assert.NotNull(emailClaim);
        Assert.Equal(email, emailClaim.Value);
        Assert.NotNull(roleClaim);
        Assert.Equal(AppRoles.Member, roleClaim.Value);

        // Assert access token != refresh token
        Assert.NotEqual(body.AccessToken, body.RefreshToken);
    }

    [Fact]
    public async Task Login_InvalidCredentials_Returns401()
    {
        // Arrange
        var email = GenerateUniqueEmail("login-invalid-creds");
        await RegisterUserAsync(email, TestConstants.ValidPassword);

        // Act 1 - wrong password
        var wrongPasswordRequest = new LoginRequestDto(email, "WrongPassword1");
        var wrongPasswordResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, wrongPasswordRequest);

        // Assert 1
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPasswordResponse.StatusCode);

        var wrongPasswordBody = await wrongPasswordResponse.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(wrongPasswordBody);
        Assert.Contains(InvalidCredentialsError, wrongPasswordBody.Detail, StringComparison.OrdinalIgnoreCase);

        // Act 2 - non-existent email
        var nonExistentEmail = GenerateUniqueEmail("login-nonexistent");
        var nonExistentRequest = new LoginRequestDto(nonExistentEmail, TestConstants.ValidPassword);
        var nonExistentResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, nonExistentRequest);

        // Assert 2
        Assert.Equal(HttpStatusCode.Unauthorized, nonExistentResponse.StatusCode);

        var nonExistentBody = await nonExistentResponse.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(nonExistentBody);
        Assert.Contains(InvalidCredentialsError, nonExistentBody.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", TestConstants.ValidPassword, "Email", null)]
    [InlineData("valid@test.com", "", "Password", null)]
    [InlineData("not-an-email", TestConstants.ValidPassword, "Email", null)]
    [InlineData("", "", "Email", "Password")]
    public async Task Login_InvalidInput_Returns400WithValidationError(
        string email, string password, string expectedErrorKey, string? secondExpectedErrorKey = null)
    {
        // Arrange
        var request = new LoginRequestDto(email, password);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains(expectedErrorKey, body.Errors.Keys);

        if (secondExpectedErrorKey is not null)
            Assert.Contains(secondExpectedErrorKey, body!.Errors.Keys);
    }

    [Fact]
    public async Task Login_BannedUser_Returns401WithNoTokens()
    {
        // Arrange — valid credentials, but the account is banned until a future instant.
        var email = GenerateUniqueEmail("login-banned");
        var registered = await RegisterUserAsync(email, TestConstants.ValidPassword);
        await BanUserAsync(registered.UserId, DateTime.UtcNow.AddDays(7));

        var request = new LoginRequestDto(email, TestConstants.ValidPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);

        // Assert — rejected with 401 and the banned message; no token pair is emitted.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains(AuthErrorMessages.UserAccountBanned, body.Detail, StringComparison.OrdinalIgnoreCase);

        var rawBody = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("accessToken", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", rawBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_ExpiredBan_Returns200()
    {
        // Arrange — a ban that already lapsed must not block login (BannedUntil in the past).
        var email = GenerateUniqueEmail("login-ban-expired");
        var registered = await RegisterUserAsync(email, TestConstants.ValidPassword);
        await BanUserAsync(registered.UserId, DateTime.UtcNow.AddDays(-1));

        var request = new LoginRequestDto(email, TestConstants.ValidPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
    }

    [Fact]
    public async Task Login_RegisterThenLogin_TokenIsUsableForAuthenticatedEndpoint()
    {
        // Arrange
        var email = GenerateUniqueEmail("login-authed");
        await RegisterUserAsync(email, TestConstants.ValidPassword);
        var loginResult = await LoginUserAsync(email, TestConstants.ValidPassword);

        // Act - use the token to call an authenticated endpoint (health check is anonymous, so
        // we'll try the logout endpoint which requires auth)
        var authenticatedClient = CreateAuthenticatedClient(loginResult.AccessToken);
        var logoutRequest = new LogoutRequestDto(loginResult.RefreshToken);
        var response = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.Logout, logoutRequest);

        // Assert - 204 NoContent means the token was accepted
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
