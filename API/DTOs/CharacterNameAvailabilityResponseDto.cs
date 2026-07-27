using BackBase.Application.DTOs.Output;

namespace BackBase.API.DTOs;

public sealed record CharacterNameAvailabilityResponseDto(string Name, bool IsAvailable)
{
    public static CharacterNameAvailabilityResponseDto FromOutput(CharacterNameAvailabilityOutput output)
        => new(output.Name, output.IsAvailable);
}
