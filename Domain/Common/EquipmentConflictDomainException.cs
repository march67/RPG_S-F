namespace BackBase.Domain.Common;

public sealed class EquipmentConflictDomainException : DomainException
{
    public EquipmentConflictDomainException(string message) : base(message) { }
}
