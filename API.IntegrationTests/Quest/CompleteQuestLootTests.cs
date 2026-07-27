namespace BackBase.API.IntegrationTests.Quest;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Deterministic coverage of the loot-drop behavior added to POST /api/quests/{id}/completion (#825).
//
// RNG determinism: the quest handler resolves combat and the loot drop through the SAME IRandomSource.
// Combat is forced to a victory/defeat purely by an overwhelming stat gap (never by RNG), exactly as
// the existing CompleteQuestTests do. On top of that, this class installs a ScriptedLootRandomSource
// for the duration of each completion call so the 25% drop gate and the rarity roll are pinned. Both
// the character and the quest enemy are Warriors (DodgeChancePercent = 0, ArmorPierceChancePercent = 0)
// so the scripted percent value only ever affects the (cosmetic) crit flag, never the win.
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CompleteQuestLootTests : IntegrationTestBase
{
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;
    private const int InventoryCap = 16;

    public CompleteQuestLootTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    public override Task DisposeAsync()
    {
        Factory.RandomSource.Reset();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CompleteQuest_VictoryWithDropGatePassing_ReturnsDroppedItemMatchingCharacter()
    {
        // Arrange -- overwhelming Warrior vs weak Warrior enemy guarantees the win; the scripted source
        // forces the 25% drop gate to pass.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropHighRarity());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert -- the response carries a dropped item aligned to the (post-victory) character.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);
        Assert.False(body.IsInventoryFull);
        Assert.NotNull(body.DroppedItem);
        Assert.Equal(character.Class, body.DroppedItem.Class);
        Assert.Equal(OverwhelmingLevel, body.DroppedItem.Level);
        Assert.Equal(character.Id, body.DroppedItem.CharacterId);
        Assert.False(body.DroppedItem.IsEquipped);

        // The item was actually persisted: GET inventory shows exactly it, with a matching id.
        var inventory = await GetInventoryAsync(client, character.Id);
        Assert.Single(inventory);
        Assert.Equal(body.DroppedItem.Id, inventory[0].Id);
    }

    [Fact]
    public async Task CompleteQuest_VictoryWithDropGateFailing_ReturnsNoItemAndInventoryUnchanged()
    {
        // Arrange -- guaranteed win, but the scripted source forces the 25% gate to FAIL.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceNoDrop());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);
        Assert.Null(body.DroppedItem);
        Assert.False(body.IsInventoryFull);

        // Nothing was persisted.
        var inventory = await GetInventoryAsync(client, character.Id);
        Assert.Empty(inventory);
    }

    [Fact]
    public async Task CompleteQuest_VictoryWithFullInventory_ReportsInventoryFullAndDropsNothing()
    {
        // Arrange -- a Tester (can grant items) with an overwhelming Warrior. Fill the unequipped
        // inventory to the cap, then win a quest with the drop gate forced open: the handler must short-
        // circuit on IsInventoryFull, never roll a drop, and never exceed the cap. No 409.
        var (testerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await FillInventoryToCapAsync(testerClient, character.Id);

        var countBefore = (await GetInventoryAsync(testerClient, character.Id)).Count;
        Assert.Equal(InventoryCap, countBefore);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropHighRarity());

        // Act
        var response = await testerClient.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert -- victory, flagged full, nothing dropped, NOT a 409.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);
        Assert.True(body.IsInventoryFull);
        Assert.Null(body.DroppedItem);

        // The inventory count is unchanged -- the would-be drop was never persisted.
        var countAfter = (await GetInventoryAsync(testerClient, character.Id)).Count;
        Assert.Equal(InventoryCap, countAfter);
    }

    [Fact]
    public async Task CompleteQuest_RankF_AlwaysDropsCommon()
    {
        // Arrange -- a rank-F quest only carries Common (100% weight): any rarity roll yields Common,
        // so even the top-band scripted roll must come back Common.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await SetQuestRankAsync(quest.Id, QuestRank.F);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropHighRarity());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.DroppedItem);
        Assert.Equal(ItemRarity.Common, body.DroppedItem.Rarity);
    }

    [Fact]
    public async Task CompleteQuest_RankS_TopRarityBand_DropsLegendary()
    {
        // Arrange -- a rank-S quest carries Common 10 / Rare 50 / Legendary 40. A rarity roll in the top
        // band (>= 60) lands on Legendary; the scripted source pins the roll to the top of [0, 99].
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await SetQuestRankAsync(quest.Id, QuestRank.S);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropHighRarity());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.DroppedItem);
        Assert.Equal(ItemRarity.Legendary, body.DroppedItem.Rarity);
    }

    [Fact]
    public async Task CompleteQuest_RankS_BottomRarityBand_DropsCommon()
    {
        // Arrange -- same rank-S weights, but a rarity roll in the bottom band (< 10) lands on Common.
        // The scripted source pins the roll to 0, exercising the opposite boundary on the same rank.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await SetQuestRankAsync(quest.Id, QuestRank.S);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropLowRarity());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.DroppedItem);
        Assert.Equal(ItemRarity.Common, body.DroppedItem.Rarity);
    }

    [Fact]
    public async Task CompleteQuest_Defeat_NoDropAndInventoryFullFalse()
    {
        // Arrange -- a weak level-1 character vs an overwhelming enemy loses regardless of RNG; the loot
        // path must never be reached on defeat. The scripted source would force a drop IF it were rolled.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeQuestEnemyOverwhelmingAsync(quest.Id);

        Factory.RandomSource.Override(ScriptedLootRandomSource.ForceDropHighRarity());

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsVictory);
        Assert.Null(body.DroppedItem);
        Assert.False(body.IsInventoryFull);

        // No item was persisted despite the forced-drop source.
        var inventory = await GetInventoryAsync(client, character.Id);
        Assert.Empty(inventory);
    }

    // ----- helpers -----

    private static string CompletionUrl(Guid questId) => $"{TestConstants.Urls.MyQuests}/{questId}/completion";

    private async Task<IReadOnlyList<ItemResponseDto>> GetInventoryAsync(HttpClient client, Guid characterId)
    {
        var response = await client.GetAsync(TestConstants.Urls.CharacterInventory(characterId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<ItemResponseDto>>(JsonOptions))!;
    }

    private async Task FillInventoryToCapAsync(HttpClient testerClient, Guid characterId)
    {
        for (var i = 0; i < InventoryCap; i++)
        {
            await GrantItemAsync(testerClient, characterId);
        }
    }

    private async Task<StoredQuest> GetFirstQuestAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var quest = await dbContext.Quests.AsNoTracking()
            .Where(q => q.CharacterId == characterId)
            .OrderBy(q => q.Id)
            .FirstAsync();
        return new StoredQuest(quest.Id, quest.Cost, quest.Xp, quest.Gold);
    }

    private async Task MakeCharacterOverwhelmingAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"StrengthLevel\" = {1}, \"AgilityLevel\" = {1}, \"IntelligenceLevel\" = {1} WHERE \"Id\" = {2}",
            OverwhelmingLevel, OverwhelmingAttributeLevel, characterId);
    }

    private async Task MakeQuestEnemyWeakAsync(Guid questId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Quests\" SET \"Enemy_Name\" = 'WeakStub', \"Enemy_Class\" = {0}, \"Enemy_Level\" = {1}, "
            + "\"Enemy_StrengthLevel\" = {2}, \"Enemy_AgilityLevel\" = {2}, \"Enemy_IntelligenceLevel\" = {2}, "
            + "\"Enemy_CritChanceLevel\" = {2} WHERE \"Id\" = {3}",
            (int)CharacterClass.Warrior, WeakLevel, WeakAttributeLevel, questId);
    }

    private async Task MakeQuestEnemyOverwhelmingAsync(Guid questId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Quests\" SET \"Enemy_Name\" = 'StrongStub', \"Enemy_Class\" = {0}, \"Enemy_Level\" = {1}, "
            + "\"Enemy_StrengthLevel\" = {2}, \"Enemy_AgilityLevel\" = {2}, \"Enemy_IntelligenceLevel\" = {2}, "
            + "\"Enemy_CritChanceLevel\" = {2} WHERE \"Id\" = {3}",
            (int)CharacterClass.Warrior, OverwhelmingLevel, OverwhelmingAttributeLevel, questId);
    }

    private async Task SetQuestRankAsync(Guid questId, QuestRank rank)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Quests\" SET \"Rank\" = {0} WHERE \"Id\" = {1}",
            (int)rank, questId);
    }

    private sealed record StoredQuest(Guid Id, int Cost, long Xp, long Gold);
}
