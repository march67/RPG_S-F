namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Deterministic coverage of the symmetric (zero-sum-with-floor-leak) ELO mechanic wired into
// POST /api/combats/pvp (#844).
//
// Determinism: combat outcome (who wins) is forced exclusively by an overwhelming stat gap
// (level 50 + attribute level 200 vs level 1 + attribute level 1), NEVER by RNG. This is the same
// guaranteed-win/guaranteed-loss technique CompleteQuestLootTests use. Each character's starting ELO
// is independent from its combat stats, so each test pins the two ELO ratings via direct SQL and
// asserts the exact delta and persisted values the model prescribes. Diffs are chosen to land on
// clean integers so banker's rounding in Math.Round never makes an assertion fragile.
//
// Model -- on a decisive combat, points = EloCalculator.RatingExchange(winnerElo, loserElo):
// the winner gains +points, the loser loses -points (same magnitude). With diff = loserElo - winnerElo:
//   diff <= -100        -> 0                         (winner crushed someone far below -> nothing moves)
//   -100 < diff <= 0    -> round(10 * (1 + diff/100))
//   diff > 0 (upset)    -> min(25, round(10 + 0.15*diff))
// Floor: a rating never drops below 0. At the floor the loser sheds less than `points`, while the
// winner still receives the full `points`, so total ELO "leaks" upward (non-conservation at the floor).
// Timeout -> no change either side, attackerEloDelta 0 (not deterministically reproducible over HTTP,
// so not asserted here). PvE / simulation -> ELO fields stay null.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PvpEloTests : IntegrationTestBase
{
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;

    public PvpEloTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAgainstEqualElo_AttackerGainsTenAndDefenderLosesTen()
    {
        // Arrange -- overwhelming attacker (guaranteed win), both rated exactly 500 (diff = 0 -> 10 points).
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 500);
        await SetEloAsync(defender.CharacterId, 500);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- attacker won, +10; the model is symmetric so the defender loses the same 10.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body.Outcome);
        Assert.Equal(10, body.AttackerEloDelta);
        Assert.Equal(510, body.AttackerNewElo);

        Assert.Equal(510, await ReadEloAsync(attacker.CharacterId));
        // Symmetric: the defender, reloaded from the database, dropped to 490.
        Assert.Equal(490, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAgainstMuchWeakerElo_LeavesBothRatingsUnchanged()
    {
        // Arrange -- guaranteed win, diff = 300 - 500 = -200 (<= -100) -> 0 points -> nothing moves.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 500);
        await SetEloAsync(defender.CharacterId, 300);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body.Outcome);
        Assert.Equal(0, body.AttackerEloDelta);
        Assert.Equal(500, body.AttackerNewElo);

        // Both ratings are untouched in the database.
        Assert.Equal(500, await ReadEloAsync(attacker.CharacterId));
        Assert.Equal(300, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAgainstStrongerElo_IsCappedAtTwentyFive()
    {
        // Arrange -- guaranteed win, diff = 800 - 500 = 300 (> 0) -> min(25, round(10 + 0.15*300)) = 25 (capped).
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 500);
        await SetEloAsync(defender.CharacterId, 800);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- attacker +25 (cap), defender -25.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body.Outcome);
        Assert.Equal(25, body.AttackerEloDelta);
        Assert.Equal(525, body.AttackerNewElo);

        Assert.Equal(525, await ReadEloAsync(attacker.CharacterId));
        Assert.Equal(775, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAgainstSlightlyStrongerElo_GivesUncappedUpsetPoints()
    {
        // Arrange -- guaranteed win, diff = 540 - 500 = 40 (> 0) -> min(25, round(10 + 0.15*40)) = 16 (clean integer).
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 500);
        await SetEloAsync(defender.CharacterId, 540);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- attacker +16, defender -16.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body.Outcome);
        Assert.Equal(16, body.AttackerEloDelta);
        Assert.Equal(516, body.AttackerNewElo);

        Assert.Equal(516, await ReadEloAsync(attacker.CharacterId));
        Assert.Equal(524, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_AttackerDefeat_SubtractsTenFromAttackerAndAddsToDefender()
    {
        // Arrange -- weak attacker (guaranteed loss) vs overwhelming defender, both at 500.
        // Winner = defender, loser = attacker, diff = 500 - 500 = 0 -> 10 points.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeWeakAsync(attacker.CharacterId);
        await MakeOverwhelmingAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 500);
        await SetEloAsync(defender.CharacterId, 500);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- attacker -10 (delta reflects the real attacker change), defender +10.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.DefenderWins, body.Outcome);
        Assert.Equal(-10, body.AttackerEloDelta);
        Assert.Equal(490, body.AttackerNewElo);

        Assert.Equal(490, await ReadEloAsync(attacker.CharacterId));
        Assert.Equal(510, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_AttackerDefeatNearFloor_TruncatesAttackerDeltaAtZero()
    {
        // Arrange -- guaranteed loss with the attacker (and defender) at ELO 5. Raw points = 10, but the
        // 0 floor truncates the attacker's loss: it drops only from 5 to 0, so the real delta is -5.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeWeakAsync(attacker.CharacterId);
        await MakeOverwhelmingAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 5);
        await SetEloAsync(defender.CharacterId, 5);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- attackerEloDelta is the truncated -5, persisted rating is the floor 0.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.DefenderWins, body.Outcome);
        Assert.Equal(-5, body.AttackerEloDelta);
        Assert.Equal(0, body.AttackerNewElo);

        Assert.Equal(0, await ReadEloAsync(attacker.CharacterId));
        // The winning defender still receives the full 10 points.
        Assert.Equal(15, await ReadEloAsync(defender.CharacterId));
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryWithDefenderAtFloor_WinnerTakesFullPointsWhileLoserSheddsLess()
    {
        // Arrange -- guaranteed win with both at ELO 5. Raw points = 10. The winning attacker takes the
        // full +10; the losing defender can only fall from 5 to 0 (sheds 5). This is the non-conservation
        // leak at the floor: +10 in, -5 out.
        var (attacker, defender) = await SetUpMatchAsync(CharacterClass.Warrior, CharacterClass.Mage);
        await MakeOverwhelmingAsync(attacker.CharacterId);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, 5);
        await SetEloAsync(defender.CharacterId, 5);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body.Outcome);
        Assert.Equal(10, body.AttackerEloDelta);
        Assert.Equal(15, body.AttackerNewElo);

        var attackerElo = await ReadEloAsync(attacker.CharacterId);
        var defenderElo = await ReadEloAsync(defender.CharacterId);
        Assert.Equal(15, attackerElo);
        Assert.Equal(0, defenderElo);

        // Explicit non-conservation: the winner gained the full 10 while the loser only shed 5.
        var winnerGain = attackerElo - 5;
        var loserLoss = 5 - defenderElo;
        Assert.Equal(10, winnerGain);
        Assert.Equal(5, loserLoss);
        Assert.NotEqual(winnerGain, loserLoss);
    }

    [Fact]
    public async Task Post_PveCombat_DoesNotExposeEloFields()
    {
        // Arrange -- PvE never touches ELO: the response must carry null delta/new-elo regardless of outcome.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Seeded enemy: Goblin Grunt (Warrior lvl 1).
        var seededEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

        // Act
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(seededEnemyId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Null(body.AttackerEloDelta);
        Assert.Null(body.AttackerNewElo);
    }

    [Fact]
    public async Task Post_SimulationCombat_DoesNotExposeEloFields()
    {
        // Arrange -- enemy-vs-enemy simulation has no character and never touches ELO.
        var adminClient = await CreateAdminClientAsync();
        var seededAttackerEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
        var seededDefenderEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

        // Act
        var response = await adminClient.PostAsJsonAsync(
            TestConstants.Urls.CombatSimulations,
            new StartSimulationCombatRequestDto(seededAttackerEnemyId, seededDefenderEnemyId));

        // Assert -- simulation stays a 200 OK (no resource is created).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Null(body.AttackerEloDelta);
        Assert.Null(body.AttackerNewElo);
    }

    // ----- helpers -----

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
            new Combatant(attackerClient, attackerCharacter.Id),
            new Combatant(defenderClient, defenderCharacter.Id));
    }

    private async Task MakeOverwhelmingAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"StrengthLevel\" = {1}, \"AgilityLevel\" = {1}, "
            + "\"IntelligenceLevel\" = {1}, \"CritChanceLevel\" = {1} WHERE \"Id\" = {2}",
            OverwhelmingLevel, OverwhelmingAttributeLevel, characterId);
    }

    private async Task MakeWeakAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"StrengthLevel\" = {1}, \"AgilityLevel\" = {1}, "
            + "\"IntelligenceLevel\" = {1}, \"CritChanceLevel\" = {1} WHERE \"Id\" = {2}",
            WeakLevel, WeakAttributeLevel, characterId);
    }

    private async Task SetEloAsync(Guid characterId, int elo)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Elo\" = {0} WHERE \"Id\" = {1}", elo, characterId);
    }

    private async Task<int> ReadEloAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(c => c.Elo)
            .FirstAsync();
    }

    private sealed record Combatant(HttpClient Client, Guid CharacterId);
}
