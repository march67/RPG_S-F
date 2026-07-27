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
public sealed class KickGuildMemberTests : IntegrationTestBase
{
    public KickGuildMemberTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Kick_ByChief_ReturnsNoContentAndActuallyRemovesMember()
    {
        // Arrange — chief creates guild and invites a regular member.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Kick01");

        var (memberUserId, _, memberPseudo) = await RegisterUserWithCharacterAsync();
        var addResponse = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, addResponse.StatusCode);

        // Act
        var response = await chiefClient.DeleteAsync(KickUrl(guild.Id, memberUserId));

        // Assert — status
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert — re-fetch to confirm the member is gone; chief remains.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Single(refreshed.Members);
        Assert.Equal(chiefUserId, refreshed.Members.Single().UserId);
        Assert.Equal(GuildRole.Chief, refreshed.Members.Single().Role);
        Assert.DoesNotContain(refreshed.Members, m => m.UserId == memberUserId);
    }

    [Fact]
    public async Task Kick_ThenReInvite_SameUserJoinsAgain()
    {
        // Arrange — chief invites a user, kicks them out.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "KickRej");

        var (memberUserId, _, memberPseudo) = await RegisterUserWithCharacterAsync();

        var invite1 = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, invite1.StatusCode);

        var kick = await chiefClient.DeleteAsync(KickUrl(guild.Id, memberUserId));
        Assert.Equal(HttpStatusCode.NoContent, kick.StatusCode);

        // Act — re-invite the same user post-kick.
        var invite2 = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));

        // Assert — should be allowed since they no longer belong to any guild.
        Assert.Equal(HttpStatusCode.Created, invite2.StatusCode);
        var body = await invite2.Content.ReadFromJsonAsync<GuildMemberResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(memberUserId, body.UserId);
        Assert.Equal(GuildRole.Member, body.Role);

        // Sanity — final state has 2 members.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Equal(2, refreshed.Members.Count);
    }

    [Fact]
    public async Task Kick_ChiefKicksSelf_Returns400WithCannotKickChief()
    {
        // Arrange — solo chief tries to kick themself.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "KickSlf");

        // Act — chief kicks themself; membership row exists, so the guild.RemoveMember
        // path is reached and blocks on the Chief role check → DomainException → 400.
        var response = await chiefClient.DeleteAsync(KickUrl(guild.Id, chiefUserId));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.TryGetValue(ValidationErrorKeys.Domain, out var domainErrors));
        Assert.Contains(domainErrors!, m => m == GuildDomainErrors.CannotKickChief);
    }

    [Fact]
    public async Task Kick_WithoutAuthToken_Returns401()
    {
        // Act — no Authorization header on the shared Client.
        var response = await Client.DeleteAsync(KickUrl(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Kick_ByNonChiefMemberOfGuild_Returns403Forbidden()
    {
        // Arrange — chief brings in two members. One of them tries to kick the other.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "KickNCh");

        var (memberAId, memberAClient, memberAPseudo) = await RegisterUserWithCharacterAsync();
        var addA = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberAPseudo));
        Assert.Equal(HttpStatusCode.Created, addA.StatusCode);

        var (memberBId, _, memberBPseudo) = await RegisterUserWithCharacterAsync();
        var addB = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberBPseudo));
        Assert.Equal(HttpStatusCode.Created, addB.StatusCode);
        _ = memberAId;

        // Act — memberA (not chief) tries to kick memberB.
        var response = await memberAClient.DeleteAsync(KickUrl(guild.Id, memberBId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task Kick_ByOutsiderNeverJoinedTheGuild_Returns403Forbidden()
    {
        // Arrange — chief brings in a member. An unrelated user attempts the kick.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "KickOut");

        var (memberId, _, memberPseudo) = await RegisterUserWithCharacterAsync();
        var addMember = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);

        var (_, _, outsiderAccessToken, _) = await RegisterAndLoginUserAsync();
        var outsiderClient = CreateAuthenticatedClient(outsiderAccessToken);

        // Act
        var response = await outsiderClient.DeleteAsync(KickUrl(guild.Id, memberId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task Kick_WithNonexistentGuildId_Returns404WithGuildNotFoundDetail()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act — random guildId that never existed.
        var response = await client.DeleteAsync(KickUrl(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    [Fact]
    public async Task Kick_TargetUserIsNotMemberOfThisGuild_Returns404WithMemberNotInGuildDetail()
    {
        // Arrange — chief has a real guild; target has never joined it.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "KickNM");

        var (strangerUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var response = await chiefClient.DeleteAsync(KickUrl(guild.Id, strangerUserId));

        // Assert — handler pre-check throws NotFoundException(MemberNotInGuild) → 404.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.MemberNotInGuild, body.Detail);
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

    private static string KickUrl(Guid guildId, Guid targetUserId) =>
        $"{TestConstants.Urls.GuildsBase}/{guildId}/members/{targetUserId}";

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
