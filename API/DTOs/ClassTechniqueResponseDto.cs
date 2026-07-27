using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record ClassTechniqueResponseDto(
    string Name,
    string Description)
{
    public static ClassTechniqueResponseDto FromOutput(ClassTechniqueOutput output)
    {
        return new ClassTechniqueResponseDto(output.Name, output.Description);
    }
}
