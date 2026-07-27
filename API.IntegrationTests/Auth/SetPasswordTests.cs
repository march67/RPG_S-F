namespace BackBase.API.IntegrationTests.Auth;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class SetPasswordTests : IntegrationTestBase
{
    public SetPasswordTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SetPassword_GoogleOnlyAccount_Returns204()
    {
        // Arrange - create a Google-only user (no password)
        var email = GenerateUniqueEmail("setpw-google");
        var googleUserId = Guid.NewGuid().ToString("N");
        var googleUserInfo = new GoogleUserInfo(email, googleUserId, "Google User");

        var mockValidator = Factory.Services.GetRequiredService<IGoogleTokenValidator>();
        mockValidator.ValidateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(googleUserInfo));

        var googleLoginRequest = new GoogleLoginRequestDto("fake-google-id-token");
        var googleLoginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.GoogleLogin, googleLoginRequest);
        googleLoginResponse.EnsureSuccessStatusCode();

        var googleLoginBody = await googleLoginResponse.Content.ReadFromJsonAsync<GoogleLoginResponseDto>(JsonOptions);
        Assert.NotNull(googleLoginBody);

        var authenticatedClient = CreateAuthenticatedClient(googleLoginBody.Login.AccessToken);

        // Act - set password for the Google-only account
        var setPasswordRequest = new SetPasswordRequestDto(TestConstants.ValidPassword);
        var response = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.SetPassword, setPasswordRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Verify the user can now login with email + password
        var loginRequest = new LoginRequestDto(email, TestConstants.ValidPassword);
        var loginResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Login, loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        Assert.NotNull(loginBody);
        Assert.False(string.IsNullOrWhiteSpace(loginBody.AccessToken));
    }

    [Fact]
    public async Task SetPassword_UserAlreadyHasPassword_Returns401()
    {
        // Arrange - register normally (user already has a password)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);

        // Act - try to set password when one already exists
        var setPasswordRequest = new SetPasswordRequestDto("AnotherPass1");
        var response = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.SetPassword, setPasswordRequest);

        // Assert - AuthenticationException maps to 401
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("already has a password", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SetPassword_Unauthenticated_Returns401()
    {
        // Arrange - no Bearer token
        var setPasswordRequest = new SetPasswordRequestDto(TestConstants.ValidPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.SetPassword, setPasswordRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SetPassword_WeakPassword_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();

        var authenticatedClient = CreateAuthenticatedClient(accessToken);

        // Act - send a weak password
        var setPasswordRequest = new SetPasswordRequestDto("123");
        var response = await authenticatedClient.PostAsJsonAsync(TestConstants.Urls.SetPassword, setPasswordRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Password", body.Errors.Keys);
    }
}
