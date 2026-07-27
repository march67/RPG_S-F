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
public sealed class TransferChiefTests : IntegrationTestBase
{
    public TransferChiefTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task TransferChief_ByChiefToMember_ReturnsNoContentAndSwapsRoles()
    {
        // Arrange — chief creates guild and invites a member.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Xfer01");

        var (memberUserId, _, memberPseudo) = await RegisterUserWithCharacterAsync();
        var add = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        // Act — chief transfers chieftainship to the member.
        var response = await chiefClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberUserId));

        // Assert — status is 204.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert — re-fetch shows swapped roles.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Equal(2, refreshed.Members.Count);
        Assert.Equal(GuildRole.Chief, refreshed.Members.Single(m => m.UserId == memberUserId).Role);
        Assert.Equal(GuildRole.Member, refreshed.Members.Single(m => m.UserId == chiefUserId).Role);
    }

    [Fact]
    public async Task TransferChief_FormerChiefCanNoLongerActAsChief_AfterTransfer()
    {
        // Arrange — chief + two members. Chief transfers to memberA, then old chief tries to kick memberB.
        var (oldChiefUserId, _, oldChiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var oldChiefClient = CreateAuthenticatedClient(oldChiefAccessToken);
        var guild = await CreateGuildAsync(oldChiefClient, "XferAft");

        var (memberAId, _, memberAPseudo) = await RegisterUserWithCharacterAsync();
        var addA = await oldChiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberAPseudo));
        Assert.Equal(HttpStatusCode.Created, addA.StatusCode);

        var (memberBId, _, memberBPseudo) = await RegisterUserWithCharacterAsync();
        var addB = await oldChiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberBPseudo));
        Assert.Equal(HttpStatusCode.Created, addB.StatusCode);

        var transfer = await oldChiefClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberAId));
        Assert.Equal(HttpStatusCode.NoContent, transfer.StatusCode);

        // Act — the old chief (now a Member) attempts a chief-only action (kick memberB).
        var kick = await oldChiefClient.DeleteAsync(KickUrl(guild.Id, memberBId));

        // Assert — the old chief is now unauthorized to perform chief actions.
        Assert.Equal(HttpStatusCode.Forbidden, kick.StatusCode);
        var body = await kick.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
        _ = oldChiefUserId;
    }

    [Fact]
    public async Task TransferChief_ChainedTransfers_NewChiefCanTransferAgain()
    {
        // Arrange — original chief + two members (memberA, memberB).
        var (_, _, chief1AccessToken, _) = await RegisterAndLoginUserAsync();
        var chief1Client = CreateAuthenticatedClient(chief1AccessToken);
        var guild = await CreateGuildAsync(chief1Client, "XferCh");

        var (memberAId, memberAClient, memberAPseudo) = await RegisterUserWithCharacterAsync();
        var addA = await chief1Client.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberAPseudo));
        Assert.Equal(HttpStatusCode.Created, addA.StatusCode);

        var (memberBId, _, memberBPseudo) = await RegisterUserWithCharacterAsync();
        var addB = await chief1Client.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberBPseudo));
        Assert.Equal(HttpStatusCode.Created, addB.StatusCode);

        // First transfer: original chief → memberA.
        var first = await chief1Client.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberAId));
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        // Act — the new chief (memberA) transfers again to memberB.
        var second = await memberAClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberBId));

        // Assert — the second transfer also succeeds.
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);

        // Assert — memberB is now Chief, memberA is Member.
        var refreshed = await FetchGuildAsync(chief1Client, guild.Id);
        Assert.Equal(3, refreshed.Members.Count);
        Assert.Equal(GuildRole.Chief, refreshed.Members.Single(m => m.UserId == memberBId).Role);
        Assert.Equal(GuildRole.Member, refreshed.Members.Single(m => m.UserId == memberAId).Role);
    }

    [Fact]
    public async Task TransferChief_WithEmptyUserId_Returns400WithValidationError()
    {
        // Arrange
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "XferEmp");

        // Act — body has an empty Guid.
        var response = await chiefClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(Guid.Empty));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("NewChiefUserId", body.Errors.Keys);
    }

    [Fact]
    public async Task TransferChief_WithoutAuthToken_Returns401()
    {
        // Act — no Authorization header on the shared Client.
        var response = await Client.PutAsJsonAsync(
            TransferChiefUrl(Guid.NewGuid()),
            new TransferChiefRequestDto(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TransferChief_ByNonChiefMemberOfGuild_Returns403Forbidden()
    {
        // Arrange — chief invites two members. One of them tries to transfer chief to the other.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "XferNCh");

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

        // Act — memberA (not chief) tries to transfer chief to memberB.
        var response = await memberAClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberBId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task TransferChief_ByOutsiderNeverJoinedTheGuild_Returns403Forbidden()
    {
        // Arrange — chief has a guild with one member; a totally unrelated user attempts the transfer.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "XferOut");

        var (memberId, _, memberPseudo) = await RegisterUserWithCharacterAsync();
        var add = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        var (_, _, outsiderAccessToken, _) = await RegisterAndLoginUserAsync();
        var outsiderClient = CreateAuthenticatedClient(outsiderAccessToken);

        // Act
        var response = await outsiderClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(memberId));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task TransferChief_WithNonexistentGuildId_Returns404WithGuildNotFoundDetail()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var (targetId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act — random guildId that never existed.
        var response = await client.PutAsJsonAsync(
            TransferChiefUrl(Guid.NewGuid()),
            new TransferChiefRequestDto(targetId));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    [Fact]
    public async Task TransferChief_TargetUserExistsButIsNotAMemberOfThisGuild_Returns404WithNewChiefNotInGuildDetail()
    {
        // Arrange — chief has a real guild; target is a real user but not a member.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "XferNM");

        var (strangerUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var response = await chiefClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(strangerUserId));

        // Assert — handler pre-check throws NotFoundException(NewChiefNotInGuild) → 404.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.NewChiefNotInGuild, body.Detail);
    }

    [Fact]
    public async Task TransferChief_ChiefTargetsThemself_Returns409WithAlreadyChiefDetail()
    {
        // Arrange — chief has a guild; attempts to transfer to themself.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "XferSlf");

        // Act
        var response = await chiefClient.PutAsJsonAsync(
            TransferChiefUrl(guild.Id),
            new TransferChiefRequestDto(chiefUserId));

        // Assert — GuildConflictDomainException translated to ConflictException → 409.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildDomainErrors.AlreadyChief, body.Detail);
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

    private static string TransferChiefUrl(Guid guildId) => $"{TestConstants.Urls.GuildsBase}/{guildId}/chief";

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
