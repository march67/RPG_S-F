namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Deterministic coverage of PvP victory rewards + the daily cap wired into POST /api/combats/pvp (#845).
//
// Determinism: combat OUTCOME is forced by an overwhelming stat gap (level 50 + attribute level 200 vs
// level 1 + level 1), never by RNG. The attacker is kept at LEVEL 1 so the reward lands on a clean
// integer: RewardFactor(1) = 1, so xpMax_F = 100, goldMax_F = 4, reward = round(0.5*100)=50 XP and
// round(0.5*4)=2 gold. (A level-1 character gaining 50 XP stays level 1, since level 2 needs 200 XP.)
// Daily-cap and window-reset state (RewardedPvpWinsToday, PvpWinsResetDay) is seeded directly into the
// Character row via raw SQL because there is no clock abstraction to advance.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PvpRewardTests : IntegrationTestBase
{
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;

    private const long ExpectedXpAtLevelOne = 50;
    private const long ExpectedGoldAtLevelOne = 2;

    public PvpRewardTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PvpCombat_AttackerVictory_GrantsExactlyHalfRankFRewardAndPersists()
    {
        // Arrange -- guaranteed win for a level-1 attacker (clean reward: 50 XP, 1 gold).
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);

        var expected = PvpRewardCalculator.ForAttackerLevel(WeakLevel);
        Assert.Equal(ExpectedXpAtLevelOne, expected.Xp);
        Assert.Equal(ExpectedGoldAtLevelOne, expected.Gold);

        var (xpBefore, goldBefore) = await ReadXpGoldAsync(attacker.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- response carries the exact reward.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);
        Assert.Equal(ExpectedXpAtLevelOne, body.XpGained);
        Assert.Equal(ExpectedGoldAtLevelOne, body.GoldGained);

        // The attacker's persisted XP/gold rose by exactly the reward.
        var (xpAfter, goldAfter) = await ReadXpGoldAsync(attacker.CharacterId);
        Assert.Equal(xpBefore + ExpectedXpAtLevelOne, xpAfter);
        Assert.Equal(goldBefore + ExpectedGoldAtLevelOne, goldAfter);
    }

    [Fact]
    public async Task Post_PvpCombat_AttackerVictory_AttackerCombatLogRecordsRealRewardWhileDefenderLogStaysZero()
    {
        // Arrange -- guaranteed win for a level-1 attacker (clean reward: 50 XP, 1 gold). The structural
        // fix (#895) records the REAL granted reward on the attacker's CombatLog, not a hard-coded 0.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);
        Assert.Equal(ExpectedXpAtLevelOne, body.XpGained);
        Assert.Equal(ExpectedGoldAtLevelOne, body.GoldGained);

        // Assert -- the attacker's persisted log carries the exact reward the response reported.
        var attackerLog = Assert.Single(await GetLogsForCharacterAsync(attacker.CharacterId));
        Assert.True(attackerLog.IsAttacker);
        Assert.Equal(CombatLogOutcome.Victory, attackerLog.Outcome);
        Assert.Equal((int)ExpectedXpAtLevelOne, attackerLog.ExperienceGained);
        Assert.Equal((int)ExpectedGoldAtLevelOne, attackerLog.GoldGained);

        // The defender's mirrored log is never rewarded: XP/gold stay 0.
        var defenderLog = Assert.Single(await GetLogsForCharacterAsync(defender.CharacterId));
        Assert.False(defenderLog.IsAttacker);
        Assert.Equal(CombatLogOutcome.Defeat, defenderLog.Outcome);
        Assert.Equal(0, defenderLog.ExperienceGained);
        Assert.Equal(0, defenderLog.GoldGained);
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAtDailyCap_AttackerCombatLogRecordsZeroReward()
    {
        // Arrange -- guaranteed win but the daily cap is reached, so no reward is granted. The log must
        // record 0/0 (the real granted amount), matching the response.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);
        await SeedPvpWinsAsync(attacker.CharacterId, PvpConstants.MaxRewardedWinsPerDay, DateOnly.FromDateTime(DateTime.UtcNow));

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);
        Assert.Equal(0, body.XpGained);
        Assert.Equal(0, body.GoldGained);

        // Assert -- a capped victory writes a log with no reward.
        var attackerLog = Assert.Single(await GetLogsForCharacterAsync(attacker.CharacterId));
        Assert.Equal(CombatLogOutcome.Victory, attackerLog.Outcome);
        Assert.Equal(0, attackerLog.ExperienceGained);
        Assert.Equal(0, attackerLog.GoldGained);
    }

    [Fact]
    public async Task Post_PvpCombat_AttackerDefeat_GrantsNoRewardAndDoesNotChangeXpGold()
    {
        // Arrange -- guaranteed loss: weak attacker vs overwhelming defender.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(attacker.CharacterId);
        await MakeOverwhelmingAsync(defender.CharacterId);

        var (xpBefore, goldBefore) = await ReadXpGoldAsync(attacker.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.DefenderWins, body!.Outcome);
        Assert.Equal(0, body.XpGained);
        Assert.Equal(0, body.GoldGained);

        var (xpAfter, goldAfter) = await ReadXpGoldAsync(attacker.CharacterId);
        Assert.Equal(xpBefore, xpAfter);
        Assert.Equal(goldBefore, goldAfter);
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryAtDailyCap_ResolvesButGrantsNoReward()
    {
        // Arrange -- guaranteed win, but the attacker already has 10 rewarded wins TODAY -> cap reached.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);
        await SeedPvpWinsAsync(attacker.CharacterId, PvpConstants.MaxRewardedWinsPerDay, DateOnly.FromDateTime(DateTime.UtcNow));

        var (xpBefore, goldBefore) = await ReadXpGoldAsync(attacker.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- combat + ELO + cooldown resolve normally, but no reward is granted.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);
        Assert.Equal(0, body.XpGained);
        Assert.Equal(0, body.GoldGained);
        Assert.NotNull(body.NextPvpCombatAvailableAt);

        var (xpAfter, goldAfter) = await ReadXpGoldAsync(attacker.CharacterId);
        Assert.Equal(xpBefore, xpAfter);
        Assert.Equal(goldBefore, goldAfter);

        // The counter stayed at the cap (no consumption beyond it).
        var (winsToday, _) = await ReadPvpWinsAsync(attacker.CharacterId);
        Assert.Equal(PvpConstants.MaxRewardedWinsPerDay, winsToday);
    }

    [Fact]
    public async Task Post_PvpCombat_VictoryWhenWindowFromYesterday_ResetsCounterAndGrantsReward()
    {
        // Arrange -- guaranteed win for a level-1 attacker whose 10-win window belongs to YESTERDAY.
        // The UTC-day rollover resets the counter, so this win is rewarded again.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);

        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        await SeedPvpWinsAsync(attacker.CharacterId, PvpConstants.MaxRewardedWinsPerDay, yesterday);

        var (xpBefore, goldBefore) = await ReadXpGoldAsync(attacker.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- the window reset, so the reward resumed.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);
        Assert.Equal(ExpectedXpAtLevelOne, body.XpGained);
        Assert.Equal(ExpectedGoldAtLevelOne, body.GoldGained);

        var (xpAfter, goldAfter) = await ReadXpGoldAsync(attacker.CharacterId);
        Assert.Equal(xpBefore + ExpectedXpAtLevelOne, xpAfter);
        Assert.Equal(goldBefore + ExpectedGoldAtLevelOne, goldAfter);

        // The counter rolled over to today and recorded this single rewarded win.
        var (winsToday, resetDay) = await ReadPvpWinsAsync(attacker.CharacterId);
        Assert.Equal(1, winsToday);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), resetDay);
    }

    [Fact]
    public async Task Post_PvpCombat_DefenderIsNeverRewarded_DefenderWinCounterStaysZero()
    {
        // Arrange -- a guaranteed attacker win. The defender, despite being part of the combat, is never
        // rewarded and its RewardedPvpWinsToday must remain 0.
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        await MakeWeakAsync(defender.CharacterId);

        var (defenderXpBefore, defenderGoldBefore) = await ReadXpGoldAsync(defender.CharacterId);

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CombatOutcome.AttackerWins, body!.Outcome);

        var (defenderWinsToday, _) = await ReadPvpWinsAsync(defender.CharacterId);
        Assert.Equal(0, defenderWinsToday);

        // The defender gained no XP and no gold.
        var (defenderXpAfter, defenderGoldAfter) = await ReadXpGoldAsync(defender.CharacterId);
        Assert.Equal(defenderXpBefore, defenderXpAfter);
        Assert.Equal(defenderGoldBefore, defenderGoldAfter);
    }

    // ----- helpers -----

    private async Task<Combatant> CreateCombatantAsync(CharacterClass characterClass)
    {
        var (_, _, token, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(token);
        var character = await CreateCharacterAsync(client, characterClass);
        return new Combatant(client, character.Id);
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

    private async Task SeedPvpWinsAsync(Guid characterId, int rewardedWins, DateOnly resetDay)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"RewardedPvpWinsToday\" = {0}, \"PvpWinsResetDay\" = {1} WHERE \"Id\" = {2}",
            rewardedWins, resetDay, characterId);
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

    private sealed record Combatant(HttpClient Client, Guid CharacterId);
}
