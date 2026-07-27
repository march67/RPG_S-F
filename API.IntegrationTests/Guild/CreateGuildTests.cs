namespace BackBase.API.IntegrationTests.Guild;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CreateGuildTests : IntegrationTestBase
{
    public CreateGuildTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Returns_201_WhenValidRequest()
    {
        // Arrange
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueGuildName("Valid");
        const string description = "Elite squad of adventurers";

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, description));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal(description, body.Description);
        Assert.NotEqual(default, body.CreatedAt);
        Assert.Single(body.Members);
        var chief = body.Members.Single();
        Assert.Equal(userId, chief.UserId);
        Assert.Equal(GuildRole.Chief, chief.Role);
        Assert.NotEqual(Guid.Empty, chief.MembershipId);

        // Location header points at /api/guilds/{id}
        Assert.EndsWith($"/api/guilds/{body.Id}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Returns_201_WhenDescriptionIsNull()
    {
        // Arrange
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueGuildName("NoDesc");

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, null));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(name, body.Name);
        Assert.Null(body.Description);
        Assert.Single(body.Members);
        Assert.Equal(userId, body.Members.Single().UserId);
    }

    [Fact]
    public async Task Returns_400_WhenNameNull()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(null!, null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task Returns_400_WhenNameTooShort()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var tooShort = new string('a', GuildConstants.NameMinLength - 1);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(tooShort, null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task Returns_400_WhenNameTooLong()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var tooLong = new string('a', GuildConstants.NameMaxLength + 1);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(tooLong, null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task Returns_400_WhenNameWhitespace()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto("   ", null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task Returns_400_WhenDescriptionTooLong()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueGuildName("LongDesc");
        var tooLongDescription = new string('a', GuildConstants.DescriptionMaxLength + 1);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, tooLongDescription));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Description", body.Errors.Keys);
    }

    [Fact]
    public async Task Returns_401_WhenNoToken()
    {
        // Act — no Authorization header
        var response = await Client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(GenerateUniqueGuildName("Anon"), null));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Returns_409_WhenUserAlreadyInGuild()
    {
        // Arrange — first successful guild creation
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        var firstResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(GenerateUniqueGuildName("First"), null));
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act — same user tries to found a second guild
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(GenerateUniqueGuildName("Second"), null));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildErrorMessages.UserAlreadyInGuild, body.Detail);
    }

    [Fact]
    public async Task Returns_409_WhenNameAlreadyTaken()
    {
        // Arrange — user A creates a guild
        var sharedName = GenerateUniqueGuildName("Shared");

        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var createA = await clientA.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(sharedName.ToUpperInvariant(), null));
        Assert.Equal(HttpStatusCode.Created, createA.StatusCode);

        // Act — user B tries the same name in a different case
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);
        var response = await clientB.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(sharedName.ToLowerInvariant(), null));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildErrorMessages.NameAlreadyTaken, body.Detail);
    }

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
