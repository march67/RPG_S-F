namespace BackBase.API.IntegrationTests.Quest;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomainQuest = BackBase.Domain.Entities.Quest;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetMyQuestsTests : IntegrationTestBase
{
    public GetMyQuestsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyQuests_AuthenticatedWithCharacter_Returns200WithSeededSlots()
    {
        // Arrange -- character creation seeds exactly QuestSlotConstants.SlotCount persisted slots.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        // Fresh character starts at full energy.
        Assert.Equal(CharacterConstants.MaxEnergy, payload.Energy.Current);
        Assert.Equal(CharacterConstants.MaxEnergy, payload.Energy.Max);

        var quests = payload.Quests;
        Assert.Equal(QuestSlotConstants.SlotCount, quests.Count);

        Assert.All(quests, quest =>
        {
            Assert.NotEqual(Guid.Empty, quest.Id);
            Assert.NotNull(quest.Enemy);
            Assert.False(string.IsNullOrWhiteSpace(quest.Enemy.Name));
            // Fresh slots have never armed a cooldown -> AvailableAt null -> Available.
            Assert.Null(quest.AvailableAt);
            Assert.Equal(QuestSlotState.Available, quest.State);
        });
    }

    [Fact]
    public async Task GetMyQuests_AuthenticatedWithCharacter_ResultsOrderedByRank()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Mage);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert -- handler orders by Rank then Id; ranks must be non-decreasing.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        var quests = payload.Quests;

        for (var i = 1; i < quests.Count; i++)
        {
            Assert.True(quests[i - 1].Rank <= quests[i].Rank,
                $"Quests must be ordered by rank: index {i - 1} was {quests[i - 1].Rank}, index {i} was {quests[i].Rank}.");
        }
    }

    [Fact]
    public async Task GetMyQuests_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMyQuests_AuthenticatedWithoutCharacter_Returns404()
    {
        // Arrange -- fresh user, no character
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, body.Detail);
    }

    [Fact]
    public async Task GetMyQuests_SlotWithFutureAvailableAt_ReportsPendingWithAvailableAt()
    {
        // Arrange -- create a character (seeds 6 slots), then arm one slot's cooldown directly in the DB.
        // No public API arms a cooldown yet (that is #130), so we set AvailableAt reflectively on the
        // persisted entity to prove the Available<->Pending mapping and AvailableAt propagation end-to-end.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Ranger);

        var futureAvailableAt = DateTime.UtcNow.AddMinutes(30);
        var armedQuestId = await ArmCooldownOnFirstQuestAsync(character.Id, futureAvailableAt);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(payload);
        var quests = payload.Quests;

        var pendingQuest = quests.Single(quest => quest.Id == armedQuestId);
        Assert.Equal(QuestSlotState.Pending, pendingQuest.State);
        Assert.NotNull(pendingQuest.AvailableAt);
        Assert.Equal(futureAvailableAt, pendingQuest.AvailableAt!.Value, TimeSpan.FromSeconds(1));

        // Every other slot is untouched -> still Available with no AvailableAt.
        Assert.All(quests.Where(quest => quest.Id != armedQuestId), quest =>
        {
            Assert.Equal(QuestSlotState.Available, quest.State);
            Assert.Null(quest.AvailableAt);
        });
    }

    private async Task<Guid> ArmCooldownOnFirstQuestAsync(Guid characterId, DateTime availableAt)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var quest = await dbContext.Quests
            .Where(q => q.CharacterId == characterId)
            .OrderBy(q => q.Id)
            .FirstAsync();
        SetAvailableAt(quest, availableAt);
        await dbContext.SaveChangesAsync();
        return quest.Id;
    }

    private static void SetAvailableAt(DomainQuest quest, DateTime value)
    {
        // AvailableAt has a private setter and no domain mutator in #126; set it reflectively
        // to simulate an armed cooldown until the cooldown API ships in #130.
        var property = typeof(DomainQuest).GetProperty(nameof(DomainQuest.AvailableAt))!;
        property.SetValue(quest, value);
    }
}
