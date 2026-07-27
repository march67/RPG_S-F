using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;

namespace BackBase.Domain.Entities;

public sealed class Enemy : Entity, ICombatantStats
{
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public CharacterClass Class { get; private set; }
    public int Level { get; private set; }
    public int StrengthLevel { get; private set; }
    public int AgilityLevel { get; private set; }
    public int IntelligenceLevel { get; private set; }
    public int CritChanceLevel { get; private set; }
    public int Armor { get; private set; }

    private Enemy()
    {
        Name = string.Empty;
    }

    public static Enemy Create(
        string name,
        string? description,
        CharacterClass characterClass,
        int level,
        int strengthLevel,
        int agilityLevel,
        int intelligenceLevel,
        int critChanceLevel,
        int armor)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(EnemyDomainErrors.NameRequired);

        var trimmedName = name.Trim();
        if (trimmedName.Length < EnemyConstants.MinNameLength || trimmedName.Length > EnemyConstants.MaxNameLength)
            throw new DomainException(EnemyDomainErrors.NameLengthInvalid);

        string? normalizedDescription = null;
        if (description is not null)
        {
            var trimmedDescription = description.Trim();
            if (trimmedDescription.Length > EnemyConstants.MaxDescriptionLength)
                throw new DomainException(EnemyDomainErrors.DescriptionTooLong);
            normalizedDescription = trimmedDescription.Length == 0 ? null : trimmedDescription;
        }

        if (!Enum.IsDefined(characterClass))
            throw new DomainException(EnemyDomainErrors.UnknownClass);

        if (level < 1 || level > CharacterConstants.MaxLevel)
            throw new DomainException(EnemyDomainErrors.LevelOutOfRange);

        if (strengthLevel < 1)
            throw new DomainException(EnemyDomainErrors.StrengthLevelInvalid);
        if (agilityLevel < 1)
            throw new DomainException(EnemyDomainErrors.AgilityLevelInvalid);
        if (intelligenceLevel < 1)
            throw new DomainException(EnemyDomainErrors.IntelligenceLevelInvalid);
        if (critChanceLevel < 1)
            throw new DomainException(EnemyDomainErrors.CritChanceLevelInvalid);
        if (armor < 0 || armor > EnemyConstants.MaxEnemyArmor)
            throw new DomainException(EnemyDomainErrors.ArmorOutOfRange);

        return new Enemy
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            Description = normalizedDescription,
            Class = characterClass,
            Level = level,
            StrengthLevel = strengthLevel,
            AgilityLevel = agilityLevel,
            IntelligenceLevel = intelligenceLevel,
            CritChanceLevel = critChanceLevel,
            Armor = armor
        };
    }
}
