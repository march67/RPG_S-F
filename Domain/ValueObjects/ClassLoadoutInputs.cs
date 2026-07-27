using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record ClassLoadoutInputs(
    CharacterClass Class,
    int Level,
    int StrengthLevel,
    int AgilityLevel,
    int IntelligenceLevel,
    int ItemPrimary,
    int ItemVitality,
    int ItemCritPoints,
    int ItemCritDamage,
    int ArmorInput,
    int WeaponMin,
    int WeaponMax);
