using BackBase.Domain.Constants;

namespace BackBase.Domain.Common;

public sealed class InsufficientEnergyDomainException : DomainException
{
    public InsufficientEnergyDomainException() : base(CharacterDomainErrors.InsufficientEnergy) { }
}
