using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CharacterClassOutput(
    CharacterClass Class,
    string Description,
    CharacterRole Role,
    PrimaryAttribute PrimaryAttribute,
    int BaseStrength,
    int BaseAgility,
    int BaseIntelligence,
    ClassTechniqueOutput Technique)
{
    public static CharacterClassOutput FromProfile(CharacterClass characterClass, CharacterClassProfile profile)
    {
        return new CharacterClassOutput(
            characterClass,
            profile.Description,
            profile.Role,
            profile.PrimaryAttribute,
            profile.BaseStrength,
            profile.BaseAgility,
            profile.BaseIntelligence,
            ClassTechniqueOutput.FromValueObject(profile.Technique));
    }
}
