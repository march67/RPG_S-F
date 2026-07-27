namespace BackBase.API.IntegrationTests.Quest;

using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;
using DomainCharacter = BackBase.Domain.Entities.Character;
using DomainQuest = BackBase.Domain.Entities.Quest;

[Trait("Category", "Integration")]
public sealed class QuestDomainTests
{
    private static readonly Guid SampleCharacterId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SampleUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTime TestNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static GeneratedEnemy SampleEnemy() =>
        new("Goblin", CharacterClass.Warrior, Level: 3, StrengthLevel: 4, AgilityLevel: 2, IntelligenceLevel: 2, CritChanceLevel: 1, Armor: 25);

    private static GeneratedQuest SampleQuest(QuestRank rank = QuestRank.C) =>
        new(rank, Cost: 2, Xp: 120L, Gold: 40L, XpShare: 0.5, AppliedRewardFactor: 1.0, SampleEnemy(),
            Title: "Rats dans la cave", Description: "La cave grouille de rats affamés.");

    // ----- Quest.FromGenerated -----

    [Fact]
    public void FromGenerated_MapsAllRewardFields()
    {
        var enemy = SampleEnemy();
        var generated = new GeneratedQuest(QuestRank.B, Cost: 3, Xp: 250L, Gold: 90L, XpShare: 0.4, AppliedRewardFactor: 1.0, enemy,
            Title: "Le troll des cavernes", Description: "Un troll régénère ses blessures au fond du donjon.");

        var quest = DomainQuest.FromGenerated(generated, SampleCharacterId);

        Assert.Equal(QuestRank.B, quest.Rank);
        Assert.Equal(3, quest.Cost);
        Assert.Equal(250L, quest.Xp);
        Assert.Equal(90L, quest.Gold);
    }

    [Fact]
    public void FromGenerated_MapsEnemySnapshot()
    {
        var enemy = SampleEnemy();
        var quest = DomainQuest.FromGenerated(SampleQuest() with { Enemy = enemy }, SampleCharacterId);

        Assert.NotNull(quest.Enemy);
        Assert.Equal(enemy, quest.Enemy);
        Assert.Equal("Goblin", quest.Enemy.Name);
        Assert.Equal(CharacterClass.Warrior, quest.Enemy.Class);
        Assert.Equal(3, quest.Enemy.Level);
    }

    [Fact]
    public void FromGenerated_PropagatesCharacterId_AndGeneratesId()
    {
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);

        Assert.Equal(SampleCharacterId, quest.CharacterId);
        Assert.NotEqual(Guid.Empty, quest.Id);
    }

    [Fact]
    public void FromGenerated_AvailableAtIsNull_AtCreation()
    {
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);

        Assert.Null(quest.AvailableAt);
    }

    [Fact]
    public void FromGenerated_FreshQuest_IsImmediatelyAvailable()
    {
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);

        Assert.True(quest.IsAvailableAt(DateTime.UtcNow));
    }

    [Fact]
    public void FromGenerated_EmptyCharacterId_ThrowsDomainException()
    {
        var exception = Assert.Throws<DomainException>(() =>
            DomainQuest.FromGenerated(SampleQuest(), Guid.Empty));

        Assert.Equal(QuestDomainErrors.CharacterIdRequired, exception.Message);
    }

    [Fact]
    public void FromGenerated_NullGenerated_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DomainQuest.FromGenerated(null!, SampleCharacterId));
    }

    // ----- Quest.IsAvailableAt -----

    [Fact]
    public void IsAvailableAt_AvailableAtNull_ReturnsTrue()
    {
        // A fresh quest has AvailableAt == null and must read as available at any instant.
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);

        Assert.True(quest.IsAvailableAt(DateTime.UtcNow));
        Assert.True(quest.IsAvailableAt(DateTime.MinValue));
        Assert.True(quest.IsAvailableAt(DateTime.MaxValue));
    }

    [Fact]
    public void IsAvailableAt_AvailableAtInFuture_ReturnsFalse()
    {
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);
        var now = new DateTime(2026, 6, 14, 12, 0, 0, DateTimeKind.Utc);
        SetAvailableAt(quest, now.AddMinutes(5));

        Assert.False(quest.IsAvailableAt(now));
    }

    [Fact]
    public void IsAvailableAt_AvailableAtInPast_ReturnsTrue()
    {
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);
        var now = new DateTime(2026, 6, 14, 12, 0, 0, DateTimeKind.Utc);
        SetAvailableAt(quest, now.AddMinutes(-1));

        Assert.True(quest.IsAvailableAt(now));
    }

    [Fact]
    public void IsAvailableAt_AvailableAtEqualsNow_ReturnsTrue()
    {
        // Boundary: AvailableAt == utcNow must be inclusive (<=), so the quest is available.
        var quest = DomainQuest.FromGenerated(SampleQuest(), SampleCharacterId);
        var now = new DateTime(2026, 6, 14, 12, 0, 0, DateTimeKind.Utc);
        SetAvailableAt(quest, now);

        Assert.True(quest.IsAvailableAt(now));
    }

    // ----- QuestSlotConstants.CooldownFor -----

    [Fact]
    public void CooldownFor_RankF_Returns5Minutes()
    {
        // F = 1 -> 5 * 1 = 5 minutes.
        Assert.Equal(TimeSpan.FromMinutes(5), QuestSlotConstants.CooldownFor(QuestRank.F));
    }

    [Fact]
    public void CooldownFor_RankC_Returns20Minutes()
    {
        // C = 4 -> 5 * 4 = 20 minutes.
        Assert.Equal(TimeSpan.FromMinutes(20), QuestSlotConstants.CooldownFor(QuestRank.C));
    }

    [Fact]
    public void CooldownFor_RankS_Returns35Minutes()
    {
        // S = 7 -> 5 * 7 = 35 minutes.
        Assert.Equal(TimeSpan.FromMinutes(35), QuestSlotConstants.CooldownFor(QuestRank.S));
    }

    [Fact]
    public void SlotCount_IsSix()
    {
        Assert.Equal(6, QuestSlotConstants.SlotCount);
    }

    // ----- Character.SeedQuestSlots -----

    [Fact]
    public void SeedQuestSlots_PopulatesSlotCountQuests()
    {
        var character = DomainCharacter.Create("Seeder", CharacterClass.Warrior, SampleUserId, TestNow);
        var generated = BuildSlots(QuestSlotConstants.SlotCount);

        character.SeedQuestSlots(generated);

        Assert.Equal(QuestSlotConstants.SlotCount, character.Quests.Count);
    }

    [Fact]
    public void SeedQuestSlots_PropagatesCharacterIdToEachQuest()
    {
        var character = DomainCharacter.Create("Seeder", CharacterClass.Warrior, SampleUserId, TestNow);
        var generated = BuildSlots(QuestSlotConstants.SlotCount);

        character.SeedQuestSlots(generated);

        Assert.All(character.Quests, q => Assert.Equal(character.Id, q.CharacterId));
    }

    [Fact]
    public void SeedQuestSlots_SecondCall_ThrowsSlotsAlreadySeeded()
    {
        var character = DomainCharacter.Create("Seeder", CharacterClass.Warrior, SampleUserId, TestNow);
        character.SeedQuestSlots(BuildSlots(QuestSlotConstants.SlotCount));

        var exception = Assert.Throws<DomainException>(() =>
            character.SeedQuestSlots(BuildSlots(QuestSlotConstants.SlotCount)));

        Assert.Equal(QuestDomainErrors.SlotsAlreadySeeded, exception.Message);
    }

    [Fact]
    public void SeedQuestSlots_NullGenerated_ThrowsArgumentNullException()
    {
        var character = DomainCharacter.Create("Seeder", CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<ArgumentNullException>(() => character.SeedQuestSlots(null!));
    }

    private static IReadOnlyList<GeneratedQuest> BuildSlots(int count)
    {
        var ranks = new[] { QuestRank.F, QuestRank.E, QuestRank.D, QuestRank.C, QuestRank.B, QuestRank.A, QuestRank.S };
        var slots = new List<GeneratedQuest>(count);
        for (var i = 0; i < count; i++)
            slots.Add(SampleQuest(ranks[i % ranks.Length]));
        return slots;
    }

    private static void SetAvailableAt(DomainQuest quest, DateTime value)
    {
        // AvailableAt has a private setter and no domain mutator in #126; set it reflectively
        // to test the IsAvailableAt boundary deterministically without a cooldown API.
        var property = typeof(DomainQuest).GetProperty(nameof(DomainQuest.AvailableAt))!;
        property.SetValue(quest, value);
    }
}
