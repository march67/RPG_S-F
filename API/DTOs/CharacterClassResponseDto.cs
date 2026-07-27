using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record CharacterClassResponseDto(
    CharacterClass Class,
    string Description,
    CharacterRole Role,
    PrimaryAttribute PrimaryAttribute,
    int BaseStrength,
    int BaseAgility,
    int BaseIntelligence,
    ClassTechniqueResponseDto Technique)
{
    public static CharacterClassResponseDto FromOutput(CharacterClassOutput output)
    {
        return new CharacterClassResponseDto(
            output.Class,
            output.Description,
            output.Role,
            output.PrimaryAttribute,
            output.BaseStrength,
            output.BaseAgility,
            output.BaseIntelligence,
            ClassTechniqueResponseDto.FromOutput(output.Technique));
    }
}
