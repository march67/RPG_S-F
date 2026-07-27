using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record CritDamageVariablesResponseDto(int Agi, int Item, int Level)
{
    public static CritDamageVariablesResponseDto FromOutput(CritDamageVariablesOutput output) =>
        new(output.Agi, output.Item, output.Level);
}
