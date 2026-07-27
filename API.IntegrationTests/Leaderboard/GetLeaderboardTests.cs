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

// Deterministic coverage of GET /api/leaderboard?window=N (#132).
//
// The leaderboard ranks EVERY character in the database purely by (Elo DESC, Id ASC) and returns a
// window centred on the caller. Because the integration "Integration" collection shares one database
// across all test classes (and runs strictly sequentially), every test here first WIPES the Characters
// table so the global ranking is fully under its own control, then seeds an exact, known cohort with
// fixed Elo values and fixed GUIDs. This makes callerRank, entry order and per-entry rank stamping
// exactly assertable -- no random data, no reliance on other tests' state.
//
// GUIDs are minted as 0000...00NN. PostgreSQL orders the uuid type byte-wise, so a larger trailing
// number sorts AFTER a smaller one; the repository's (Elo DESC, Id ASC) tie-break therefore orders
// equal-Elo characters by ascending trailing number, which the tie-break test asserts directly.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetLeaderboardTests : IntegrationTestBase
{
    public GetLeaderboardTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetLeaderboard_CallerInMiddle_Returns200WithCenteredWindowAndContiguousRanks()
    {
        // Arrange -- 7 characters, distinct descending Elo, window = 2.
        // Ranks: 1..7. Caller is rank 4 (middle). Window = 2 -> 2 above + self + 2 below = ranks 2..6.
        await ResetCharactersAsync();
        const int window = 2;
        var caller = await SeedCallerAsync(name: "Mid", elo: 400, level: 40, idSuffix: 4);
        await SeedOtherAsync(name: "P1", elo: 700, level: 70, idSuffix: 1);
        await SeedOtherAsync(name: "P2", elo: 600, level: 60, idSuffix: 2);
        await SeedOtherAsync(name: "P3", elo: 500, level: 50, idSuffix: 3);
        await SeedOtherAsync(name: "P5", elo: 300, level: 30, idSuffix: 5);
        await SeedOtherAsync(name: "P6", elo: 200, level: 20, idSuffix: 6);
        await SeedOtherAsync(name: "P7", elo: 100, level: 10, idSuffix: 7);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(window));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(4, body.CallerRank);
        Assert.Equal(window, body.Window);

        // Exactly 2 above + self + 2 below = 5 entries, ranks 2..6 contiguous, ordered by Elo desc.
        Assert.Equal(5, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 2, name: "P2", level: 60, elo: 600, isCaller: false);
        AssertEntry(body.Entries[1], rank: 3, name: "P3", level: 50, elo: 500, isCaller: false);
        AssertEntry(body.Entries[2], rank: 4, name: "Mid", level: 40, elo: 400, isCaller: true);
        AssertEntry(body.Entries[3], rank: 5, name: "P5", level: 30, elo: 300, isCaller: false);
        AssertEntry(body.Entries[4], rank: 6, name: "P6", level: 20, elo: 200, isCaller: false);

        // isCaller is true on exactly one entry -- the caller.
        Assert.Equal(1, body.Entries.Count(e => e.IsCaller));
        Assert.Equal(caller.CharacterId, body.Entries.Single(e => e.IsCaller).CharacterId);
    }

    [Fact]
    public async Task GetLeaderboard_CallerIsRankOne_Returns200WithNoEntriesAbove()
    {
        // Arrange -- caller has the single highest Elo. callerRank = 1, nothing above.
        await ResetCharactersAsync();
        const int window = 3;
        var caller = await SeedCallerAsync(name: "Top", elo: 900, level: 90, idSuffix: 1);
        await SeedOtherAsync(name: "B1", elo: 500, level: 50, idSuffix: 2);
        await SeedOtherAsync(name: "B2", elo: 400, level: 40, idSuffix: 3);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(window));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(1, body.CallerRank);
        Assert.Equal(window, body.Window);

        // Self first (rank 1), then the two below. No entry sits above the caller.
        Assert.Equal(3, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 1, name: "Top", level: 90, elo: 900, isCaller: true);
        AssertEntry(body.Entries[1], rank: 2, name: "B1", level: 50, elo: 500, isCaller: false);
        AssertEntry(body.Entries[2], rank: 3, name: "B2", level: 40, elo: 400, isCaller: false);
        Assert.True(body.Entries[0].IsCaller);
    }

    [Fact]
    public async Task GetLeaderboard_CallerIsLast_Returns200WithNoEntriesBelow()
    {
        // Arrange -- caller has the single lowest Elo. callerRank = 3 (total players), nothing below.
        await ResetCharactersAsync();
        const int window = 5;
        await SeedOtherAsync(name: "A1", elo: 900, level: 90, idSuffix: 1);
        await SeedOtherAsync(name: "A2", elo: 800, level: 80, idSuffix: 2);
        var caller = await SeedCallerAsync(name: "Last", elo: 700, level: 70, idSuffix: 3);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(window));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(3, body.CallerRank);
        Assert.Equal(window, body.Window);

        // The two above + self, caller last. No entry after the caller.
        Assert.Equal(3, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 1, name: "A1", level: 90, elo: 900, isCaller: false);
        AssertEntry(body.Entries[1], rank: 2, name: "A2", level: 80, elo: 800, isCaller: false);
        AssertEntry(body.Entries[2], rank: 3, name: "Last", level: 70, elo: 700, isCaller: true);
        Assert.True(body.Entries[^1].IsCaller);
    }

    [Fact]
    public async Task GetLeaderboard_CallerIsOnlyCharacter_Returns200WithSingleSelfEntry()
    {
        // Arrange -- the caller is the only character in the entire database.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync(name: "Solo", elo: 250, level: 25, idSuffix: 1);

        // Act -- omit window (default 30); only one player exists.
        var response = await caller.Client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(1, body.CallerRank);
        Assert.Equal(LeaderboardConstants.DefaultWindow, body.Window);

        var entry = Assert.Single(body.Entries);
        AssertEntry(entry, rank: 1, name: "Solo", level: 25, elo: 250, isCaller: true);
        Assert.Equal(caller.CharacterId, entry.CharacterId);
    }

    [Fact]
    public async Task GetLeaderboard_TotalPlayersBelowWindow_Returns200WithFullSet()
    {
        // Arrange -- 4 players total, window = 10 (far larger). The full set comes back, caller flagged.
        await ResetCharactersAsync();
        const int window = 10;
        await SeedOtherAsync(name: "F1", elo: 800, level: 80, idSuffix: 1);
        var caller = await SeedCallerAsync(name: "F2", elo: 600, level: 60, idSuffix: 2);
        await SeedOtherAsync(name: "F3", elo: 400, level: 40, idSuffix: 3);
        await SeedOtherAsync(name: "F4", elo: 200, level: 20, idSuffix: 4);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(window));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(2, body.CallerRank);
        Assert.Equal(window, body.Window);

        // All four players returned, contiguous ranks 1..4, caller flagged at rank 2.
        Assert.Equal(4, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 1, name: "F1", level: 80, elo: 800, isCaller: false);
        AssertEntry(body.Entries[1], rank: 2, name: "F2", level: 60, elo: 600, isCaller: true);
        AssertEntry(body.Entries[2], rank: 3, name: "F3", level: 40, elo: 400, isCaller: false);
        AssertEntry(body.Entries[3], rank: 4, name: "F4", level: 20, elo: 200, isCaller: false);
        Assert.Equal(1, body.Entries.Count(e => e.IsCaller));
    }

    [Fact]
    public async Task GetLeaderboard_AllSameElo_Returns200WithStableIdTieBreak()
    {
        // Arrange -- 5 characters ALL at Elo 0 (the big new-player tie cluster). Ordering must be stable
        // by Id ASC. GUIDs 0000...01..05 sort that way in Postgres, so ranks follow the trailing number.
        // The caller (idSuffix 3) therefore lands at rank 3 inside the cluster. Window 4 covers everyone.
        await ResetCharactersAsync();
        const int window = 4;
        await SeedOtherAsync(name: "T1", elo: 0, level: 11, idSuffix: 1);
        await SeedOtherAsync(name: "T2", elo: 0, level: 12, idSuffix: 2);
        var caller = await SeedCallerAsync(name: "T3", elo: 0, level: 13, idSuffix: 3);
        await SeedOtherAsync(name: "T4", elo: 0, level: 14, idSuffix: 4);
        await SeedOtherAsync(name: "T5", elo: 0, level: 15, idSuffix: 5);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(window));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(3, body.CallerRank);
        Assert.Equal(window, body.Window);

        // Ranks are distinct and contiguous 1..5 despite all Elos being equal; order is Id ASC.
        Assert.Equal(5, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 1, name: "T1", level: 11, elo: 0, isCaller: false);
        AssertEntry(body.Entries[1], rank: 2, name: "T2", level: 12, elo: 0, isCaller: false);
        AssertEntry(body.Entries[2], rank: 3, name: "T3", level: 13, elo: 0, isCaller: true);
        AssertEntry(body.Entries[3], rank: 4, name: "T4", level: 14, elo: 0, isCaller: false);
        AssertEntry(body.Entries[4], rank: 5, name: "T5", level: 15, elo: 0, isCaller: false);

        var ranks = body.Entries.Select(e => e.Rank).ToList();
        Assert.Equal(ranks.Distinct().Count(), ranks.Count);
    }

    [Fact]
    public async Task GetLeaderboard_WindowAboveMax_Returns200ClampedToMaxWindow()
    {
        // Arrange -- request a huge window (1000). The handler clamps it to MaxWindow (50) and NEVER 400s.
        // Seed MaxWindow above + self + MaxWindow below = 101 characters, caller dead centre at rank 51.
        // A correct clamp returns at most 50 above and 50 below; an unclamped one would try to return all 100.
        await ResetCharactersAsync();
        const int requestedWindow = 1000;
        var caller = await SeedCenteredCohortAsync(LeaderboardConstants.MaxWindow);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(requestedWindow));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);

        // Window in the response reflects the CLAMPED value, not the requested 1000.
        Assert.Equal(LeaderboardConstants.MaxWindow, body.Window);
        Assert.Equal(LeaderboardConstants.MaxWindow + 1, body.CallerRank);

        // At most MaxWindow above + self + MaxWindow below.
        Assert.Equal((2 * LeaderboardConstants.MaxWindow) + 1, body.Entries.Count);
        Assert.True(body.Entries.Single(e => e.IsCaller).Rank == body.CallerRank);
        AssertContiguousDescending(body);
    }

    [Fact]
    public async Task GetLeaderboard_WindowZeroOrNegative_Returns200ClampedToMinWindow()
    {
        // Arrange -- window <= 0 clamps up to MinWindow (1): 1 above + self + 1 below = 3 entries.
        await ResetCharactersAsync();
        const int nonPositiveWindow = 0;
        await SeedOtherAsync(name: "Z1", elo: 900, level: 90, idSuffix: 1);
        await SeedOtherAsync(name: "Z2", elo: 800, level: 80, idSuffix: 2);
        var caller = await SeedCallerAsync(name: "ZMid", elo: 700, level: 70, idSuffix: 3);
        await SeedOtherAsync(name: "Z4", elo: 600, level: 60, idSuffix: 4);
        await SeedOtherAsync(name: "Z5", elo: 500, level: 50, idSuffix: 5);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.LeaderboardWithWindow(nonPositiveWindow));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(LeaderboardConstants.MinWindow, body.Window);
        Assert.Equal(3, body.CallerRank);

        // 1 above + self + 1 below = exactly 3 entries (ranks 2..4).
        Assert.Equal(3, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 2, name: "Z2", level: 80, elo: 800, isCaller: false);
        AssertEntry(body.Entries[1], rank: 3, name: "ZMid", level: 70, elo: 700, isCaller: true);
        AssertEntry(body.Entries[2], rank: 4, name: "Z4", level: 60, elo: 600, isCaller: false);
    }

    [Fact]
    public async Task GetLeaderboard_WindowOmitted_Returns200WithDefaultWindow()
    {
        // Arrange -- no window query param. The handler uses DefaultWindow (30). Seed a small cohort so the
        // returned window reports 30 even though far fewer entries come back.
        await ResetCharactersAsync();
        await SeedOtherAsync(name: "D1", elo: 800, level: 80, idSuffix: 1);
        var caller = await SeedCallerAsync(name: "D2", elo: 600, level: 60, idSuffix: 2);
        await SeedOtherAsync(name: "D3", elo: 400, level: 40, idSuffix: 3);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(LeaderboardConstants.DefaultWindow, body.Window);
        Assert.Equal(2, body.CallerRank);
        Assert.Equal(3, body.Entries.Count);
        AssertEntry(body.Entries[0], rank: 1, name: "D1", level: 80, elo: 800, isCaller: false);
        AssertEntry(body.Entries[1], rank: 2, name: "D2", level: 60, elo: 600, isCaller: true);
        AssertEntry(body.Entries[2], rank: 3, name: "D3", level: 40, elo: 400, isCaller: false);
    }

    [Fact]
    public async Task GetLeaderboard_NoToken_Returns401()
    {
        // Act -- anonymous request (no Authorization header), default client.
        var response = await Client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert -- JWT middleware rejects before reaching the controller.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetLeaderboard_InvalidToken_Returns401()
    {
        // Arrange -- a structurally bogus bearer token.
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");

        // Act
        var response = await client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetLeaderboard_AuthenticatedUserWithoutCharacter_Returns404()
    {
        // Arrange -- a real, authenticated user who never created a character.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task GetLeaderboard_CallerWithoutGuild_Returns200WithNullGuildFields()
    {
        // Arrange -- nobody in this cohort belongs to a guild, so every entry must report null guild fields.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync(name: "NoGuild", elo: 500, level: 50, idSuffix: 1);
        await SeedOtherAsync(name: "Bystander", elo: 300, level: 30, idSuffix: 2);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);

        var callerEntry = body.Entries.Single(e => e.IsCaller);
        Assert.Null(callerEntry.GuildId);
        Assert.Null(callerEntry.GuildName);

        // Every entry in a guild-less cohort carries null guild fields.
        Assert.All(body.Entries, e =>
        {
            Assert.Null(e.GuildId);
            Assert.Null(e.GuildName);
        });
    }

    [Fact]
    public async Task GetLeaderboard_CallerWithGuild_Returns200WithGuildFieldsPopulated()
    {
        // Arrange -- caller founds a guild (becoming its chief member); the enrichment must surface the real
        // guildId/guildName on the caller's entry while a guild-less peer still reports null fields.
        await ResetCharactersAsync();
        var caller = await SeedCallerAsync(name: "InGuild", elo: 500, level: 50, idSuffix: 1);
        await SeedOtherAsync(name: "Loner", elo: 300, level: 30, idSuffix: 2);

        var guild = await CreateGuildAsync(caller.Client);

        // Act
        var response = await caller.Client.GetAsync(TestConstants.Urls.Leaderboard);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LeaderboardResponseDto>(JsonOptions);
        Assert.NotNull(body);

        // Caller's guild membership is reflected, values coherent with the created guild.
        var callerEntry = body.Entries.Single(e => e.IsCaller);
        Assert.Equal(guild.Id, callerEntry.GuildId);
        Assert.Equal(guild.Name, callerEntry.GuildName);

        // The guild-less peer stays null -- enrichment is per-player, not global.
        var otherEntry = body.Entries.Single(e => e.Name == "Loner");
        Assert.Null(otherEntry.GuildId);
        Assert.Null(otherEntry.GuildName);
    }

    // ----- helpers -----

    private async Task<GuildResponseDto> CreateGuildAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto($"Gld{Guid.NewGuid().ToString("N")[..8]}", null));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(body);
        return body!;
    }

    private static void AssertEntry(
        LeaderboardEntryResponseDto entry, int rank, string name, int level, int elo, bool isCaller)
    {
        Assert.Equal(rank, entry.Rank);
        Assert.Equal(name, entry.Name);
        Assert.Equal(level, entry.Level);
        Assert.Equal(elo, entry.Elo);
        Assert.Equal(isCaller, entry.IsCaller);
    }

    private static void AssertContiguousDescending(LeaderboardResponseDto body)
    {
        for (var i = 0; i < body.Entries.Count; i++)
        {
            if (i > 0)
            {
                Assert.Equal(body.Entries[i - 1].Rank + 1, body.Entries[i].Rank);
                Assert.True(body.Entries[i - 1].Elo >= body.Entries[i].Elo);
            }
        }
    }

    // Builds 2*half + 1 characters with strictly descending Elo so the caller sits exactly in the middle
    // (rank half+1). Elo = 100000 - idSuffix guarantees a unique, monotonically descending value and the
    // GUID trailing number matches Elo order, so there is never an ambiguous tie.
    private async Task<SeededCaller> SeedCenteredCohortAsync(int half)
    {
        var total = (2 * half) + 1;
        var callerSuffix = half + 1;
        SeededCaller? caller = null;

        for (var suffix = 1; suffix <= total; suffix++)
        {
            var elo = 100_000 - suffix;
            if (suffix == callerSuffix)
            {
                caller = await SeedCallerAsync(name: $"C{suffix}", elo: elo, level: 50, idSuffix: suffix);
            }
            else
            {
                await SeedOtherAsync(name: $"C{suffix}", elo: elo, level: 50, idSuffix: suffix);
            }
        }

        return caller!;
    }

    private async Task<SeededCaller> SeedCallerAsync(string name, int elo, int level, int idSuffix)
    {
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var characterId = BuildOrderedId(idSuffix);
        await InsertCharacterAsync(characterId, userId, name, elo, level);
        return new SeededCaller(CreateAuthenticatedClient(accessToken), characterId);
    }

    private async Task SeedOtherAsync(string name, int elo, int level, int idSuffix)
    {
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var characterId = BuildOrderedId(idSuffix);
        await InsertCharacterAsync(characterId, userId, name, elo, level);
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

    private sealed record SeededCaller(HttpClient Client, Guid CharacterId);
}
