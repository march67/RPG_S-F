namespace BackBase.API.IntegrationTests.Admin;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class AdminPlayersListTests : IntegrationTestBase
{
    private const string PlayersUrl = "/api/admin/players";

    public AdminPlayersListTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    private static string PlayersUrlWith(int? page = null, int? pageSize = null, string? search = null)
    {
        var query = new List<string>();
        if (page is not null) query.Add($"page={page}");
        if (pageSize is not null) query.Add($"pageSize={pageSize}");
        if (search is not null) query.Add($"search={Uri.EscapeDataString(search)}");
        return query.Count == 0 ? PlayersUrl : $"{PlayersUrl}?{string.Join("&", query)}";
    }

    [Fact]
    public async Task GetPlayers_AdminAuthenticated_Returns200WithEnvelopeAndItems()
    {
        // Arrange — admin caller plus one player who owns a character.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (playerUserId, _, playerToken, _) = await RegisterAndLoginUserAsync();
        var playerClient = CreateAuthenticatedClient(playerToken);
        var character = await CreateCharacterAsync(playerClient, CharacterClass.Warrior);

        // Act
        var response = await adminClient.GetAsync(PlayersUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(PaginationConstants.DefaultPage, body.Page);
        Assert.Equal(PaginationConstants.DefaultPageSize, body.PageSize);
        Assert.True(body.TotalCount >= 2);
        Assert.NotEmpty(body.Items);

        var playerRow = body.Items.SingleOrDefault(i => i.UserId == playerUserId);
        Assert.NotNull(playerRow);
        Assert.Equal(character.Name, playerRow.Name);
        Assert.Equal(1, playerRow.Level);
        Assert.Equal(AppRoles.Member, playerRow.RoleName);
    }

    [Fact]
    public async Task GetPlayers_MoreThanOnePage_PaginatesWithHasNextPageAndTotalCount()
    {
        // Arrange — fresh admin, then create > pageSize characters so two pages exist.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        const int pageSize = 10;
        const int createdPlayers = 12;
        const string namePrefix = "Pager";
        var createdUserIds = new List<Guid>();
        for (var i = 0; i < createdPlayers; i++)
        {
            var (userId, _, token, _) = await RegisterAndLoginUserAsync();
            var client = CreateAuthenticatedClient(token);
            await CreateCharacterAsync(client, CharacterClass.Warrior, $"{namePrefix}{i:D2}");
            createdUserIds.Add(userId);
        }

        // Act — only this batch matters; filter by the shared prefix to make assertions deterministic.
        var page1 = await adminClient.GetFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(
            PlayersUrlWith(page: 1, pageSize: pageSize, search: namePrefix), JsonOptions);
        var page2 = await adminClient.GetFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(
            PlayersUrlWith(page: 2, pageSize: pageSize, search: namePrefix), JsonOptions);

        // Assert — page 1 full, page 2 holds the remainder.
        Assert.NotNull(page1);
        Assert.Equal(createdPlayers, page1.TotalCount);
        Assert.Equal(pageSize, page1.Items.Count);
        Assert.True(page1.HasNextPage);

        Assert.NotNull(page2);
        Assert.Equal(createdPlayers, page2.TotalCount);
        Assert.Equal(createdPlayers - pageSize, page2.Items.Count);
        Assert.False(page2.HasNextPage);

        var pagedIds = page1.Items.Concat(page2.Items).Select(i => i.UserId).ToHashSet();
        Assert.All(createdUserIds, id => Assert.Contains(id, pagedIds));
    }

    [Fact]
    public async Task GetPlayers_SearchSubstringCaseInsensitive_MatchesMiddleAndExcludesNonMatch()
    {
        // Arrange — "Chiron" contains "ir"; "Goblin" does not.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (matchUserId, _, matchToken, _) = await RegisterAndLoginUserAsync();
        var matchClient = CreateAuthenticatedClient(matchToken);
        await CreateCharacterAsync(matchClient, CharacterClass.Warrior, "Chiron");

        var (nonMatchUserId, _, nonMatchToken, _) = await RegisterAndLoginUserAsync();
        var nonMatchClient = CreateAuthenticatedClient(nonMatchToken);
        await CreateCharacterAsync(nonMatchClient, CharacterClass.Warrior, "Goblin");

        // Act — lowercase search against an uppercase-normalized middle substring.
        var body = await adminClient.GetFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(
            PlayersUrlWith(search: "ir"), JsonOptions);

        // Assert
        Assert.NotNull(body);
        var matchRow = body.Items.SingleOrDefault(i => i.UserId == matchUserId);
        Assert.NotNull(matchRow);
        Assert.Equal("Chiron", matchRow.Name);
        Assert.DoesNotContain(body.Items, i => i.UserId == nonMatchUserId);
    }

    [Fact]
    public async Task GetPlayers_NoSearch_IncludesAccountWithoutCharacterAsNullNameAndLevel()
    {
        // Arrange — a user who never created a character (LEFT JOIN row).
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (characterlessUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act — page through to find the characterless account (no search keeps it in results).
        var found = await FindUserAcrossPagesAsync(adminClient, characterlessUserId, search: null);

        // Assert
        Assert.NotNull(found);
        Assert.Null(found.Name);
        Assert.Null(found.Level);
        Assert.Equal(AppRoles.Member, found.RoleName);
    }

    [Fact]
    public async Task GetPlayers_WithSearch_ExcludesAccountsWithoutCharacter()
    {
        // Arrange — a characterless account must never match a name search.
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        var (matchUserId, _, matchToken, _) = await RegisterAndLoginUserAsync();
        var matchClient = CreateAuthenticatedClient(matchToken);
        await CreateCharacterAsync(matchClient, CharacterClass.Warrior, "Wizardly");

        var (characterlessUserId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        var body = await adminClient.GetFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(
            PlayersUrlWith(search: "wizard"), JsonOptions);

        // Assert
        Assert.NotNull(body);
        Assert.Contains(body.Items, i => i.UserId == matchUserId);
        Assert.DoesNotContain(body.Items, i => i.UserId == characterlessUserId);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetPlayers_InvalidPagination_Returns400ProblemDetails(int page, int pageSize)
    {
        // Arrange
        var (_, _, adminToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        var adminClient = CreateAuthenticatedClient(adminToken);

        // Act
        var response = await adminClient.GetAsync(PlayersUrlWith(page: page, pageSize: pageSize));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task GetPlayers_NoToken_Returns401()
    {
        // Act
        var response = await Client.GetAsync(PlayersUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetPlayers_NonAdminMember_Returns403()
    {
        // Arrange
        var (_, _, memberToken, _) = await RegisterAndLoginUserAsync();
        var memberClient = CreateAuthenticatedClient(memberToken);

        // Act
        var response = await memberClient.GetAsync(PlayersUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<AdminPlayerResponseDto?> FindUserAcrossPagesAsync(
        HttpClient adminClient,
        Guid userId,
        string? search)
    {
        const int pageSize = 100;
        var page = 1;
        while (true)
        {
            var body = await adminClient.GetFromJsonAsync<PagedResponseDto<AdminPlayerResponseDto>>(
                PlayersUrlWith(page: page, pageSize: pageSize, search: search), JsonOptions);
            Assert.NotNull(body);

            var hit = body.Items.SingleOrDefault(i => i.UserId == userId);
            if (hit is not null) return hit;
            if (!body.HasNextPage) return null;
            page++;
        }
    }
}
