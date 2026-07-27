namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Atomicity coverage for POST /api/combats/pvp (#895). A single PvP combat now persists the attacker
// log, the defender log, BOTH ELO ratings, the attacker's cooldown stamp and the daily-win counter in
// ONE SaveChanges (via IUnitOfWork). This test asserts that AFTER a single successful call the whole
// post-combat state is mutually consistent in the database -- nothing is left half-written.
//
// Determinism: outcome is forced by construction (a default level-1 attacker overwhelms a MakeWeak
// defender, exactly as PvpRewardTests/PvpEloTests do), never by RNG. The attacker is kept at level 1
// so the rank-F reward lands on clean integers (50 XP, 2 gold) and both ratings start at 500 (diff 0
// -> 10 ELO points exchanged).
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PvpAtomicityTests : IntegrationTestBase
{
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;
    private const int StartingElo = 500;
    private const long ExpectedXpAtLevelOne = 50;
    private const long ExpectedGoldAtLevelOne = 2;

    public PvpAtomicityTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PvpCombat_Victory_PersistsLogsEloCooldownAndRewardConsistently()
    {
        // Arrange -- guaranteed attacker win; both rated 500.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);
        await SetEloAsync(attacker.CharacterId, StartingElo);
        await SetEloAsync(defender.CharacterId, StartingElo);

        var (attackerXpBefore, attackerGoldBefore) = await ReadXpGoldAsync(attacker.CharacterId);

        // Act -- one combat call.
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- 201 and a decisive attacker victory.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);

        // (1) BOTH ratings were persisted symmetrically in the same transaction.
        Assert.Equal(StartingElo + 10, await ReadEloAsync(attacker.CharacterId));
        Assert.Equal(StartingElo - 10, await ReadEloAsync(defender.CharacterId));

        // (2) The attacker's cooldown stamp and daily-win counter were persisted.
        Assert.NotNull(await ReadLastPvpCombatAtAsync(attacker.CharacterId));
        var (winsToday, _) = await ReadPvpWinsAsync(attacker.CharacterId);
        Assert.Equal(1, winsToday);

        // (3) The attacker's reward was persisted (XP/gold rose by exactly the rank-F reward).
        var (attackerXpAfter, attackerGoldAfter) = await ReadXpGoldAsync(attacker.CharacterId);
        Assert.Equal(attackerXpBefore + ExpectedXpAtLevelOne, attackerXpAfter);
        Assert.Equal(attackerGoldBefore + ExpectedGoldAtLevelOne, attackerGoldAfter);

        // (4) Exactly one log per side was persisted, with mirrored outcomes and the real reward only
        //     on the attacker side -- the whole write set landed together.
        var attackerLog = Assert.Single(await GetLogsForCharacterAsync(attacker.CharacterId));
        Assert.Equal(CombatType.Pvp, attackerLog.CombatType);
        Assert.True(attackerLog.IsAttacker);
        Assert.Equal(CombatLogOutcome.Victory, attackerLog.Outcome);
        Assert.Equal((int)ExpectedXpAtLevelOne, attackerLog.ExperienceGained);
        Assert.Equal((int)ExpectedGoldAtLevelOne, attackerLog.GoldGained);

        var defenderLog = Assert.Single(await GetLogsForCharacterAsync(defender.CharacterId));
        Assert.Equal(CombatType.Pvp, defenderLog.CombatType);
        Assert.False(defenderLog.IsAttacker);
        Assert.Equal(CombatLogOutcome.Defeat, defenderLog.Outcome);
        Assert.Equal(0, defenderLog.ExperienceGained);
        Assert.Equal(0, defenderLog.GoldGained);

        // The two perspectives share the same turn count (one combat, two rows).
        Assert.Equal(attackerLog.TotalTurns, defenderLog.TotalTurns);
    }

    // ----- helpers -----

    private async Task<Combatant> CreateCombatantAsync(CharacterClass characterClass)
    {
        var (_, _, token, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(token);
        var character = await CreateCharacterAsync(client, characterClass);
        return new Combatant(client, character.Id);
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

    private async Task<DateTime?> ReadLastPvpCombatAtAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(c => c.LastPvpCombatAt)
            .FirstAsync();
    }

    private async Task<(int WinsToday, DateOnly ResetDay)> ReadPvpWinsAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await dbContext.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(c => new { c.RewardedPvpWinsToday, c.PvpWinsResetDay })
            .FirstAsync();
        return (row.RewardedPvpWinsToday, row.PvpWinsResetDay);
    }

    private async Task<(long Xp, long Gold)> ReadXpGoldAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await dbContext.Characters.AsNoTracking()
            .Where(c => c.Id == characterId)
            .Select(c => new { c.Xp, c.Gold })
            .FirstAsync();
        return (row.Xp, row.Gold);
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

    private sealed record Combatant(HttpClient Client, Guid CharacterId);
}
