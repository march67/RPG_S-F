namespace BackBase.API.IntegrationTests.Leaderboard;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomainCharacter = BackBase.Domain.Entities.Character;

// Deterministic coverage of GET /api/leaderboard/top?page=N&pageSize=M (#873).
//
// The top-of-ladder leaderboard ranks EVERY character in the database purely by (Elo DESC, Id ASC) and
// returns one offset-paginated slice from the top. rank is the absolute 1-based position (skip+index+1).
// totalCount is clamped to LeaderboardConstants.MaxTopDepth; hasNextPage is Page*PageSize < TotalCount.
//
// The "Integration" collection shares one database across all test classes (and runs strictly
// sequentially), so every test here first WIPES the Characters table, then seeds an exact, known cohort
// with fixed Elo values and fixed GUIDs. This makes rank, entry order and pagination boundaries exactly
// assertable -- no random data, no reliance on other tests' state.
//
// GUIDs are minted as 0000...00NN. PostgreSQL orders the uuid type byte-wise, so a larger trailing
// number sorts AFTER a smaller one; the repository's (Elo DESC, Id ASC) tie-break therefore orders
// equal-Elo characters by ascending trailing number, which the tie-break test asserts directly.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetTopLeaderboardTests : IntegrationTestBase
{
    public GetTopLeaderboardTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetTopLeaderboard_DescendingElo_Returns200RankedFromOneWithAllFields()
    {
        // Arrange -- 4 characters, strictly descending Elo. Top of the ladder, ranks 1..4.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        var c1 = await SeedCharacterAsync(name: "Alpha", elo: 900, level: 90, idSuffix: 1);
        var c2 = await SeedCharacterAsync(name: "Bravo", elo: 700, level: 70, idSuffix: 2);
        var c3 = await SeedCharacterAsync(name: "Charlie", elo: 500, level: 50, idSuffix: 3);
        var c4 = await SeedCharacterAsync(name: "Delta", elo: 300, level: 30, idSuffix: 4);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTop);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Equal(1, body.Page);
        Assert.Equal(LeaderboardConstants.TopDefaultPageSize, body.PageSize);
        Assert.Equal(4, body.TotalCount);
        Assert.False(body.HasNextPage);

        Assert.Equal(4, body.Items.Count);
        AssertEntry(body.Items[0], rank: 1, characterId: c1, name: "Alpha", level: 90, elo: 900);
        AssertEntry(body.Items[1], rank: 2, characterId: c2, name: "Bravo", level: 70, elo: 700);
        AssertEntry(body.Items[2], rank: 3, characterId: c3, name: "Charlie", level: 50, elo: 500);
        AssertEntry(body.Items[3], rank: 4, characterId: c4, name: "Delta", level: 30, elo: 300);
    }

    [Fact]
    public async Task GetTopLeaderboard_EqualElo_Returns200TieBrokenByIdAscending()
    {
        // Arrange -- 3 characters ALL at Elo 0 (the big new-player tie cluster). Ordering must be stable
        // by Id ASC. GUIDs 0000...01..03 sort that way in Postgres, so ranks follow the trailing number.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        var first = await SeedCharacterAsync(name: "TieA", elo: 0, level: 11, idSuffix: 1);
        var second = await SeedCharacterAsync(name: "TieB", elo: 0, level: 12, idSuffix: 2);
        var third = await SeedCharacterAsync(name: "TieC", elo: 0, level: 13, idSuffix: 3);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTop);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);

        Assert.Equal(3, body.Items.Count);
        AssertEntry(body.Items[0], rank: 1, characterId: first, name: "TieA", level: 11, elo: 0);
        AssertEntry(body.Items[1], rank: 2, characterId: second, name: "TieB", level: 12, elo: 0);
        AssertEntry(body.Items[2], rank: 3, characterId: third, name: "TieC", level: 13, elo: 0);

        // Ranks are distinct and contiguous despite all Elos being equal.
        var ids = body.Items.Select(e => e.CharacterId).ToList();
        Assert.Equal(new[] { first, second, third }, ids);
    }

    [Fact]
    public async Task GetTopLeaderboard_Page1_Returns200WithFirstSliceAndHasNextPageTrue()
    {
        // Arrange -- 5 characters, pageSize 2. Page 1 holds ranks 1..2 and more remains below.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        var c1 = await SeedCharacterAsync(name: "P1", elo: 900, level: 90, idSuffix: 1);
        var c2 = await SeedCharacterAsync(name: "P2", elo: 800, level: 80, idSuffix: 2);
        await SeedCharacterAsync(name: "P3", elo: 700, level: 70, idSuffix: 3);
        await SeedCharacterAsync(name: "P4", elo: 600, level: 60, idSuffix: 4);
        await SeedCharacterAsync(name: "P5", elo: 500, level: 50, idSuffix: 5);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTopWith(page: 1, pageSize: 2));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Equal(1, body.Page);
        Assert.Equal(2, body.PageSize);
        Assert.Equal(5, body.TotalCount);
        Assert.True(body.HasNextPage);

        Assert.Equal(2, body.Items.Count);
        AssertEntry(body.Items[0], rank: 1, characterId: c1, name: "P1", level: 90, elo: 900);
        AssertEntry(body.Items[1], rank: 2, characterId: c2, name: "P2", level: 80, elo: 800);
    }

    [Fact]
    public async Task GetTopLeaderboard_Page2_Returns200WithDistinctSliceAndContinuedRank()
    {
        // Arrange -- same 5-character cohort, pageSize 2. Page 2 must hold ranks 3..4, distinct from page 1.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        var c1 = await SeedCharacterAsync(name: "Q1", elo: 900, level: 90, idSuffix: 1);
        var c2 = await SeedCharacterAsync(name: "Q2", elo: 800, level: 80, idSuffix: 2);
        var c3 = await SeedCharacterAsync(name: "Q3", elo: 700, level: 70, idSuffix: 3);
        var c4 = await SeedCharacterAsync(name: "Q4", elo: 600, level: 60, idSuffix: 4);
        await SeedCharacterAsync(name: "Q5", elo: 500, level: 50, idSuffix: 5);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTopWith(page: 2, pageSize: 2));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Equal(2, body.Page);
        Assert.Equal(2, body.PageSize);
        Assert.Equal(5, body.TotalCount);
        Assert.True(body.HasNextPage);

        // rank continues at skip+index+1 = 3, 4 -- no overlap with page 1's ranks 1, 2.
        Assert.Equal(2, body.Items.Count);
        AssertEntry(body.Items[0], rank: 3, characterId: c3, name: "Q3", level: 70, elo: 700);
        AssertEntry(body.Items[1], rank: 4, characterId: c4, name: "Q4", level: 60, elo: 600);

        // Page 2 shares no character with page 1.
        Assert.DoesNotContain(c1, body.Items.Select(e => e.CharacterId));
        Assert.DoesNotContain(c2, body.Items.Select(e => e.CharacterId));
    }

    [Fact]
    public async Task GetTopLeaderboard_LastPage_Returns200WithHasNextPageFalse()
    {
        // Arrange -- 5 characters, pageSize 2. Page 3 is the final page: rank 5 only, nothing remains.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        await SeedCharacterAsync(name: "R1", elo: 900, level: 90, idSuffix: 1);
        await SeedCharacterAsync(name: "R2", elo: 800, level: 80, idSuffix: 2);
        await SeedCharacterAsync(name: "R3", elo: 700, level: 70, idSuffix: 3);
        await SeedCharacterAsync(name: "R4", elo: 600, level: 60, idSuffix: 4);
        var c5 = await SeedCharacterAsync(name: "R5", elo: 500, level: 50, idSuffix: 5);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTopWith(page: 3, pageSize: 2));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Equal(3, body.Page);
        Assert.Equal(2, body.PageSize);
        Assert.Equal(5, body.TotalCount);
        Assert.False(body.HasNextPage);

        var entry = Assert.Single(body.Items);
        AssertEntry(entry, rank: 5, characterId: c5, name: "R5", level: 50, elo: 500);
    }

    [Fact]
    public async Task GetTopLeaderboard_EmptyLadder_Returns200WithEmptyPageNot404()
    {
        // Arrange -- no characters at all. The caller is an authenticated user without a character; the
        // top ladder still returns a valid empty page (this endpoint never 404s).
        await ResetCharactersAsync();
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.LeaderboardTop);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Empty(body.Items);
        Assert.Equal(0, body.TotalCount);
        Assert.Equal(1, body.Page);
        Assert.False(body.HasNextPage);
    }

    [Fact]
    public async Task GetTopLeaderboard_PageBeyondData_Returns200WithEmptyPageNot404()
    {
        // Arrange -- 2 characters but ask for page 5 (well past the data). Valid empty page, not a 404.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync();
        await SeedCharacterAsync(name: "S1", elo: 900, level: 90, idSuffix: 1);
        await SeedCharacterAsync(name: "S2", elo: 800, level: 80, idSuffix: 2);

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTopWith(page: 5, pageSize: 20));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadPageAsync(response);
        Assert.Empty(body.Items);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(5, body.Page);
        Assert.False(body.HasNextPage);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 101)]
    public async Task GetTopLeaderboard_InvalidPagination_Returns400(int page, int pageSize)
    {
        // Arrange -- a valid authenticated caller; only the pagination params are out of bounds.
        // The validator requires page >= 1 and pageSize in [1, 100].
        var caller = await SeedCallerAsync();

        // Act
        var response = await caller.GetAsync(TestConstants.Urls.LeaderboardTopWith(page, pageSize));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.NotEmpty(body.Errors);
    }

    [Fact]
    public async Task GetTopLeaderboard_NoToken_Returns401()
    {
        // Act -- anonymous request (no Authorization header), default client.
        var response = await Client.GetAsync(TestConstants.Urls.LeaderboardTop);

        // Assert -- JWT middleware rejects before reaching the controller.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTopLeaderboard_InvalidToken_Returns401()
    {
        // Arrange -- a structurally bogus bearer token.
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");

        // Act
        var response = await client.GetAsync(TestConstants.Urls.LeaderboardTop);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ----- helpers -----

    private static void AssertEntry(
        LeaderboardTopEntryResponseDto entry, int rank, Guid characterId, string name, int level, int elo)
    {
        Assert.Equal(rank, entry.Rank);
        Assert.Equal(characterId, entry.CharacterId);
        Assert.Equal(name, entry.Name);
        Assert.Equal(level, entry.Level);
        Assert.Equal(elo, entry.Elo);
    }

    private async Task<PagedResponseDto<LeaderboardTopEntryResponseDto>> ReadPageAsync(HttpResponseMessage response)
    {
        var body = await response.Content
            .ReadFromJsonAsync<PagedResponseDto<LeaderboardTopEntryResponseDto>>(JsonOptions);
        Assert.NotNull(body);
        return body!;
    }

    // An authenticated client to drive the endpoint. This user does NOT need a character of its own --
    // the top ladder is global, not caller-centred -- so we never seed a character for it (and it never
    // collides with the cohort's fixed GUIDs).
    private async Task<HttpClient> SeedCallerAsync()
    {
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        return CreateAuthenticatedClient(accessToken);
    }

    private async Task<Guid> SeedCharacterAsync(string name, int elo, int level, int idSuffix)
    {
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var characterId = BuildOrderedId(idSuffix);
        await InsertCharacterAsync(characterId, userId, name, elo, level);
        return characterId;
    }

    // Each test wipes the Characters table first and seeds disjoint names, so the bare name is globally
    // unique at insert time -- no suffixing needed, which keeps names exactly assertable.
    private async Task InsertCharacterAsync(Guid characterId, Guid userId, string name, int elo, int level)
    {
        var normalized = DomainCharacter.NormalizeName(name);

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"Characters\" " +
            "(\"Id\", \"UserId\", \"Name\", \"NormalizedName\", \"Class\", \"Level\", \"Xp\", \"Gold\", " +
            "\"StrengthLevel\", \"AgilityLevel\", \"IntelligenceLevel\", \"CritChanceLevel\", \"Elo\", " +
            "\"Energy\", \"EnergyUpdatedAt\", \"CreatedAt\", \"UpdatedAt\") " +
            "VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10}, {11}, {12}, {13}, {14}, {15}, {16})",
            characterId,
            userId,
            name,
            normalized,
            (int)CharacterClass.Warrior,
            level,
            0L,
            0L,
            1,
            1,
            1,
            1,
            elo,
            60,
            DateTime.UtcNow,
            DateTime.UtcNow,
            DateTime.UtcNow);
    }

    private async Task ResetCharactersAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync("DELETE FROM \"Characters\"");
    }

    // GUID 00000000-0000-0000-0000-0000000000NN -- Postgres orders the uuid type so a larger NN sorts after
    // a smaller one, giving a deterministic Id ASC tie-break that mirrors the trailing number.
    private static Guid BuildOrderedId(int idSuffix)
        => new($"00000000-0000-0000-0000-{idSuffix:D12}");
}
