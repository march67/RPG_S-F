using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Services;

public static class UpgradeCostsCalculator
{
    public static (long Strength, long Agility, long Intelligence, long CritChance) For(Character character) =>
        (
            AttributeUpgradeCost.For(UpgradeableStat.Strength, character.StrengthLevel),
            AttributeUpgradeCost.For(UpgradeableStat.Agility, character.AgilityLevel),
            AttributeUpgradeCost.For(UpgradeableStat.Intelligence, character.IntelligenceLevel),
            AttributeUpgradeCost.For(UpgradeableStat.CritChance, character.CritChanceLevel)
        );
}
