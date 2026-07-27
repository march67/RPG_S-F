namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Commands.StartPvpCombat;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Deterministic coverage of the 5-minute PvP cooldown wired into POST /api/combats/pvp (#845).
//
// Determinism: there is NO clock abstraction (the handler reads DateTime.UtcNow directly), so cooldown
// state is seeded straight into the Character row via raw SQL (LastPvpCombatAt). Combat OUTCOME, when it
// matters, is forced by an overwhelming stat gap (level 50 + attribute level 200 vs level 1 + level 1),
// never by RNG -- the same guaranteed-win/guaranteed-loss technique PvpEloTests use.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PvpCooldownTests : IntegrationTestBase
{
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;

    public PvpCooldownTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Post_PvpCombat_SecondAttemptWithinCooldown_Returns409WithRetryAfter()
    {
        // Arrange -- a fresh match; the first combat stamps LastPvpCombatAt = now.
        var (attacker, defender) = await SetUpMatchAsync();

        var first = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // Act -- an immediate second attempt by the SAME attacker is still inside the 5-min window.
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- 409 with the ProblemDetails shape, a Retry-After header and a retryAfterSeconds extension.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        Assert.NotNull(response.Headers.RetryAfter);
        var retryAfterHeader = response.Headers.RetryAfter!.Delta;
        Assert.NotNull(retryAfterHeader);
        Assert.True(retryAfterHeader!.Value.TotalSeconds > 0, "Retry-After header must be a positive integer.");

        using var doc = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>(JsonOptions);
        Assert.NotNull(doc);
        var root = doc!.RootElement;
        Assert.Equal((int)HttpStatusCode.Conflict, root.GetProperty("status").GetInt32());
        Assert.Equal(PvpErrorMessages.CombatOnCooldown, root.GetProperty("detail").GetString());

        Assert.True(root.TryGetProperty("retryAfterSeconds", out var retryAfterSeconds),
            "ProblemDetails must carry a retryAfterSeconds extension.");
        var seconds = retryAfterSeconds.GetInt32();
        Assert.True(seconds > 0, $"retryAfterSeconds must be > 0 but was {seconds}.");
        Assert.True(seconds <= PvpConstants.PvpCombatCooldown.TotalSeconds,
            $"retryAfterSeconds {seconds} must not exceed the full cooldown.");
    }

    [Fact]
    public async Task Post_PvpCombat_AfterCooldownElapsed_Returns200()
    {
        // Arrange -- attacker fought 6 minutes ago, past the 5-min cooldown.
        var (attacker, defender) = await SetUpMatchAsync();
        await SetLastPvpCombatAtAsync(attacker.CharacterId, DateTime.UtcNow - TimeSpan.FromMinutes(6));

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(attacker.CharacterId, body!.Attacker.Id);
    }

    [Fact]
    public async Task Post_PvpCombat_CooldownStampedAfterLoss_ImmediateRetryReturns409()
    {
        // Arrange -- a GUARANTEED LOSS: weak attacker vs overwhelming defender. The structural fix stamps
        // LastPvpCombatAt even on a loss, so an immediate retry must still be rate-limited.
        var (attacker, defender) = await SetUpMatchAsync();
        await MakeWeakAsync(attacker.CharacterId);
        await MakeOverwhelmingAsync(defender.CharacterId);

        var first = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(firstBody);
        Assert.Equal(CombatOutcome.DefenderWins, firstBody!.Outcome);

        // The cooldown must have been persisted despite the loss.
        Assert.NotNull(await ReadLastPvpCombatAtAsync(attacker.CharacterId));

        // Act -- immediate retry by the same (defeated) attacker.
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_PvpCombat_Success_NextPvpCombatAvailableAtIsAboutFiveMinutesFromNow()
    {
        // Arrange
        var (attacker, defender) = await SetUpMatchAsync();
        var before = DateTime.UtcNow;

        // Act
        var response = await attacker.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        var after = DateTime.UtcNow;

        // Assert -- NextPvpCombatAvailableAt is roughly now + 5 minutes (bounded by the request window).
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body!.NextPvpCombatAvailableAt);

        var next = body.NextPvpCombatAvailableAt!.Value;
        var lowerBound = before + PvpConstants.PvpCombatCooldown - TimeSpan.FromSeconds(5);
        var upperBound = after + PvpConstants.PvpCombatCooldown + TimeSpan.FromSeconds(5);
        Assert.InRange(next, lowerBound, upperBound);
    }

    [Fact]
    public async Task Post_PvpCombat_DefenderIsNotRateLimited_TwoAttackersCanHitSameDefender()
    {
        // Arrange -- one defender, two distinct attackers. The defender is never rate-limited and its
        // LastPvpCombatAt is never stamped (only the attacker's is).
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        var attackerOne = await CreateCombatantAsync(CharacterClass.Warrior);
        var attackerTwo = await CreateCombatantAsync(CharacterClass.Warrior);

        // Act
        var responseOne = await attackerOne.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));
        var responseTwo = await attackerTwo.Client.PostAsJsonAsync(
            TestConstants.Urls.CombatPvp,
            new StartPvpCombatRequestDto(defender.CharacterId));

        // Assert -- both attackers succeed; the defender was attacked twice back-to-back.
        Assert.Equal(HttpStatusCode.Created, responseOne.StatusCode);
        Assert.Equal(HttpStatusCode.Created, responseTwo.StatusCode);

        // The defender's own cooldown clock was never touched.
        Assert.Null(await ReadLastPvpCombatAtAsync(defender.CharacterId));
    }

    // ----- helpers -----

    private async Task<(Combatant Attacker, Combatant Defender)> SetUpMatchAsync()
    {
        var attacker = await CreateCombatantAsync(CharacterClass.Warrior);
        var defender = await CreateCombatantAsync(CharacterClass.Mage);
        return (attacker, defender);
    }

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

    private async Task SetLastPvpCombatAtAsync(Guid characterId, DateTime utc)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"LastPvpCombatAt\" = {0} WHERE \"Id\" = {1}",
            DateTime.SpecifyKind(utc, DateTimeKind.Utc), characterId);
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

    private sealed record Combatant(HttpClient Client, Guid CharacterId);
}
