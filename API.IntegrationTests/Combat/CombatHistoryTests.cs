namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Combat history (#48): write-side log creation by combat handlers + the two read endpoints
// GET /api/combats/{id} (detail, the critical jsonb-projection path) and GET /api/combats (list).
//
// Determinism: every PvP/PvE outcome that is asserted is forced exclusively by an overwhelming
// stat gap (level 50 + attribute level 200 vs level 1 + attribute level 1) -- the same
// guaranteed-win/guaranteed-loss technique PvpEloTests uses -- NEVER by RNG. Tests that only need a
// log to exist (and not a specific Victory/Defeat) accept any decisive/timeout outcome.
//
// Isolation: each test registers brand-new users and creates fresh characters with unique ids. The
// list/detail queries are scoped to the caller's own character, so logs from other tests can never
// leak in. Write-side row-count assertions filter the CombatLogs table by the specific character ids
// created in that test, so they are unaffected by rows written by other (sequential) tests.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CombatHistoryTests : IntegrationTestBase
{
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;

    // Seeded enemies (Infrastructure/Data/Configurations/EnemyConfiguration.cs HasData).
    private static readonly Guid SeededEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid SeededDefenderEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    public CombatHistoryTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    // ----------------------------------------------------------------------------------------------
    // WRITE SIDE
    // ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Post_PveCombat_WritesExactlyOneLogForPlayer_FromPlayerPerspective()
    {
        // Arrange -- overwhelming player guarantees a Victory; the row is the player's own log.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);
        await MakeOverwhelmingAsync(character.Id);

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var combat = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(combat);
        Assert.Equal(CombatOutcome.AttackerWins, combat.Outcome);

        // Assert -- exactly ONE log for this character, PvE, attacker, no opponent character, monster set.
        var logs = await GetLogsForCharacterAsync(character.Id);
        var log = Assert.Single(logs);
        Assert.Equal(CombatType.Pve, log.CombatType);
        Assert.True(log.IsAttacker);
        Assert.Null(log.OpponentCharacterId);
        Assert.Equal(SeededEnemyId, log.MonsterId);
        Assert.Equal(CombatLogOutcome.Victory, log.Outcome);
        Assert.Equal(0, log.ExperienceGained);
        Assert.Equal(0, log.GoldGained);
        Assert.True(log.TotalTurns > 0);
        Assert.Equal(log.TotalTurns, log.Turns.Count);
    }

    [Fact]
    public async Task Post_PvpCombat_WritesExactlyTwoMirroredLogs_WithSnapshotsAndSharedTurns()
    {
        // Arrange -- overwhelming attacker beats a weak defender -> attacker Victory / defender Defeat.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var combat = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(combat);
        Assert.Equal(CombatOutcome.AttackerWins, combat.Outcome);

        // Assert -- one row for the attacker (IsAttacker=true) and one for the defender (IsAttacker=false).
        var attackerLog = Assert.Single(await GetLogsForCharacterAsync(attacker.CharacterId));
        var defenderLog = Assert.Single(await GetLogsForCharacterAsync(defender.CharacterId));

        Assert.Equal(CombatType.Pvp, attackerLog.CombatType);
        Assert.True(attackerLog.IsAttacker);
        Assert.Equal(defender.CharacterId, attackerLog.OpponentCharacterId);
        Assert.Equal(defender.Name, attackerLog.OpponentName);
        Assert.Null(attackerLog.MonsterId);
        Assert.Equal(CombatLogOutcome.Victory, attackerLog.Outcome);

        Assert.Equal(CombatType.Pvp, defenderLog.CombatType);
        Assert.False(defenderLog.IsAttacker);
        Assert.Equal(attacker.CharacterId, defenderLog.OpponentCharacterId);
        Assert.Equal(attacker.Name, defenderLog.OpponentName);
        Assert.Null(defenderLog.MonsterId);

        // Mirrored outcome: attacker Victory <=> defender Defeat.
        Assert.Equal(CombatLogOutcome.Defeat, defenderLog.Outcome);

        // Shared turn data: identical turn count on both perspectives.
        Assert.True(attackerLog.TotalTurns > 0);
        Assert.Equal(attackerLog.TotalTurns, defenderLog.TotalTurns);
    }

    [Fact]
    public async Task Post_SimulationCombat_WritesNoLogs()
    {
        // Arrange -- enemy-vs-enemy simulation has no owning character, so nothing is logged.
        var adminClient = await CreateAdminClientAsync();
        var countBefore = await CountAllLogsAsync();

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(SeededEnemyId, SeededDefenderEnemyId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Assert -- the total row count is unchanged.
        Assert.Equal(countBefore, await CountAllLogsAsync());
    }

    [Fact]
    public async Task Post_TesterGeneratedEnemyCombat_WritesNoLogs()
    {
        // Arrange -- the tester generated-enemy combat is a throwaway simulation; it persists nothing.
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        // Act
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGeneratedEnemyCombat,
            new StartTestGeneratedEnemyCombatRequestDto(QuestRank.C, 10));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Assert -- no log for this character.
        Assert.Empty(await GetLogsForCharacterAsync(character.Id));
    }

    // ----------------------------------------------------------------------------------------------
    // READ SIDE -- DETAIL (GET /api/combats/{id})  -- the critical jsonb-projection path
    // ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Get_CombatLogById_Owner_Returns200WithDeserializedTurns()
    {
        // Arrange -- create a real PvE combat, then fetch the log id from the list.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);
        await MakeOverwhelmingAsync(character.Id);

        var combatResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));
        Assert.Equal(HttpStatusCode.Created, combatResponse.StatusCode);
        var combat = await combatResponse.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(combat);

        var logId = Assert.Single(await GetLogsForCharacterAsync(character.Id)).Id;

        // Act -- the critical path: turns must deserialize back out of the jsonb column.
        var response = await client.GetAsync($"{TestConstants.Urls.CombatsBase}/{logId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(logId, detail.Id);
        Assert.Equal(nameof(CombatType.Pve), detail.CombatType);
        Assert.True(detail.IsAttacker);
        Assert.Equal(SeededEnemyId, detail.MonsterId);
        Assert.Null(detail.OpponentCharacterId);

        // Turns deserialized correctly: count matches the engine's, matches TotalTurns, fields are present.
        Assert.True(detail.TotalTurns > 0);
        Assert.Equal(detail.TotalTurns, detail.Turns.Count);
        Assert.Equal(combat.Turns.Count, detail.Turns.Count);

        for (var i = 0; i < detail.Turns.Count; i++)
        {
            var turn = detail.Turns[i];
            var expected = combat.Turns[i];
            Assert.Equal(expected.TurnNumber, turn.TurnNumber);
            Assert.Equal(expected.AttackerId, turn.AttackerId);
            Assert.Equal(expected.DefenderId, turn.DefenderId);
            Assert.Equal(expected.Action, turn.Action);
            Assert.Equal(expected.Damage, turn.Damage);
            Assert.Equal(expected.DefenderHpAfter, turn.DefenderHpAfter);
            Assert.Equal(expected.IsCritical, turn.IsCritical);
            Assert.NotEqual(Guid.Empty, turn.AttackerId);
            Assert.NotEqual(Guid.Empty, turn.DefenderId);
        }

        // The first turn's attacker must be one of the two combatants (sanity on snapshotted ids).
        var firstTurn = detail.Turns[0];
        Assert.Contains(firstTurn.AttackerId, new[] { character.Id, SeededEnemyId });
    }

    [Fact]
    public async Task Get_CombatLogById_BelongingToAnotherCharacter_Returns404()
    {
        // Arrange -- player A fights and owns a log; player B (a different owner) tries to read it.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);

        var combatResponse = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, combatResponse.StatusCode);

        var attackerLogId = Assert.Single(await GetLogsForCharacterAsync(attacker.CharacterId)).Id;

        // Arrange -- a third, unrelated player with their own character.
        var (_, _, outsiderToken, _) = await RegisterAndLoginUserAsync();
        var outsiderClient = CreateAuthenticatedClient(outsiderToken);
        await CreateCharacterAsync(outsiderClient, CharacterClass.Warrior);

        // Act -- the outsider asks for the attacker's log id.
        var response = await outsiderClient.GetAsync($"{TestConstants.Urls.CombatsBase}/{attackerLogId}");

        // Assert -- info-hiding 404 (NOT 403).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatLogErrorMessages.CombatLogNotFound, body.Detail);
    }

    [Fact]
    public async Task Get_CombatLogById_NonExistentId_Returns404()
    {
        // Arrange -- a player with a character but a random log id.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync($"{TestConstants.Urls.CombatsBase}/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatLogErrorMessages.CombatLogNotFound, body.Detail);
    }

    [Fact]
    public async Task Get_CombatLogById_UserWithoutCharacter_Returns404()
    {
        // Arrange -- authenticated user who has never created a character.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync($"{TestConstants.Urls.CombatsBase}/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CombatLogErrorMessages.CombatLogNotFound, body.Detail);
    }

    [Fact]
    public async Task Get_CombatLogById_Unauthenticated_Returns401()
    {
        // Act -- no Authorization header.
        var response = await Client.GetAsync($"{TestConstants.Urls.CombatsBase}/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ----------------------------------------------------------------------------------------------
    // READ SIDE -- LIST (GET /api/combats)
    // ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Get_CombatLogs_Owner_Returns200PaginatedEnvelopeOrderedByCreatedAtDesc()
    {
        // Arrange -- player runs three PvE combats so the list has a stable, owner-scoped set of rows.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);
        await MakeOverwhelmingAsync(character.Id);

        for (var i = 0; i < 3; i++)
        {
            var fight = await client.PostAsJsonAsync(
                TestConstants.Urls.CombatPve,
                new StartPveCombatRequestDto(SeededEnemyId));
            Assert.Equal(HttpStatusCode.Created, fight.StatusCode);
        }

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert -- envelope shape.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(PaginationConstants.DefaultPage, page.Page);
        Assert.Equal(PaginationConstants.DefaultPageSize, page.PageSize);
        Assert.Equal(3, page.TotalCount);
        Assert.False(page.HasNextPage);
        Assert.Equal(3, page.Items.Count);

        // All items belong to the caller -- PvE vs the seeded monster, attacker perspective.
        Assert.All(page.Items, item =>
        {
            Assert.Equal(nameof(CombatType.Pve), item.CombatType);
            Assert.True(item.IsAttacker);
            Assert.True(item.TotalTurns > 0);
        });

        // Ordered by CreatedAt descending.
        var timestamps = page.Items.Select(i => i.CreatedAt).ToList();
        Assert.Equal(timestamps.OrderByDescending(t => t).ToList(), timestamps);
    }

    [Fact]
    public async Task Get_CombatLogs_ListItems_DoNotIncludeTurns()
    {
        // Arrange -- one combat is enough; the list DTO has no Turns property, so we assert it over the wire.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);
        await MakeOverwhelmingAsync(character.Id);

        var fight = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));
        Assert.Equal(HttpStatusCode.Created, fight.StatusCode);

        // Act -- read the raw JSON to prove no "turns" array is serialized into list items.
        var response = await client.GetAsync(TestConstants.Urls.CombatsBase);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rawJson = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.DoesNotContain("\"turns\"", rawJson, StringComparison.OrdinalIgnoreCase);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Single(page.Items);
    }

    [Fact]
    public async Task Get_CombatLogs_OnlyReturnsCallersOwnLogs()
    {
        // Arrange -- player A fights player B in PvP, writing one row for each.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);

        var combatResponse = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, combatResponse.StatusCode);

        // Arrange -- an unrelated third player who never fought.
        var (_, _, outsiderToken, _) = await RegisterAndLoginUserAsync();
        var outsiderClient = CreateAuthenticatedClient(outsiderToken);
        await CreateCharacterAsync(outsiderClient, CharacterClass.Warrior);

        // Act -- the outsider's list.
        var response = await outsiderClient.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert -- the outsider sees none of A's or B's logs.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(0, page.TotalCount);
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Get_CombatLogs_PageBelowMinimum_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act -- page 0 is below the minimum.
        var response = await client.GetAsync($"{TestConstants.Urls.CombatsBase}?page=0&pageSize=10");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey("Page"),
            $"Expected validation error key 'Page'. Got: [{string.Join(", ", body.Errors.Keys)}]");
    }

    [Fact]
    public async Task Get_CombatLogs_PageSizeAboveMaximum_Returns400()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act -- pageSize beyond the max.
        var response = await client.GetAsync(
            $"{TestConstants.Urls.CombatsBase}?page=1&pageSize={PaginationConstants.MaxPageSize + 1}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey("PageSize"),
            $"Expected validation error key 'PageSize'. Got: [{string.Join(", ", body.Errors.Keys)}]");
    }

    [Fact]
    public async Task Get_CombatLogs_DefaultPaginationWhenOmitted_Returns200WithDefaults()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act -- no page/pageSize query params.
        var response = await client.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert -- handler applies the documented defaults.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(PaginationConstants.DefaultPage, page.Page);
        Assert.Equal(PaginationConstants.DefaultPageSize, page.PageSize);
    }

    [Fact]
    public async Task Get_CombatLogs_CharacterWithNoCombats_Returns200EmptyPage()
    {
        // Arrange -- a player with a character but no fights.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(0, page.TotalCount);
        Assert.False(page.HasNextPage);
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Get_CombatLogs_UserWithoutCharacter_Returns200EmptyPage()
    {
        // Arrange -- authenticated user who never created a character (handler returns an empty page).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(0, page.TotalCount);
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Get_CombatLogs_Unauthenticated_Returns401()
    {
        // Act -- no Authorization header.
        var response = await Client.GetAsync(TestConstants.Urls.CombatsBase);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ----------------------------------------------------------------------------------------------
    // HEADLINE: dual-perspective PvP. Player A attacks B; BOTH see the same combat from their own
    // authenticated calls, with mirrored outcomes and opponent-name snapshots.
    // ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Post_PvpCombat_BothPlayersSeeTheSameCombatFromTheirOwnPerspective()
    {
        // Arrange -- overwhelming attacker A beats weak defender B -> A Victory / B Defeat.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);

        var combatResponse = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, combatResponse.StatusCode);
        var combat = await combatResponse.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(combat);
        Assert.Equal(CombatOutcome.AttackerWins, combat.Outcome);

        // Act + Assert -- A's own list shows the combat as attacker, with A's (winning) outcome.
        var attackerListResponse = await attacker.Client.GetAsync(TestConstants.Urls.CombatsBase);
        Assert.Equal(HttpStatusCode.OK, attackerListResponse.StatusCode);
        var attackerPage = await attackerListResponse.Content
            .ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(attackerPage);
        var attackerItem = Assert.Single(attackerPage.Items);
        Assert.Equal(nameof(CombatType.Pvp), attackerItem.CombatType);
        Assert.True(attackerItem.IsAttacker);
        Assert.Equal(nameof(CombatLogOutcome.Victory), attackerItem.Outcome);
        Assert.Equal(defender.Name, attackerItem.OpponentName);

        // B's own list shows the SAME combat as defender, with the MIRRORED outcome.
        var defenderListResponse = await defender.Client.GetAsync(TestConstants.Urls.CombatsBase);
        Assert.Equal(HttpStatusCode.OK, defenderListResponse.StatusCode);
        var defenderPage = await defenderListResponse.Content
            .ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(defenderPage);
        var defenderItem = Assert.Single(defenderPage.Items);
        Assert.Equal(nameof(CombatType.Pvp), defenderItem.CombatType);
        Assert.False(defenderItem.IsAttacker);
        Assert.Equal(nameof(CombatLogOutcome.Defeat), defenderItem.Outcome);
        Assert.Equal(attacker.Name, defenderItem.OpponentName);

        // Each can open their own detail and see the shared turns; the two log ids are distinct rows.
        Assert.NotEqual(attackerItem.Id, defenderItem.Id);

        var attackerDetailResponse = await attacker.Client.GetAsync(
            $"{TestConstants.Urls.CombatsBase}/{attackerItem.Id}");
        Assert.Equal(HttpStatusCode.OK, attackerDetailResponse.StatusCode);
        var attackerDetail = await attackerDetailResponse.Content
            .ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(attackerDetail);

        var defenderDetailResponse = await defender.Client.GetAsync(
            $"{TestConstants.Urls.CombatsBase}/{defenderItem.Id}");
        Assert.Equal(HttpStatusCode.OK, defenderDetailResponse.StatusCode);
        var defenderDetail = await defenderDetailResponse.Content
            .ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(defenderDetail);

        // Shared turn data: identical turn count and content across both perspectives.
        Assert.True(attackerDetail.TotalTurns > 0);
        Assert.Equal(attackerDetail.TotalTurns, defenderDetail.TotalTurns);
        Assert.Equal(attackerDetail.Turns.Count, defenderDetail.Turns.Count);
        Assert.Equal(combat.Turns.Count, attackerDetail.Turns.Count);
        for (var i = 0; i < attackerDetail.Turns.Count; i++)
        {
            Assert.Equal(attackerDetail.Turns[i].TurnNumber, defenderDetail.Turns[i].TurnNumber);
            Assert.Equal(attackerDetail.Turns[i].Damage, defenderDetail.Turns[i].Damage);
            Assert.Equal(attackerDetail.Turns[i].DefenderHpAfter, defenderDetail.Turns[i].DefenderHpAfter);
        }
    }

    // Note on Timeout -> Draw mirroring: forcing a Timeout over the full HTTP combat is not
    // deterministically reproducible (it depends on RNG initiative/dodge/crit branches), and the
    // project rule forbids random-data assertions in CI. The Timeout->Draw mapping for both
    // perspectives is covered deterministically at the unit level via CombatLog.ResolveOutcome /
    // CombatEngine's timeout path, so it is intentionally not re-asserted here over HTTP.

    // ----------------------------------------------------------------------------------------------
    // helpers
    // ----------------------------------------------------------------------------------------------

    private async Task<(Combatant Attacker, Combatant Defender)> SetUpMatchAsync(
        CharacterClass attackerClass,
        CharacterClass defenderClass)
    {
        var (_, _, attackerToken, _) = await RegisterAndLoginUserAsync();
        var attackerClient = CreateAuthenticatedClient(attackerToken);
        var attackerCharacter = await CreateCharacterAsync(attackerClient, attackerClass);

        var (_, _, defenderToken, _) = await RegisterAndLoginUserAsync();
        var defenderClient = CreateAuthenticatedClient(defenderToken);
        var defenderCharacter = await CreateCharacterAsync(defenderClient, defenderClass);

        return (
            new Combatant(attackerClient, attackerCharacter.Id, attackerCharacter.Name),
            new Combatant(defenderClient, defenderCharacter.Id, defenderCharacter.Name));
    }

    private async Task MakeOverwhelmingAsync(Guid characterId) =>
        await SetStatsAsync(characterId, OverwhelmingLevel, OverwhelmingAttributeLevel);

    private async Task MakeWeakAsync(Guid characterId) =>
        await SetStatsAsync(characterId, WeakLevel, WeakAttributeLevel);

    private async Task SetStatsAsync(Guid characterId, int level, int attributeLevel)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"StrengthLevel\" = {1}, \"AgilityLevel\" = {1}, "
            + "\"IntelligenceLevel\" = {1}, \"CritChanceLevel\" = {1} WHERE \"Id\" = {2}",
            level, attributeLevel, characterId);
    }

    private async Task<IReadOnlyList<CombatLog>> GetLogsForCharacterAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.CombatLogs
            .AsNoTracking()
            .Where(c => c.CharacterId == characterId)
            .ToListAsync();
    }

    private async Task<int> CountAllLogsAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.CombatLogs.AsNoTracking().CountAsync();
    }

    private sealed record Combatant(HttpClient Client, Guid CharacterId, string Name);
}
