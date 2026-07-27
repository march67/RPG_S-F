using BackBase.Application.Constants;

namespace BackBase.Application.Exceptions;

public sealed class PvpCooldownException : Exception
{
    public TimeSpan Remaining { get; }

    public PvpCooldownException(TimeSpan remaining) : base(PvpErrorMessages.CombatOnCooldown)
        => Remaining = remaining;
}
