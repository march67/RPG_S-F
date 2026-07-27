namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomainCharacter = BackBase.Domain.Entities.Character;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CharacterEnergyTests : IntegrationTestBase
{
    private const int ReducedSnapshot = 7;

    public CharacterEnergyTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyQuests_FreshCharacter_EnvelopeReportsFullEnergyAndSlots()
    {
        // Arrange -- a brand new character starts at MaxEnergy with seeded slots.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(CharacterConstants.MaxEnergy, payload.Energy.Current);
        Assert.Equal(CharacterConstants.MaxEnergy, payload.Energy.Max);
        Assert.Equal(CharacterConstants.RegenIntervalSeconds, payload.Energy.RegenIntervalSeconds);
        // Full -> no projected timestamps.
        Assert.Null(payload.Energy.NextPointAt);
        Assert.Null(payload.Energy.FullAt);
        Assert.Equal(QuestSlotConstants.SlotCount, payload.Quests.Count);
    }

    [Fact]
    public async Task GetMyQuests_AnchorInThePast_ReflectsAccruedRegen_AndDoesNotPersist()
    {
        // Arrange -- seed a reduced snapshot anchored several intervals in the past.
        // Two whole intervals elapsed -> the read must surface snapshot + 2, but the
        // persisted snapshot/anchor must stay untouched (read path is PURE -- regression guard,
        // inverse of the old persist-on-reset behavior).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Mage);

        const int elapsedIntervals = 2;
        var anchor = DateTime.UtcNow - TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes) * elapsedIntervals;
        await SeedEnergyAsync(character.Id, ReducedSnapshot, anchor);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert -- response reflects accrued regen.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(ReducedSnapshot + elapsedIntervals, payload.Energy.Current);
        Assert.Equal(ReducedSnapshot, payload.Energy.EnergySnapshot);
        Assert.Equal(CharacterConstants.MaxEnergy, payload.Energy.Max);
        // Not full -> projections present.
        Assert.NotNull(payload.Energy.NextPointAt);
        Assert.NotNull(payload.Energy.FullAt);

        // Assert -- persisted snapshot/anchor are UNCHANGED (pure read).
        var (persistedSnapshot, persistedAnchor) = await ReadEnergyAsync(character.Id);
        Assert.Equal(ReducedSnapshot, persistedSnapshot);
        Assert.Equal(anchor, persistedAnchor, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task GetMyQuests_AnchorWithinInterval_CurrentEqualsSnapshot()
    {
        // Arrange -- anchored less than one interval ago: no whole interval accrued.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Ranger);

        var anchor = DateTime.UtcNow - TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes - 1);
        await SeedEnergyAsync(character.Id, ReducedSnapshot, anchor);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert -- current equals the snapshot; nothing accrued yet.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(ReducedSnapshot, payload.Energy.Current);
        Assert.Equal(ReducedSnapshot, payload.Energy.EnergySnapshot);

        var (persistedSnapshot, persistedAnchor) = await ReadEnergyAsync(character.Id);
        Assert.Equal(ReducedSnapshot, persistedSnapshot);
        Assert.Equal(anchor, persistedAnchor, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task GetMyCharacter_FreshCharacter_ExposesEnergyFields()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterConstants.MaxEnergy, body.Energy.Current);
        Assert.Equal(CharacterConstants.MaxEnergy, body.Energy.Max);
        Assert.Equal(CharacterConstants.RegenIntervalSeconds, body.Energy.RegenIntervalSeconds);
        Assert.NotEqual(default, body.Energy.EnergyUpdatedAt);
        // Full -> no projections.
        Assert.Null(body.Energy.NextPointAt);
        Assert.Null(body.Energy.FullAt);
    }

    [Fact]
    public async Task GetMyCharacter_AnchorInThePast_ReflectsAccruedRegen_AndDoesNotPersist()
    {
        // Arrange -- stale anchor + reduced snapshot seeded directly in the DB.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        const int elapsedIntervals = 3;
        var anchor = DateTime.UtcNow - TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes) * elapsedIntervals;
        await SeedEnergyAsync(character.Id, ReducedSnapshot, anchor);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert -- response reflects accrued regen.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReducedSnapshot + elapsedIntervals, body.Energy.Current);
        Assert.Equal(ReducedSnapshot, body.Energy.EnergySnapshot);
        Assert.Equal(CharacterConstants.MaxEnergy, body.Energy.Max);
        Assert.NotNull(body.Energy.NextPointAt);
        Assert.NotNull(body.Energy.FullAt);

        // Assert -- persisted snapshot/anchor are UNCHANGED (pure read).
        var (persistedSnapshot, persistedAnchor) = await ReadEnergyAsync(character.Id);
        Assert.Equal(ReducedSnapshot, persistedSnapshot);
        Assert.Equal(anchor, persistedAnchor, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task GetMyCharacter_AnchorWithinInterval_CurrentEqualsSnapshot()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Mage);

        var anchor = DateTime.UtcNow - TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes - 1);
        await SeedEnergyAsync(character.Id, ReducedSnapshot, anchor);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyCharacter);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReducedSnapshot, body.Energy.Current);
        Assert.Equal(ReducedSnapshot, body.Energy.EnergySnapshot);

        var (persistedSnapshot, persistedAnchor) = await ReadEnergyAsync(character.Id);
        Assert.Equal(ReducedSnapshot, persistedSnapshot);
        Assert.Equal(anchor, persistedAnchor, TimeSpan.FromSeconds(1));
    }

    private async Task SeedEnergyAsync(Guid characterId, int snapshot, DateTime energyUpdatedAt)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var character = await dbContext.Characters.FirstAsync(c => c.Id == characterId);
        SetPrivate(character, nameof(DomainCharacter.Energy), snapshot);
        SetPrivate(character, nameof(DomainCharacter.EnergyUpdatedAt),
            DateTime.SpecifyKind(energyUpdatedAt, DateTimeKind.Utc));
        await dbContext.SaveChangesAsync();
    }

    private async Task<(int Energy, DateTime EnergyUpdatedAt)> ReadEnergyAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var character = await dbContext.Characters
            .AsNoTracking()
            .FirstAsync(c => c.Id == characterId);
        return (character.Energy, character.EnergyUpdatedAt);
    }

    private static void SetPrivate(DomainCharacter character, string propertyName, object value)
    {
        // Energy / EnergyUpdatedAt have private setters and no direct mutator to force an arbitrary
        // state; set them reflectively to seed deterministic scenarios (past anchor, reduced snapshot)
        // without relying on real wall-clock progression.
        var property = typeof(DomainCharacter).GetProperty(propertyName)!;
        property.SetValue(character, value);
    }
}
