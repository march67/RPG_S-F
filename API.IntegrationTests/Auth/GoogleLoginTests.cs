namespace BackBase.API.IntegrationTests.Auth;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GoogleLoginTests : IntegrationTestBase
{
    public GoogleLoginTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GoogleLogin_ValidToken_CreatesAccountThenRecognizesExistingUser()
    {
        // Arrange
        var email = GenerateUniqueEmail("google");
        var googleUserId = Guid.NewGuid().ToString("N");
        var googleUserInfo = new GoogleUserInfo(email, googleUserId, "Test User");

        var mockValidator = Factory.Services.GetRequiredService<IGoogleTokenValidator>();
        mockValidator.ValidateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(googleUserInfo));

        var request = new GoogleLoginRequestDto("fake-google-id-token");

        // Act 1 - first call creates the account
        var firstResponse = await Client.PostAsJsonAsync(TestConstants.Urls.GoogleLogin, request);

        // Assert 1
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var firstBody = await firstResponse.Content.ReadFromJsonAsync<GoogleLoginResponseDto>(JsonOptions);
        Assert.NotNull(firstBody);
        Assert.True(firstBody.IsNewAccount);
        Assert.NotNull(firstBody.Login);
        Assert.False(string.IsNullOrWhiteSpace(firstBody.Login.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(firstBody.Login.RefreshToken));
        Assert.True(firstBody.Login.AccessTokenExpiresAt > DateTime.UtcNow);

        // Act 2 - second call with same email recognizes existing user
        var secondResponse = await Client.PostAsJsonAsync(TestConstants.Urls.GoogleLogin, request);

        // Assert 2
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var secondBody = await secondResponse.Content.ReadFromJsonAsync<GoogleLoginResponseDto>(JsonOptions);
        Assert.NotNull(secondBody);
        Assert.False(secondBody.IsNewAccount);
        Assert.False(string.IsNullOrWhiteSpace(secondBody.Login.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(secondBody.Login.RefreshToken));
    }

    [Fact]
    public async Task GoogleLogin_InvalidToken_Returns401()
    {
        // Arrange
        var mockValidator = Factory.Services.GetRequiredService<IGoogleTokenValidator>();
        mockValidator.ValidateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new AuthenticationException("Invalid Google ID token"));

        var request = new GoogleLoginRequestDto("invalid-google-token");

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.GoogleLogin, request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Invalid Google ID token", body.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GoogleLogin_EmptyIdToken_Returns400()
    {
        // Arrange
        var request = new GoogleLoginRequestDto("");

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.GoogleLogin, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("IdToken", body.Errors.Keys);
    }
}
