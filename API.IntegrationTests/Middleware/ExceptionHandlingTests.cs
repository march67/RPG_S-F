namespace BackBase.API.IntegrationTests.Middleware;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class ExceptionHandlingTests : IntegrationTestBase
{
    private const string ProblemJsonMediaType = "application/problem+json";
    private const string NotFoundTitle = "Not Found";
    private const string ValidationFailedTitle = "Validation Failed";
    private const string AuthenticationFailedTitle = "Authentication Failed";
    private const string ForbiddenTitle = "Forbidden";
    private const string ConflictTitle = "Conflict";
    private const string NameField = "Name";
    private const string WrongPassword = "WrongPassword1";

    public ExceptionHandlingTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task NotFound_ReturnsRfc7807ProblemDetails()
    {
        // Arrange -- authenticated user with no character at the requested id
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var path = TestConstants.Urls.CharacterById(Guid.NewGuid());

        // Act
        var response = await client.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(NotFoundTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
        Assert.NotNull(body.Instance);
        Assert.EndsWith(path, body.Instance!, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task Validation_ReturnsValidationProblemDetailsWithErrorsDictionary()
    {
        // Arrange -- authenticated user posting an invalid (empty name) character creation request
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var path = TestConstants.Urls.CharactersBase;

        // Act
        var response = await client.PostAsJsonAsync(
            path,
            new CreateCharacterRequestDto(string.Empty, CharacterClass.Warrior));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ValidationFailedTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.NotNull(body.Errors);
        Assert.Contains(NameField, body.Errors.Keys);
        Assert.NotEmpty(body.Errors[NameField]);
        Assert.False(string.IsNullOrWhiteSpace(body.Errors[NameField][0]));
        Assert.NotNull(body.Instance);
        Assert.EndsWith(path, body.Instance!, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task AuthenticationFailure_ReturnsProblemDetails()
    {
        // Arrange -- a registered user with the right password, but we log in with the wrong one
        var email = GenerateUniqueEmail("exc-auth");
        await RegisterUserAsync(email, TestConstants.ValidPassword);
        var request = new LoginRequestDto(email, WrongPassword);

        // Act
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(AuthenticationFailedTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.Unauthorized, body.Status);
        Assert.NotNull(body.Detail);
        Assert.Contains(AuthErrorMessages.InvalidCredentials, body.Detail!, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task Forbidden_ReturnsProblemDetails()
    {
        // Arrange -- user A creates a character, user B tries to read it
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var createResponse = await clientA.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Own"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(created);

        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);
        var path = TestConstants.Urls.CharacterById(created!.Id);

        // Act
        var response = await clientB.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ForbiddenTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterAccessForbidden, body.Detail);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task Conflict_ReturnsProblemDetails()
    {
        // Arrange -- create a first character then attempt to create a second one for the same user
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var firstResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("First"), CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(GenerateUniqueCharacterName("Second"), CharacterClass.Mage));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ConflictTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(CharacterErrorMessages.UserAlreadyHasCharacter, body.Detail);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task TraceId_IsUniquePerRequest()
    {
        // Arrange -- two independent 404 lookups should each get their own trace id
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var first = await client.GetAsync(TestConstants.Urls.CharacterById(Guid.NewGuid()));
        var second = await client.GetAsync(TestConstants.Urls.CharacterById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        var secondBody = await second.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(firstBody);
        Assert.NotNull(secondBody);
        Assert.False(string.IsNullOrWhiteSpace(firstBody!.TraceId));
        Assert.False(string.IsNullOrWhiteSpace(secondBody!.TraceId));
        Assert.NotEqual(firstBody.TraceId, secondBody.TraceId);
    }

    [Fact]
    public async Task DeactivateAlreadyDeactivatedAccount_ReturnsConflict()
    {
        // Arrange -- register, login, then deactivate once
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var firstDeactivate = await client.PostAsync(TestConstants.Urls.Deactivate, content: null);
        Assert.Equal(HttpStatusCode.NoContent, firstDeactivate.StatusCode);

        // Act -- second deactivate should hit the ConflictException guard in IdentityService
        var response = await client.PostAsync(TestConstants.Urls.Deactivate, content: null);

        // Assert -- the regressed code path (ApplicationUser.Deactivate's defensive throw was an
        // InvalidOperationException previously) is now ConflictException, so we must get 409, not 500.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith(ProblemJsonMediaType, response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ConflictTitle, body!.Title);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(AuthErrorMessages.AccountAlreadyDeactivated, body.Detail);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
