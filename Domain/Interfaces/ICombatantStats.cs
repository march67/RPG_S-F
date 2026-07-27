namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Enums;

public interface ICombatantStats
{
    CharacterClass Class { get; }
    int Level { get; }
    int StrengthLevel { get; }
    int AgilityLevel { get; }
    int IntelligenceLevel { get; }
    int CritChanceLevel { get; }
    int Armor { get; }
}
