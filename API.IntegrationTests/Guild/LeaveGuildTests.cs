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
public sealed class LeaveGuildTests : IntegrationTestBase
{
    public LeaveGuildTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Leave_ByRegularMember_ReturnsNoContentAndRemovesMember()
    {
        // Arrange — chief creates a guild and invites a member.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Leave01");

        var (memberUserId, memberClient, memberPseudo) = await RegisterUserWithCharacterAsync();
        var add = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        // Act — member leaves the guild.
        var response = await memberClient.DeleteAsync(LeaveUrl(guild.Id));

        // Assert — status is 204.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert — guild still exists with only the chief remaining.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Single(refreshed.Members);
        Assert.Equal(chiefUserId, refreshed.Members.Single().UserId);
        Assert.Equal(GuildRole.Chief, refreshed.Members.Single().Role);
        Assert.DoesNotContain(refreshed.Members, m => m.UserId == memberUserId);
    }

    [Fact]
    public async Task Leave_WithoutAuthToken_Returns401()
    {
        // Act — no Authorization header on the shared Client.
        var response = await Client.DeleteAsync(LeaveUrl(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Leave_WithNonexistentGuildId_Returns404WithGuildNotFoundDetail()
    {
        // Arrange — authenticated user, random guildId that never existed.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.DeleteAsync(LeaveUrl(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    [Fact]
    public async Task Leave_WhenUserIsNotMemberOfThisGuild_Returns404WithNotAMemberDetail()
    {
        // Arrange — chief owns a real guild; a stranger tries to leave it.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "LeaveNM");

        var (_, _, strangerAccessToken, _) = await RegisterAndLoginUserAsync();
        var strangerClient = CreateAuthenticatedClient(strangerAccessToken);

        // Act — stranger is authenticated but not a member.
        var response = await strangerClient.DeleteAsync(LeaveUrl(guild.Id));

        // Assert — handler pre-check throws NotFoundException(NotAMember) → 404.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.NotAMember, body.Detail);
    }

    [Fact]
    public async Task Leave_BySoloChief_Returns204AndDisbandsGuild()
    {
        // Arrange — chief alone in their guild.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "LeaveCh");

        // Act — solo chief leaves, guild is disbanded.
        var response = await chiefClient.DeleteAsync(LeaveUrl(guild.Id));

        // Assert — 204 and guild no longer exists.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var fetch = await chiefClient.GetAsync(TestConstants.Urls.GuildById(guild.Id));
        Assert.Equal(HttpStatusCode.NotFound, fetch.StatusCode);
    }

    [Fact]
    public async Task Leave_ByChief_WhenGuildHasOtherMembers_Returns409WithChiefCannotLeaveDetail()
    {
        // Arrange — chief with at least one other member.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "LeaveCM");

        var (_, _, memberPseudo) = await RegisterUserWithCharacterAsync();
        var add = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        // Act — chief attempts to leave while another member remains.
        var response = await chiefClient.DeleteAsync(LeaveUrl(guild.Id));

        // Assert — GuildConflictDomainException translated to ConflictException → 409.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildDomainErrors.ChiefCannotLeave, body.Detail);
    }

    [Fact]
    public async Task Leave_TwiceInARow_SecondAttemptReturns404NotAMember()
    {
        // Arrange — chief invites a member; the member leaves once successfully.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "LeaveTw");

        var (memberUserId, memberClient, memberPseudo) = await RegisterUserWithCharacterAsync();
        var add = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);
        _ = memberUserId;

        var first = await memberClient.DeleteAsync(LeaveUrl(guild.Id));
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        // Act — same user leaves again; they are no longer a member.
        var second = await memberClient.DeleteAsync(LeaveUrl(guild.Id));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.NotAMember, body.Detail);
    }

    private async Task<GuildResponseDto> CreateGuildAsync(HttpClient client, string prefix)
    {
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(GenerateUniqueGuildName(prefix), null));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        return body!;
    }

    private async Task<GuildResponseDto> FetchGuildAsync(HttpClient client, Guid guildId)
    {
        var response = await client.GetAsync(TestConstants.Urls.GuildById(guildId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        return body!;
    }

    private static string InviteUrl(Guid guildId) => $"{TestConstants.Urls.GuildsBase}/{guildId}/members";

    private static string LeaveUrl(Guid guildId) => $"{TestConstants.Urls.GuildsBase}/{guildId}/members/me";

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
