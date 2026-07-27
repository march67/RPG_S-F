namespace BackBase.API.IntegrationTests.Auth;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class RegisterTests : IntegrationTestBase
{
    public RegisterTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Register_ValidCredentials_ReturnsCreatedWithUserIdAndEmail()
    {
        // Arrange
        var email = GenerateUniqueEmail("register-valid");
        var request = new RegisterRequestDto(email, TestConstants.ValidPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RegisterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.UserId);
        Assert.Equal(email, body.Email);
    }

    [Fact]
    public async Task Register_ValidCredentials_SetsResolvableLocationHeaderToUserProfile()
    {
        // Arrange
        var email = GenerateUniqueEmail("register-location");
        var request = new RegisterRequestDto(email, TestConstants.ValidPassword);

        // Act -- register, then follow the Location header.
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<RegisterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // The Location header must point to the new user's profile resource.
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(TestConstants.Urls.UserProfile(created.UserId), response.Headers.Location!.AbsolutePath);

        // The profile is owner-scoped (IDOR-protected), so the freshly registered user authenticates
        // and follows its own Location header -- the GET must succeed and return that same user.
        var login = await LoginUserAsync(email, TestConstants.ValidPassword);
        var authClient = CreateAuthenticatedClient(login.AccessToken);

        var profileResponse = await authClient.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var profile = await profileResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(created.UserId, profile.UserId);
        Assert.False(profile.IsDeactivated);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409WithError()
    {
        // Arrange
        var email = GenerateUniqueEmail("register-dup");
        var request = new RegisterRequestDto(email, TestConstants.ValidPassword);

        // Register the first user
        var firstResponse = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act - register the same email again
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);

        // Assert - Identity throws ConflictException which maps to 409
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("already exists", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", TestConstants.ValidPassword, "Email", null)]
    [InlineData("valid@test.com", "", "Password", null)]
    [InlineData("not-an-email", TestConstants.ValidPassword, "Email", null)]
    [InlineData("", "", "Email", "Password")]
    public async Task Register_InvalidInput_Returns400WithValidationError(
        string email, string password, string expectedErrorKey, string? secondExpectedErrorKey = null)
    {
        // Arrange
        var request = new RegisterRequestDto(email, password);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains(expectedErrorKey, body.Errors.Keys);

        if (secondExpectedErrorKey is not null)
            Assert.Contains(secondExpectedErrorKey, body!.Errors.Keys);
    }

    [Theory]
    [InlineData("Aa1", "8 characters")]
    [InlineData("lowercase1", "uppercase")]
    [InlineData("UPPERCASE1", "lowercase")]
    [InlineData("NoDigitsHere", "digit")]
    public async Task Register_InvalidPassword_Returns400WithSpecificError(
        string password, string expectedErrorSubstring)
    {
        // Arrange
        var email = GenerateUniqueEmail("register-pw");
        var request = new RegisterRequestDto(email, password);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Contains("Password", body.Errors.Keys);
        Assert.Contains(body.Errors["Password"], msg => msg.Contains(expectedErrorSubstring, StringComparison.OrdinalIgnoreCase));
    }
}
