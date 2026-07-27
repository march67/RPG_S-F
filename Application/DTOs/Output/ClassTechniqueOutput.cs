using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record ClassTechniqueOutput(
    string Name,
    string Description)
{
    public static ClassTechniqueOutput FromValueObject(ClassTechnique technique)
    {
        return new ClassTechniqueOutput(technique.Name, technique.Description);
    }
}
