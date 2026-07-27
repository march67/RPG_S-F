using BackBase.Domain.Constants;

namespace BackBase.Domain.Common;

public static class DomainGuards
{
    public static void EnsureValidLevel(int level)
    {
        if (level < 1 || level > CharacterConstants.MaxLevel)
            throw new DomainException(CommonDomainErrors.LevelOutOfRange);
    }

    public static void EnsureNonNegative(int value, string name)
    {
        if (value < 0)
            throw new DomainException(CommonDomainErrors.NonNegative(name));
    }
}
