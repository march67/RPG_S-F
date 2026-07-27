using BackBase.Domain.Constants;

namespace BackBase.Domain.Common;

public sealed class InsufficientGoldDomainException : DomainException
{
    public InsufficientGoldDomainException() : base(CharacterDomainErrors.InsufficientGold) { }
}
