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

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CompleteQuestTests : IntegrationTestBase
{
    // Decisive stat gaps make the combat outcome invariant under any RNG draw (no seeded-RNG
    // assertion needed — the result is deterministic by construction, never by chance).
    // The attacker level is kept below MaxLevel (100) so AddExperience is not short-circuited by the cap.
    private const int OverwhelmingLevel = 50;
    private const int OverwhelmingAttributeLevel = 200;
    private const int WeakLevel = 1;
    private const int WeakAttributeLevel = 1;

    public CompleteQuestTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    public override Task DisposeAsync()
    {
        Factory.RandomSource.Reset();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CompleteQuest_DecisiveVictory_Returns200WithRewardsAndEnergySpent()
    {
        // Arrange -- a user with a character; make the character overwhelmingly stronger than the
        // target quest's enemy so the attacker wins regardless of RNG.
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        var energyBefore = await GetStoredEnergyAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory, "Expected a decisive victory given the overwhelming stat gap.");
        Assert.Equal(CombatOutcome.AttackerWins, body.Combat.Outcome);
        Assert.Equal(quest.Xp, body.XpGained);
        Assert.Equal(quest.Gold, body.GoldGained);
        Assert.Equal(energyBefore - quest.Cost, body.RemainingEnergy);

        // The character actually received the XP/Gold and spent the energy in the database.
        var persisted = await GetStoredCharacterAsync(character.Id);
        Assert.True(persisted.Xp >= quest.Xp, $"Stored XP {persisted.Xp} should reflect the {quest.Xp} reward.");
        Assert.Equal(energyBefore - quest.Cost, persisted.Energy);
    }

    [Fact]
    public async Task CompleteQuest_VictoryWithZeroGoldReward_Returns200AndAddsNoGold()
    {
        // Regression for Bug #944. A victorious completion of a quest whose persisted gold reward is
        // exactly 0 must return 200 and skip AddGold(0) (which would otherwise throw a DomainException
        // surfaced as 400). The gold reward is zeroed directly on the persisted quest row: since
        // GoldPerPlayerLevel was doubled to 4, the generator can no longer round gold to 0 at level 1
        // (min = round(4 * 0.20) = 1), so the zero-gold state is forced deterministically via SQL while
        // the overwhelming stat gap fixes the win.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var generatedQuest = await GetFirstQuestAsync(character.Id);
        await MakeQuestGoldZeroAsync(generatedQuest.Id);

        var quest = await GetStoredQuestAsync(generatedQuest.Id);
        Assert.Equal(0L, quest.Gold); // the Bug #944 trigger, pinned deterministically
        Assert.True(quest.Xp > 0, "The regression scenario needs a positive XP reward alongside zero gold.");

        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        var before = await GetStoredCharacterAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert -- the zero-gold victory returns 200 (no longer 400) and reports the real split.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory, "Expected a decisive victory given the overwhelming stat gap.");
        Assert.Equal(quest.Xp, body.XpGained);
        Assert.Equal(0L, body.GoldGained);
        Assert.Equal(before.Energy - quest.Cost, body.RemainingEnergy);

        // XP was granted, gold stayed exactly put (AddGold skipped), and energy was spent.
        var persisted = await GetStoredCharacterAsync(character.Id);
        Assert.Equal(before.Gold, persisted.Gold);
        Assert.True(persisted.Xp >= quest.Xp, $"Stored XP {persisted.Xp} should reflect the {quest.Xp} reward.");
        Assert.Equal(before.Energy - quest.Cost, persisted.Energy);

        // The slot/cooldown/refresh behaved normally despite the zero-gold reward.
        var refreshed = await GetStoredQuestAsync(quest.Id);
        Assert.NotNull(refreshed.AvailableAt);
        Assert.True(refreshed.AvailableAt > DateTime.UtcNow,
            "A completed zero-gold quest must still arm its cooldown.");
        Assert.NotEqual("WeakStub", refreshed.EnemyName);

        var board = await client.GetAsync(TestConstants.Urls.MyQuests);
        Assert.Equal(HttpStatusCode.OK, board.StatusCode);
        var myQuests = await board.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(myQuests);
        var completed = myQuests.Quests.Single(q => q.Id == quest.Id);
        Assert.Equal(QuestSlotState.Pending, completed.State);
        Assert.NotNull(completed.AvailableAt);
        Assert.True(completed.AvailableAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task CompleteQuest_DecisiveDefeat_Returns200WithNoRewardsButEnergyStillSpent()
    {
        // Arrange -- weak level-1 character vs an overwhelmingly strong quest enemy: the defender wins
        // regardless of RNG. Energy must still be spent and the quest must still go on cooldown.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Mage);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeQuestEnemyOverwhelmingAsync(quest.Id);

        var energyBefore = await GetStoredEnergyAsync(character.Id);
        var goldBefore = await GetStoredGoldAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsVictory, "Expected a decisive defeat given the overwhelming enemy.");
        Assert.NotEqual(CombatOutcome.AttackerWins, body.Combat.Outcome);
        Assert.Equal(0L, body.XpGained);
        Assert.Equal(0L, body.GoldGained);
        Assert.Equal(energyBefore - quest.Cost, body.RemainingEnergy);

        // No reward applied, but energy was consumed.
        var persisted = await GetStoredCharacterAsync(character.Id);
        Assert.Equal(0L, persisted.Xp);
        Assert.Equal(goldBefore, persisted.Gold);
        Assert.Equal(energyBefore - quest.Cost, persisted.Energy);

        // The quest is now on cooldown even though the player lost.
        var refreshed = await GetStoredQuestAsync(quest.Id);
        Assert.NotNull(refreshed.AvailableAt);
        Assert.True(refreshed.AvailableAt > DateTime.UtcNow,
            "Losing a quest must still arm its cooldown.");
    }

    [Fact]
    public async Task CompleteQuest_DecisiveVictory_WritesPveCombatLogWithRealRewardRetrievableViaCombatsApi()
    {
        // Arrange -- guaranteed victory against the (renamed) 'WeakStub' quest enemy.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);

        // Assert -- the completion wrote a PvE CombatLog surfaced by GET /api/combats.
        var listResponse = await client.GetAsync(TestConstants.Urls.CombatsBase);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        var item = Assert.Single(page!.Items);
        Assert.Equal(nameof(CombatType.Pve), item.CombatType);
        Assert.True(item.IsAttacker);
        Assert.Equal(nameof(CombatLogOutcome.Victory), item.Outcome);
        Assert.Equal("WeakStub", item.OpponentName);
        Assert.Equal((int)quest.Xp, item.ExperienceGained);
        Assert.Equal((int)quest.Gold, item.GoldGained);

        // And GET /api/combats/{id} returns the detail: a generated-enemy PvE log has no MonsterId.
        var detailResponse = await client.GetAsync($"{TestConstants.Urls.CombatsBase}/{item.Id}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<CombatLogDetailResponseDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(nameof(CombatType.Pve), detail!.CombatType);
        Assert.Null(detail.MonsterId);
        Assert.Null(detail.OpponentCharacterId);
        Assert.Equal("WeakStub", detail.OpponentName);
        Assert.Equal((int)quest.Xp, detail.ExperienceGained);
        Assert.Equal((int)quest.Gold, detail.GoldGained);
        Assert.True(detail.Turns.Count > 0);
        Assert.Equal(detail.TotalTurns, detail.Turns.Count);
    }

    [Fact]
    public async Task CompleteQuest_DecisiveDefeat_WritesPveCombatLogWithZeroReward()
    {
        // Arrange -- guaranteed defeat against the (renamed) 'StrongStub' quest enemy.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Mage);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeQuestEnemyOverwhelmingAsync(quest.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsVictory);

        // Assert -- a defeat still writes a log, but with no reward.
        var listResponse = await client.GetAsync(TestConstants.Urls.CombatsBase);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResponseDto<CombatLogResponseDto>>(JsonOptions);
        Assert.NotNull(page);
        var item = Assert.Single(page!.Items);
        Assert.Equal(nameof(CombatType.Pve), item.CombatType);
        Assert.Equal(nameof(CombatLogOutcome.Defeat), item.Outcome);
        Assert.Equal("StrongStub", item.OpponentName);
        Assert.Equal(0, item.ExperienceGained);
        Assert.Equal(0, item.GoldGained);
    }

    [Fact]
    public async Task CompleteQuest_DecisiveVictory_ProgressionReflectsXpGoldGainAndMatchesGetMyCharacter()
    {
        // Arrange -- overwhelming character so victory is guaranteed regardless of RNG.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        var before = await GetStoredCharacterAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert -- victory and the existing reward fields are intact.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory, "Expected a decisive victory given the overwhelming stat gap.");
        Assert.Equal(quest.Xp, body.XpGained);
        Assert.Equal(quest.Gold, body.GoldGained);

        // The Progression sub-object is fully populated and internally consistent.
        var progression = body.Progression;
        Assert.NotNull(progression);
        Assert.Equal(before.Level, progression.PreviousLevel);
        Assert.True(progression.NewLevel >= progression.PreviousLevel,
            "A victory can only keep or raise the level, never lower it.");
        Assert.Equal(before.Xp + body.XpGained, progression.NewTotalXp);
        Assert.Equal(before.Gold + body.GoldGained, progression.NewGold);

        // The Progression payload removes the need for a second call: a GET /api/characters/me
        // issued immediately after must report the exact same Level/Xp/Gold.
        var meResponse = await client.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(me);
        Assert.Equal(progression.NewLevel, me.Level);
        Assert.Equal(progression.NewTotalXp, me.Xp);
        Assert.Equal(progression.NewGold, me.Gold);
    }

    [Fact]
    public async Task CompleteQuest_VictoryCrossesLevelThreshold_ProgressionReportsLevelUp()
    {
        // Arrange -- overwhelming character (guaranteed victory) parked exactly one XP point below the
        // next level threshold, so the quest's XP reward MUST trigger a level-up. This is deterministic
        // by construction: the stat gap fixes the combat outcome and the XP edge fixes the level-up
        // (no random data, no seeded RNG needed).
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await ParkCharacterOneXpBelowNextLevelAsync(character.Id, OverwhelmingLevel);

        var before = await GetStoredCharacterAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);
        Assert.True(quest.Xp > 0, "The level-up scenario requires a positive XP reward.");

        var progression = body.Progression;
        Assert.NotNull(progression);
        Assert.Equal(before.Level, progression.PreviousLevel);
        Assert.True(progression.NewLevel > progression.PreviousLevel,
            $"Parked at {before.Xp} XP (one below the {OverwhelmingLevel + 1} threshold), a +{quest.Xp} reward must level up.");
        Assert.Equal(before.Xp + body.XpGained, progression.NewTotalXp);
        Assert.Equal(before.Gold + body.GoldGained, progression.NewGold);

        // Persisted state agrees with the reported level-up.
        var persisted = await GetStoredCharacterAsync(character.Id);
        Assert.Equal(progression.NewLevel, persisted.Level);
        Assert.Equal(progression.NewTotalXp, persisted.Xp);
    }

    [Fact]
    public async Task CompleteQuest_DecisiveVictory_LevelProgressionMatchesGetMyCharacter()
    {
        // Arrange -- overwhelming character (guaranteed victory). The completion response now carries a
        // LevelProgression sub-object (Issue #817); it must be identical to what a GET /api/characters/me
        // reports immediately after, proving the client never needs a second round-trip to render the bar.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        // Align stored Xp with the (overwhelming) level so the level/XP pair is one the domain could
        // actually produce; parking at the level floor keeps XpIntoCurrentLevel within its band after
        // a modest reward (the quest XP for an early-rank quest is far below the level-50 band size).
        await ParkCharacterAtLevelFloorAsync(character.Id, OverwhelmingLevel);

        // Act -- complete, then immediately read the character back.
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory, "Expected a decisive victory given the overwhelming stat gap.");

        var meResponse = await client.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(me);

        // Assert -- the completion's LevelProgression is fully populated and equals the GET /me view.
        var completionProgression = body.Progression.LevelProgression;
        Assert.NotNull(completionProgression);
        Assert.NotNull(me.LevelProgression);
        Assert.Equal(me.LevelProgression.XpIntoCurrentLevel, completionProgression.XpIntoCurrentLevel);
        Assert.Equal(me.LevelProgression.XpForNextLevel, completionProgression.XpForNextLevel);
        Assert.Equal(me.LevelProgression.IsMaxLevel, completionProgression.IsMaxLevel);

        // And it is internally consistent with the post-quest stored level/XP.
        Assert.False(completionProgression.IsMaxLevel);
        Assert.Equal(me.Xp - BackBase.Domain.Entities.Character.ExperienceForLevel(me.Level),
            completionProgression.XpIntoCurrentLevel);
        Assert.True(completionProgression.XpIntoCurrentLevel >= 0);
        Assert.True(completionProgression.XpIntoCurrentLevel < completionProgression.XpForNextLevel);
    }

    [Fact]
    public async Task CompleteQuest_VictoryCrossesLevelThreshold_LevelProgressionMatchesGetMyCharacterAfterLevelUp()
    {
        // Arrange -- overwhelming character parked one XP below the next threshold so the reward forces a
        // level-up. The completion's LevelProgression must reflect the NEW level band and still match GET /me.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);
        await ParkCharacterOneXpBelowNextLevelAsync(character.Id, OverwhelmingLevel);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsVictory);

        var progression = body.Progression;
        Assert.True(progression.NewLevel > progression.PreviousLevel,
            "Parked one XP below the threshold, the reward must trigger a level-up.");

        var meResponse = await client.GetAsync(TestConstants.Urls.MyCharacter);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions);
        Assert.NotNull(me);
        Assert.Equal(progression.NewLevel, me.Level);

        // Assert -- the level-up band reported at completion equals the GET /me view.
        var completionProgression = progression.LevelProgression;
        Assert.NotNull(completionProgression);
        Assert.NotNull(me.LevelProgression);
        Assert.Equal(me.LevelProgression.XpIntoCurrentLevel, completionProgression.XpIntoCurrentLevel);
        Assert.Equal(me.LevelProgression.XpForNextLevel, completionProgression.XpForNextLevel);
        Assert.Equal(me.LevelProgression.IsMaxLevel, completionProgression.IsMaxLevel);
        // The new band size matches the formula for the leveled-up character.
        Assert.Equal(
            BackBase.Domain.Entities.Character.ExperienceForLevel(me.Level + 1)
            - BackBase.Domain.Entities.Character.ExperienceForLevel(me.Level),
            completionProgression.XpForNextLevel);
    }

    [Fact]
    public async Task CompleteQuest_DecisiveDefeat_ProgressionUnchangedAndNoRewards()
    {
        // Arrange -- weak level-1 character vs an overwhelmingly strong enemy: defeat regardless of RNG.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Mage);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeQuestEnemyOverwhelmingAsync(quest.Id);

        var before = await GetStoredCharacterAsync(character.Id);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<QuestCompletionResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsVictory, "Expected a decisive defeat given the overwhelming enemy.");
        Assert.Equal(0L, body.XpGained);
        Assert.Equal(0L, body.GoldGained);

        // On defeat the Progression must be a no-op: same level, XP/Gold frozen at the pre-quest state.
        var progression = body.Progression;
        Assert.NotNull(progression);
        Assert.Equal(before.Level, progression.PreviousLevel);
        Assert.Equal(progression.PreviousLevel, progression.NewLevel);
        Assert.Equal(before.Xp, progression.NewTotalXp);
        Assert.Equal(before.Gold, progression.NewGold);
    }

    [Fact]
    public async Task CompleteQuest_AfterCompletion_QuestIsPendingInMyQuestsAndSlotRegenerated()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        // Decisive victory so XP is gained and the regenerated slot is generated at the new level.
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        // Act -- complete, then read the quest board back.
        var completion = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, completion.StatusCode);

        var board = await client.GetAsync(TestConstants.Urls.MyQuests);

        // Assert
        Assert.Equal(HttpStatusCode.OK, board.StatusCode);
        var myQuests = await board.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(myQuests);

        var completed = myQuests.Quests.Single(q => q.Id == quest.Id);
        // Cooldown armed -> slot reports as Pending with a future AvailableAt.
        Assert.Equal(QuestSlotState.Pending, completed.State);
        Assert.NotNull(completed.AvailableAt);
        Assert.True(completed.AvailableAt > DateTime.UtcNow,
            "A completed quest must report a future AvailableAt.");

        // The slot's reward/enemy was regenerated (Refresh). The stored enemy is no longer the weak
        // stub we wrote, and its level matches the (possibly leveled-up) character. We do NOT
        // compare enemy names: the name is rank-keyed (one name per rank) and the regenerated
        // quest can legitimately land on the same rank, producing the same name by design.
        var regenerated = await GetStoredQuestAsync(quest.Id);
        var storedCharacter = await GetStoredCharacterAsync(character.Id);
        Assert.NotEqual("WeakStub", regenerated.EnemyName);
        Assert.Equal(storedCharacter.Level, regenerated.EnemyLevel);
    }

    [Fact]
    public async Task CompleteQuest_InsufficientEnergy_Returns409()
    {
        // Arrange -- drain the character's stored energy below the quest's cost.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await SetStoredEnergyAsync(character.Id, quest.Cost - 1);

        // Act
        var response = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
    }

    [Fact]
    public async Task CompleteQuest_QuestOnCooldown_Returns409()
    {
        // Arrange -- complete once (decisive victory), then call again while the slot is on cooldown.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterWithPositiveRewardQuestsAsync(client, CharacterClass.Warrior);

        var quest = await GetFirstQuestAsync(character.Id);
        await MakeCharacterOverwhelmingAsync(character.Id);
        await MakeQuestEnemyWeakAsync(quest.Id);

        var first = await client.PostAsync(CompletionUrl(quest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Act -- immediate second attempt; the slot is still on cooldown.
        var second = await client.PostAsync(CompletionUrl(quest.Id), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal(QuestErrorMessages.QuestNotAvailable, problem.Detail);
    }

    [Fact]
    public async Task CompleteQuest_UnknownQuestId_Returns404()
    {
        // Arrange -- a character that owns 6 quests, but we ask for a quest id it does not own.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        await CreateCharacterAsync(client, CharacterClass.Warrior);

        // Act
        var response = await client.PostAsync(CompletionUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(QuestErrorMessages.QuestNotFound, problem.Detail);
    }

    [Fact]
    public async Task CompleteQuest_QuestOwnedByAnotherUser_Returns404()
    {
        // Arrange -- two distinct users, each with their own character/quests.
        var (_, _, ownerToken, _) = await RegisterAndLoginUserAsync();
        var ownerClient = CreateAuthenticatedClient(ownerToken);
        var ownerCharacter = await CreateCharacterAsync(ownerClient, CharacterClass.Warrior);
        var ownerQuest = await GetFirstQuestAsync(ownerCharacter.Id);

        var (_, _, intruderToken, _) = await RegisterAndLoginUserAsync();
        var intruderClient = CreateAuthenticatedClient(intruderToken);
        await CreateCharacterAsync(intruderClient, CharacterClass.Mage);

        // Act -- the intruder tries to complete a quest that belongs to the owner.
        var response = await intruderClient.PostAsync(CompletionUrl(ownerQuest.Id), content: null);

        // Assert -- the intruder's character does not own that quest -> not found.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(QuestErrorMessages.QuestNotFound, problem.Detail);
    }

    [Fact]
    public async Task CompleteQuest_AuthenticatedWithoutCharacter_Returns404()
    {
        // Arrange -- a fresh user with no character at all.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.PostAsync(CompletionUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal(CharacterErrorMessages.CharacterNotFound, problem.Detail);
    }

    [Fact]
    public async Task CompleteQuest_NoToken_Returns401()
    {
        // Act -- no Authorization header.
        var response = await Client.PostAsync(CompletionUrl(Guid.NewGuid()), content: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CompleteQuest_DoesNotAffectAnotherCharacter()
    {
        // Arrange -- two independent users; only the first completes a quest.
        var (_, _, firstToken, _) = await RegisterAndLoginUserAsync();
        var firstClient = CreateAuthenticatedClient(firstToken);
        var firstCharacter = await CreateCharacterWithPositiveRewardQuestsAsync(firstClient, CharacterClass.Warrior);
        var firstQuest = await GetFirstQuestAsync(firstCharacter.Id);
        await MakeCharacterOverwhelmingAsync(firstCharacter.Id);
        await MakeQuestEnemyWeakAsync(firstQuest.Id);

        var (_, _, secondToken, _) = await RegisterAndLoginUserAsync();
        var secondClient = CreateAuthenticatedClient(secondToken);
        var secondCharacter = await CreateCharacterAsync(secondClient, CharacterClass.Warrior);

        var secondEnergyBefore = await GetStoredEnergyAsync(secondCharacter.Id);
        var secondGoldBefore = await GetStoredGoldAsync(secondCharacter.Id);

        // Act -- first user completes their own quest.
        var completion = await firstClient.PostAsync(CompletionUrl(firstQuest.Id), content: null);
        Assert.Equal(HttpStatusCode.OK, completion.StatusCode);

        // Assert -- the second user's character is completely untouched.
        var secondPersisted = await GetStoredCharacterAsync(secondCharacter.Id);
        Assert.Equal(0L, secondPersisted.Xp);
        Assert.Equal(secondGoldBefore, secondPersisted.Gold);
        Assert.Equal(secondEnergyBefore, secondPersisted.Energy);

        // And every one of the second user's quests is still Available (none on cooldown).
        var board = await secondClient.GetAsync(TestConstants.Urls.MyQuests);
        Assert.Equal(HttpStatusCode.OK, board.StatusCode);
        var myQuests = await board.Content.ReadFromJsonAsync<MyQuestsResponseDto>(JsonOptions);
        Assert.NotNull(myQuests);
        Assert.All(myQuests.Quests, q => Assert.Equal(QuestSlotState.Available, q.State));
    }

    private static string CompletionUrl(Guid questId) => $"{TestConstants.Urls.MyQuests}/{questId}/completion";

    private async Task<CharacterResponseDto> CreateCharacterWithPositiveRewardQuestsAsync(
        HttpClient client, CharacterClass characterClass)
    {
        // Pin quest generation so every seeded slot carries strictly positive xp AND gold. This removes
        // the unseeded-RNG dependency that made victorious completions flaky: when the real draw happened
        // to round gold to 0, AddGold(0) used to throw and the endpoint returned 400 (Bug #944).
        Factory.RandomSource.Override(ScriptedQuestRewardRandomSource.PositiveGold());
        try
        {
            return await CreateCharacterAsync(client, characterClass);
        }
        finally
        {
            Factory.RandomSource.Reset();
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
        return new StoredQuest(
            quest.Id,
            quest.Cost,
            quest.Xp,
            quest.Gold,
            quest.Enemy.Name,
            quest.Enemy.Level,
            quest.AvailableAt);
    }

    private async Task<StoredQuest> GetStoredQuestAsync(Guid questId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var quest = await dbContext.Quests.AsNoTracking().FirstAsync(q => q.Id == questId);
        return new StoredQuest(
            quest.Id,
            quest.Cost,
            quest.Xp,
            quest.Gold,
            quest.Enemy.Name,
            quest.Enemy.Level,
            quest.AvailableAt);
    }

    private async Task<StoredCharacter> GetStoredCharacterAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var character = await dbContext.Characters.AsNoTracking().FirstAsync(c => c.Id == characterId);
        return new StoredCharacter(character.Level, character.Xp, character.Gold, character.Energy);
    }

    private async Task<int> GetStoredEnergyAsync(Guid characterId)
        => (await GetStoredCharacterAsync(characterId)).Energy;

    private async Task<long> GetStoredGoldAsync(Guid characterId)
        => (await GetStoredCharacterAsync(characterId)).Gold;

    private async Task MakeCharacterOverwhelmingAsync(Guid characterId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"StrengthLevel\" = {1}, \"AgilityLevel\" = {1}, \"IntelligenceLevel\" = {1} WHERE \"Id\" = {2}",
            OverwhelmingLevel, OverwhelmingAttributeLevel, characterId);
    }

    private async Task MakeQuestGoldZeroAsync(Guid questId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Quests\" SET \"Gold\" = 0 WHERE \"Id\" = {0}",
            questId);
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

    private async Task ParkCharacterOneXpBelowNextLevelAsync(Guid characterId, int currentLevel)
    {
        // ExperienceForLevel(level) = 100 * level * (level - 1). Parking the stored Xp at the next
        // level's threshold minus one guarantees that any positive XP reward crosses exactly into the
        // next level -- a deterministic level-up with no reliance on the (random) reward magnitude.
        var nextLevelThreshold = BackBase.Domain.Entities.Character.ExperienceForLevel(currentLevel + 1);
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"Xp\" = {1} WHERE \"Id\" = {2}",
            currentLevel, nextLevelThreshold - 1, characterId);
    }

    private async Task ParkCharacterAtLevelFloorAsync(Guid characterId, int level)
    {
        // Store Xp exactly at ExperienceForLevel(level): a level/XP pair the domain can genuinely reach,
        // with XpIntoCurrentLevel == 0 before any reward is applied.
        var levelFloor = BackBase.Domain.Entities.Character.ExperienceForLevel(level);
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Level\" = {0}, \"Xp\" = {1} WHERE \"Id\" = {2}",
            level, levelFloor, characterId);
    }

    private async Task SetStoredEnergyAsync(Guid characterId, int energy)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Anchor EnergyUpdatedAt to now so lazy regen does not refill the drained value before the call.
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE \"Characters\" SET \"Energy\" = {0}, \"EnergyUpdatedAt\" = {1} WHERE \"Id\" = {2}",
            energy, DateTime.UtcNow, characterId);
    }

    private sealed record StoredQuest(
        Guid Id,
        int Cost,
        long Xp,
        long Gold,
        string EnemyName,
        int EnemyLevel,
        DateTime? AvailableAt);

    private sealed record StoredCharacter(int Level, long Xp, long Gold, int Energy);
}
