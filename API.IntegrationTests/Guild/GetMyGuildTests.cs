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
public sealed class GetMyGuildTests : IntegrationTestBase
{
    public GetMyGuildTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Returns_200_WhenUserHasGuild()
    {
        // Arrange — the caller creates a guild
        var (chiefUserId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueGuildName("Mine");
        const string description = "My personal band";

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(name, description));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(created);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyGuild);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal(name, body.Name);
        Assert.Equal(description, body.Description);
        Assert.Single(body.Members);
        var chief = body.Members.Single();
        Assert.Equal(chiefUserId, chief.UserId);
        Assert.Equal(GuildRole.Chief, chief.Role);
    }

    [Fact]
    public async Task Returns_401_WhenNoToken()
    {
        // Act — no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.MyGuild);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Returns_404_WhenUserHasNoGuild()
    {
        // Arrange — fresh user, no guild
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyGuild);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
