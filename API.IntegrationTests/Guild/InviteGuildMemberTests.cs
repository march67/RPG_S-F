namespace BackBase.API.IntegrationTests.Guild;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

// Coverage of POST /api/guilds/{guildId}/members (#1014 — invite by pseudo).
//
// The invite body is now { "pseudo": "<character name>" }. The handler resolves
// pseudo -> Character.NormalizedName -> Character.UserId, so the invited player MUST own a
// Character or the resolution 404s. Every test is self-contained: it registers its own users,
// creates the required characters, and builds its own guild from scratch.
//
// Handler check order (asserted across the error tests): guild 404 -> chief 403 -> pseudo 404 ->
// already-in-a-guild 409.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class InviteGuildMemberTests : IntegrationTestBase
{
    public InviteGuildMemberTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Invite_ByChiefUsingPseudo_ReturnsCreatedWithMemberBodyAndLocationHeader()
    {
        // Arrange — chief creates a guild; target owns a character with a known pseudo.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Invite01");

        var (targetUserId, _, targetPseudo) = await RegisterUserWithCharacterAsync();

        // Act
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(targetPseudo));

        // Assert — status + Location header points at the guild resource.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.EndsWith(
            $"/api/guilds/{guild.Id}",
            response.Headers.Location!.ToString(),
            StringComparison.OrdinalIgnoreCase);

        // Assert — body is the new membership as Member, resolved to the target's userId.
        var body = await response.Content.ReadFromJsonAsync<GuildMemberResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.MembershipId);
        Assert.Equal(targetUserId, body.UserId);
        Assert.Equal(GuildRole.Member, body.Role);
        Assert.NotEqual(default, body.JoinedAt);

        // Assert — member is effectively added; re-fetch the guild to prove it.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Equal(2, refreshed.Members.Count);
        var newMembership = refreshed.Members.Single(m => m.UserId == targetUserId);
        Assert.Equal(GuildRole.Member, newMembership.Role);
        Assert.Contains(refreshed.Members, m => m.UserId == chiefUserId && m.Role == GuildRole.Chief);
    }

    [Fact]
    public async Task Invite_TwoDistinctPseudos_BothVisibleInMemberListAsMembers()
    {
        // Arrange — chief plus two distinct targets, each with their own character.
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Invite02");

        var (target1, _, pseudo1) = await RegisterUserWithCharacterAsync();
        var (target2, _, pseudo2) = await RegisterUserWithCharacterAsync();

        // Act
        var response1 = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(pseudo1));
        var response2 = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(pseudo2));

        // Assert — both invites succeed
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, response2.StatusCode);

        // Assert — both listed as Member in the guild.
        var refreshed = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Equal(3, refreshed.Members.Count);
        Assert.Equal(GuildRole.Chief, refreshed.Members.Single(m => m.UserId == chiefUserId).Role);
        Assert.Equal(GuildRole.Member, refreshed.Members.Single(m => m.UserId == target1).Role);
        Assert.Equal(GuildRole.Member, refreshed.Members.Single(m => m.UserId == target2).Role);
    }

    [Fact]
    public async Task Invite_WithEmptyPseudo_Returns400WithValidationError()
    {
        // Arrange
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Invite03");

        // Act — empty pseudo fails NotEmpty before any handler logic runs.
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(string.Empty));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains(PseudoField, body.Errors.Keys);
    }

    [Fact]
    public async Task Invite_WithTooShortPseudo_Returns400WithValidationError()
    {
        // Arrange
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Invite04");

        // Act — 2 chars is below CharacterConstants.MinNameLength (3).
        var tooShort = new string('a', CharacterConstants.MinNameLength - 1);
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(tooShort));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains(PseudoField, body.Errors.Keys);
    }

    [Fact]
    public async Task Invite_WithTooLongPseudo_Returns400WithValidationError()
    {
        // Arrange
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Invite05");

        // Act — 17 chars exceeds CharacterConstants.MaxNameLength (16).
        var tooLong = new string('a', CharacterConstants.MaxNameLength + 1);
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(tooLong));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains(PseudoField, body.Errors.Keys);
    }

    [Fact]
    public async Task Invite_WithoutAuthToken_Returns401()
    {
        // Act — no Authorization header on the shared Client.
        var response = await Client.PostAsJsonAsync(
            InviteUrl(Guid.NewGuid()),
            new InviteGuildMemberRequestDto(UniquePseudo()));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Invite_ByNonChiefMemberOfGuild_Returns403Forbidden()
    {
        // Arrange — chief creates guild and invites a user (with character) as a regular member.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "InvNoChf");

        var (_, memberClient, memberPseudo) = await RegisterUserWithCharacterAsync();
        var addMember = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(memberPseudo));
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);

        // Third-party target with a character.
        var (_, _, thirdPseudo) = await RegisterUserWithCharacterAsync();

        // Act — the regular member tries to invite the third target. EnsureIsChief throws first.
        var response = await memberClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(thirdPseudo));

        // Assert — ForbiddenDomainException translated to ForbiddenException → 403.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task Invite_ByOutsiderNeverJoinedTheGuild_Returns403Forbidden()
    {
        // Arrange — chief creates guild; outsider is a totally unrelated authenticated user.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "InvOut");

        var (_, _, outsiderAccessToken, _) = await RegisterAndLoginUserAsync();
        var outsiderClient = CreateAuthenticatedClient(outsiderAccessToken);
        var (_, _, targetPseudo) = await RegisterUserWithCharacterAsync();

        // Act
        var response = await outsiderClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(targetPseudo));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Forbidden, body.Status);
        Assert.Equal(GuildDomainErrors.CallerNotChief, body.Detail);
    }

    [Fact]
    public async Task Invite_WithNonexistentGuildId_Returns404WithGuildNotFoundDetail()
    {
        // Arrange — caller is authenticated, target owns a character, but the guild never existed.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var (_, _, targetPseudo) = await RegisterUserWithCharacterAsync();

        // Act — random guildId; guild check runs first, before pseudo resolution.
        var response = await client.PostAsJsonAsync(
            InviteUrl(Guid.NewGuid()),
            new InviteGuildMemberRequestDto(targetPseudo));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.GuildNotFound, body.Detail);
    }

    [Fact]
    public async Task Invite_WithNonexistentPseudo_Returns404WithTargetUserNotFoundDetail()
    {
        // Arrange — real guild, but the pseudo matches no character in the database.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "InvNoUsr");

        // Act — a valid-length pseudo that nobody owns.
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(UniquePseudo()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(GuildErrorMessages.TargetUserNotFound, body.Detail);
    }

    [Fact]
    public async Task Invite_WhenTargetIsAlreadyInAnotherGuild_Returns409Conflict()
    {
        // Arrange — target owns a character AND founded their own guild.
        var (_, targetClient, targetPseudo) = await RegisterUserWithCharacterAsync();
        var otherGuild = await CreateGuildAsync(targetClient, "OtherGl");

        // A different chief creates a fresh guild that will attempt the invite by pseudo.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "InvOther");

        // Act
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(targetPseudo));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildErrorMessages.TargetUserAlreadyInGuild, body.Detail);
        _ = otherGuild;
    }

    [Fact]
    public async Task Invite_WhenTargetIsAlreadyInThisSameGuild_Returns409Conflict()
    {
        // Arrange — chief invites a target; then tries to invite the same pseudo again.
        var (_, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "InvDup");

        var (_, _, targetPseudo) = await RegisterUserWithCharacterAsync();

        var first = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(targetPseudo));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // Act — re-invite the exact same target.
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(targetPseudo));

        // Assert — IsUserInAnyGuildAsync short-circuits to 409.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildErrorMessages.TargetUserAlreadyInGuild, body.Detail);
    }

    [Fact]
    public async Task Invite_WhenGuildIsFull_Returns409Conflict()
    {
        // Arrange — chief creates guild, seeded up to 20 total members (chief + 19).
        var (chiefUserId, _, chiefAccessToken, _) = await RegisterAndLoginUserAsync();
        var chiefClient = CreateAuthenticatedClient(chiefAccessToken);
        var guild = await CreateGuildAsync(chiefClient, "Full");

        await FillGuildWithMembersAsync(guild.Id, chiefUserId, GuildConstants.MaxMembers - 1);

        // Sanity check — guild is at capacity before the act.
        var beforeInvite = await FetchGuildAsync(chiefClient, guild.Id);
        Assert.Equal(GuildConstants.MaxMembers, beforeInvite.Members.Count);

        // Extra target owns a character (guild-less), so the pseudo resolves before AddMember 409s.
        var (_, _, extraPseudo) = await RegisterUserWithCharacterAsync();

        // Act — one more invite tips it over the domain member cap.
        var response = await chiefClient.PostAsJsonAsync(
            InviteUrl(guild.Id),
            new InviteGuildMemberRequestDto(extraPseudo));

        // Assert — GuildConflictDomainException is translated to ConflictException → 409.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.Conflict, body.Status);
        Assert.Equal(GuildDomainErrors.GuildFull, body.Detail);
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

    // Seeds `count` additional members into the guild through the domain layer.
    // The FK on GuildMemberships.UserId → AspNetUsers forces us to register real users first.
    private async Task FillGuildWithMembersAsync(Guid guildId, Guid chiefUserId, int count)
    {
        var newUserIds = new List<Guid>(count);
        for (var i = 0; i < count; i++)
        {
            var (userId, _, _, _) = await RegisterAndLoginUserAsync();
            newUserIds.Add(userId);
        }

        using var scope = Factory.Services.CreateScope();
        var guildRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var guild = await guildRepository.GetByIdWithMembersAsync(guildId)
            ?? throw new InvalidOperationException("Seed helper: guild not found.");

        var now = DateTime.UtcNow;
        foreach (var userId in newUserIds)
        {
            guild.AddMember(chiefUserId, userId, now);
        }

        await unitOfWork.SaveChangesAsync();
    }

    private static string InviteUrl(Guid guildId) => $"{TestConstants.Urls.GuildsBase}/{guildId}/members";

    // The FluentValidation rule is RuleFor(x => x.Pseudo) → error key "Pseudo".
    private const string PseudoField = "Pseudo";

    // 3..16 chars, unique — a valid-length pseudo that nobody owns unless explicitly created.
    private static string UniquePseudo() => $"Inv{Guid.NewGuid().ToString("N")[..8]}";

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
