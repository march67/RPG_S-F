namespace BackBase.Domain.Common;

public sealed class GuildConflictDomainException : DomainException
{
    public GuildConflictDomainException(string message) : base(message) { }
}
