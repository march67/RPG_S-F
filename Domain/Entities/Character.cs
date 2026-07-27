using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Entities;

public sealed class Character : Entity, ICombatantStats, IAuditable
{
    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public CharacterClass Class { get; private set; }
    public int Level { get; private set; }
    public long Xp { get; private set; }
    public long Gold { get; private set; }
    public int StrengthLevel { get; private set; }
    public int AgilityLevel { get; private set; }
    public int IntelligenceLevel { get; private set; }
    public int CritChanceLevel { get; private set; }
    public int Elo { get; private set; }
    // Character armor derives from equipped items at snapshot time; the ICombatantStats.Armor
    // shortcut is unused for characters (CombatantSnapshot routes characters through equipment).
    int ICombatantStats.Armor => 0;
    public int Energy { get; private set; }
    public DateTime EnergyUpdatedAt { get; private set; }
    public DateTime? LastPvpCombatAt { get; private set; }
    public int RewardedPvpWinsToday { get; private set; }
    public DateOnly PvpWinsResetDay { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<Item> _items = new();
    public IReadOnlyCollection<Item> Items => _items.AsReadOnly();

    public bool IsInventoryFull => _items.Count(i => !i.IsEquipped) >= ItemConstants.MaxUnequippedItems;

    private readonly List<Quest> _quests = new();
    public IReadOnlyCollection<Quest> Quests => _quests.AsReadOnly();

    private Character()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    public static string NormalizeName(string name) => name.Trim().ToUpperInvariant();

    public static Character Create(string name, CharacterClass characterClass, Guid userId, DateTime utcNow)
    {
        if (userId == Guid.Empty)
            throw new DomainException(CharacterDomainErrors.UserIdRequired);
        if (!Enum.IsDefined(characterClass))
            throw new DomainException(CommonDomainErrors.UnknownCharacterClass);
        if (name is null)
            throw new DomainException(CharacterDomainErrors.NameRequired);

        var trimmed = name.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new DomainException(CharacterDomainErrors.NameRequired);
        if (trimmed.Length < CharacterConstants.MinNameLength || trimmed.Length > CharacterConstants.MaxNameLength)
            throw new DomainException(CharacterDomainErrors.NameLengthInvalid);

        var now = utcNow;

        return new Character
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = trimmed,
            NormalizedName = NormalizeName(trimmed),
            Class = characterClass,
            Level = 1,
            Xp = 0L,
            Gold = CharacterConstants.StarterGold,
            StrengthLevel = 1,
            AgilityLevel = 1,
            IntelligenceLevel = 1,
            CritChanceLevel = 1,
            Elo = EloConstants.StartingRating,
            Energy = CharacterConstants.MaxEnergy,
            EnergyUpdatedAt = now,
            LastPvpCombatAt = null,
            RewardedPvpWinsToday = 0,
            PvpWinsResetDay = DateOnly.FromDateTime(now),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static long ExperienceForLevel(int level)
    {
        if (level < 1)
            throw new DomainException(CharacterDomainErrors.LevelMustBePositive);
        return 100L * level * (level - 1);
    }

    public bool IsMaxLevel => Level >= CharacterConstants.MaxLevel;
    public long XpIntoCurrentLevel => Xp - ExperienceForLevel(Level);
    public long XpForNextLevel => IsMaxLevel ? 0L : ExperienceForLevel(Level + 1) - ExperienceForLevel(Level);

    public void AddExperience(long amount)
    {
        if (amount <= 0)
            throw new DomainException(CharacterDomainErrors.ExperienceMustBePositive);

        if (IsMaxLevel)
            return;

        Xp += amount;

        while (Level < CharacterConstants.MaxLevel && Xp >= ExperienceForLevel(Level + 1))
            LevelUp();

        if (Level == CharacterConstants.MaxLevel)
            Xp = ExperienceForLevel(CharacterConstants.MaxLevel);
    }

    private void LevelUp()
    {
        Level++;
    }

    public void UpgradeAttribute(UpgradeableStat stat)
    {
        var currentLevel = GetAttributeLevel(stat);
        var cost = AttributeUpgradeCost.For(stat, currentLevel);
        SpendGold(cost);

        switch (stat)
        {
            case UpgradeableStat.Strength:
                StrengthLevel = currentLevel + 1;
                break;
            case UpgradeableStat.Agility:
                AgilityLevel = currentLevel + 1;
                break;
            case UpgradeableStat.Intelligence:
                IntelligenceLevel = currentLevel + 1;
                break;
            case UpgradeableStat.CritChance:
                CritChanceLevel = currentLevel + 1;
                break;
            default:
                throw new DomainException(CharacterDomainErrors.UnknownUpgradeableStat);
        }
    }

    private int GetAttributeLevel(UpgradeableStat stat) => stat switch
    {
        UpgradeableStat.Strength => StrengthLevel,
        UpgradeableStat.Agility => AgilityLevel,
        UpgradeableStat.Intelligence => IntelligenceLevel,
        UpgradeableStat.CritChance => CritChanceLevel,
        _ => throw new DomainException(CharacterDomainErrors.UnknownUpgradeableStat)
    };

    public AddItemResult TryAddItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (IsInventoryFull)
            return AddItemResult.InventoryFull;

        _items.Add(item);
        return AddItemResult.Granted;
    }

    public void RemoveItem(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException(ItemDomainErrors.ItemNotInInventory);

        if (item.IsEquipped)
            throw new DomainException(ItemDomainErrors.CannotDeleteEquippedItem);

        _items.Remove(item);
    }

    public EquipmentBonuses GetEquipmentBonuses()
        => EquipmentBonuses.FromItems(_items);

    public void Equip(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException(ItemDomainErrors.ItemNotInInventory);

        if (item.Class != Class)
            throw new EquipmentConflictDomainException(ItemDomainErrors.CannotEquipForeignClassItem);

        if (item.IsEquipped)
            throw new EquipmentConflictDomainException(ItemDomainErrors.SlotAlreadyOccupied);

        if (_items.Any(i => i.IsEquipped && i.Slot == item.Slot))
            throw new EquipmentConflictDomainException(ItemDomainErrors.SlotAlreadyOccupied);

        item.MarkEquipped();
    }

    public void Unequip(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException(ItemDomainErrors.ItemNotInInventory);

        if (!item.IsEquipped)
            throw new EquipmentConflictDomainException(ItemDomainErrors.ItemNotEquipped);

        item.MarkUnequipped();
    }

    public void SeedQuestSlots(IReadOnlyList<GeneratedQuest> generated)
    {
        ArgumentNullException.ThrowIfNull(generated);
        if (_quests.Count > 0)
            throw new DomainException(QuestDomainErrors.SlotsAlreadySeeded);

        foreach (var quest in generated)
            _quests.Add(Quest.FromGenerated(quest, Id));
    }

    public IReadOnlySet<string> QuestTitlesExcluding(Guid questId) =>
        _quests
            .Where(q => q.Id != questId)
            .Select(q => q.Title)
            .ToHashSet();

    public void AddGold(long amount)
    {
        if (amount <= 0)
            throw new DomainException(CharacterDomainErrors.GoldAmountMustBePositive);

        Gold += amount;
    }

    public void SetGold(long value)
    {
        if (value < 0)
            throw new DomainException(CharacterDomainErrors.GoldMustBeNonNegative);

        Gold = value;
    }

    public void SetLevel(int level)
    {
        if (level < 1 || level > CharacterConstants.MaxLevel)
            throw new DomainException(CharacterDomainErrors.LevelOutOfRange);

        Level = level;
        Xp = ExperienceForLevel(level);
    }

    public void SetAttributeLevels(int strengthLevel, int agilityLevel, int intelligenceLevel, int critChanceLevel)
    {
        if (strengthLevel < 1 || agilityLevel < 1 || intelligenceLevel < 1 || critChanceLevel < 1)
            throw new DomainException(CharacterDomainErrors.AttributeLevelMustBePositive);

        StrengthLevel = strengthLevel;
        AgilityLevel = agilityLevel;
        IntelligenceLevel = intelligenceLevel;
        CritChanceLevel = critChanceLevel;
    }

    public void ApplyEloChange(int delta)
    {
        if (delta == 0) return;
        Elo = Math.Max(EloConstants.RatingFloor, Elo + delta);
    }

    public void SpendGold(long amount)
    {
        if (amount <= 0)
            throw new DomainException(CharacterDomainErrors.GoldAmountMustBePositive);
        if (Gold < amount)
            throw new InsufficientGoldDomainException();

        Gold -= amount;
    }

    private int GainedIntervals(DateTime utcNow)
    {
        var elapsed = utcNow - EnergyUpdatedAt;
        return elapsed < TimeSpan.Zero ? 0 : (int)(elapsed.TotalMinutes / CharacterConstants.RegenIntervalMinutes);
    }

    public int CurrentEnergy(DateTime utcNow) =>
        Math.Min(CharacterConstants.MaxEnergy, Energy + GainedIntervals(utcNow));

    public CharacterEnergy EnergyAt(DateTime utcNow)
    {
        var current = CurrentEnergy(utcNow);
        var max = CharacterConstants.MaxEnergy;

        if (current >= max)
            return new CharacterEnergy(
                current,
                max,
                CharacterConstants.RegenIntervalSeconds,
                EnergyUpdatedAt,
                Energy,
                null,
                null);

        var interval = TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes);
        var gained = current - Energy;
        var nextPointAt = EnergyUpdatedAt + interval * (gained + 1);
        var fullAt = EnergyUpdatedAt + interval * (max - Energy);

        return new CharacterEnergy(
            current,
            max,
            CharacterConstants.RegenIntervalSeconds,
            EnergyUpdatedAt,
            Energy,
            nextPointAt,
            fullAt);
    }

    public void SpendEnergy(int amount, DateTime utcNow)
    {
        if (amount <= 0)
            throw new DomainException(CharacterDomainErrors.EnergyAmountMustBePositive);

        var gained = GainedIntervals(utcNow);
        var accrued = Math.Min(CharacterConstants.MaxEnergy, Energy + gained);

        if (accrued >= CharacterConstants.MaxEnergy)
        {
            Energy = CharacterConstants.MaxEnergy;
            EnergyUpdatedAt = utcNow;
        }
        else
        {
            Energy = accrued;
            EnergyUpdatedAt += TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes) * gained;
        }

        if (Energy < amount)
            throw new InsufficientEnergyDomainException();

        Energy -= amount;
    }

    public bool CanStartPvpCombat(DateTime utcNow) =>
        LastPvpCombatAt is null || utcNow - LastPvpCombatAt.Value >= PvpConstants.PvpCombatCooldown;

    public TimeSpan PvpCooldownRemaining(DateTime utcNow)
    {
        if (LastPvpCombatAt is null) return TimeSpan.Zero;
        var remaining = PvpConstants.PvpCombatCooldown - (utcNow - LastPvpCombatAt.Value);
        return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
    }

    public void RegisterPvpCombat(DateTime utcNow)
    {
        LastPvpCombatAt = utcNow;
    }

    private void EnsurePvpWinWindow(DateTime utcNow)
    {
        var today = DateOnly.FromDateTime(utcNow);
        if (PvpWinsResetDay == today) return;
        PvpWinsResetDay = today;
        RewardedPvpWinsToday = 0;
    }

    public bool TryConsumeRewardedPvpWin(DateTime utcNow)
    {
        EnsurePvpWinWindow(utcNow);
        if (RewardedPvpWinsToday >= PvpConstants.MaxRewardedWinsPerDay) return false;
        RewardedPvpWinsToday++;
        return true;
    }
}
