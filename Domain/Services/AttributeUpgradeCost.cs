using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Services;

public static class AttributeUpgradeCost
{
    public const int Factor = 1;

    public static long For(UpgradeableStat stat, int currentLevel)
    {
        if (!Enum.IsDefined(stat))
            throw new DomainException(CharacterDomainErrors.UnknownUpgradeableStat);
        if (currentLevel < 1)
            throw new DomainException(CharacterDomainErrors.AttributeLevelMustBePositive);

        return (long)Factor * currentLevel;
    }
}
