using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;

namespace BackBase.Domain.ValueObjects;

public sealed record GeneratedEnemy(
    string Name,
    CharacterClass Class,
    int Level,
    int StrengthLevel,
    int AgilityLevel,
    int IntelligenceLevel,
    int CritChanceLevel,
    int Armor) : ICombatantStats;
