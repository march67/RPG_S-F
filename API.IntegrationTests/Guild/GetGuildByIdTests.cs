namespace BackBase.API.IntegrationTests.Guild;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetGuildByIdTests : IntegrationTestBase
{
    public GetGuildByIdTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Returns_200_WithMembers_WhenGuildExists()
    {
        // Arrange — user A creates a guild
        var (chiefUserId, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var name = GenerateUniqueGuildName("Get");

        var createResponse = await clientA.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, "For lookup"));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await clientA.GetAsync(TestConstants.Urls.GuildById(created.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal("For lookup", body.Description);
        Assert.Single(body.Members);
        var chief = body.Members.Single();
        Assert.Equal(chiefUserId, chief.UserId);
        Assert.Equal(GuildRole.Chief, chief.Role);
    }

    [Fact]
    public async Task Returns_200_WhenViewedByNonMember()
    {
        // Arrange — user A creates a guild, user B (not a member) looks it up
        var (_, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var clientA = CreateAuthenticatedClient(accessTokenA);
        var name = GenerateUniqueGuildName("Pub");

        var createResponse = await clientA.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, null));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // User B is unrelated
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();
        var clientB = CreateAuthenticatedClient(accessTokenB);

        // Act
        var response = await clientB.GetAsync(TestConstants.Urls.GuildById(created.Id));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal(name, body.Name);
    }

    [Fact]
    public async Task Returns_401_WhenNoToken()
    {
        // Act — no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.GuildById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Returns_404_WhenGuildDoesNotExist()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.GuildById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    [Fact]
    public async Task Returns_404_WhenIdIsInvalidGuidFormat()
    {
        // Arrange — the route constraint {id:guid} makes a malformed id fail routing => 404.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync($"{TestConstants.Urls.GuildsBase}/not-a-guid");

        // Assert — ASP.NET's route constraint rejects the request before dispatch.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
