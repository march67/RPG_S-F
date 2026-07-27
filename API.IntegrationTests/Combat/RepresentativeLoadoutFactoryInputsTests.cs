namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

public sealed class RepresentativeLoadoutFactoryInputsTests
{
    [Fact]
    public void PerfectInputsFor_Warrior_Level50_ReturnsGoldenValues()
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Warrior, 50);

        Assert.Equal(CharacterClass.Warrior, inputs.Class);
        Assert.Equal(50, inputs.Level);
        Assert.Equal(WarriorLevel50.StrengthLevel, inputs.StrengthLevel);
        Assert.Equal(WarriorLevel50.AgilityLevel, inputs.AgilityLevel);
        Assert.Equal(WarriorLevel50.IntelligenceLevel, inputs.IntelligenceLevel);
        Assert.Equal(WarriorLevel50.ItemPrimary, inputs.ItemPrimary);
        Assert.Equal(WarriorLevel50.ItemVitality, inputs.ItemVitality);
        Assert.Equal(WarriorLevel50.ItemCritPoints, inputs.ItemCritPoints);
        Assert.Equal(WarriorLevel50.ItemCritDamage, inputs.ItemCritDamage);
        Assert.Equal(WarriorLevel50.WeaponMin, inputs.WeaponMin);
        Assert.Equal(WarriorLevel50.WeaponMax, inputs.WeaponMax);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior, 50)]
    [InlineData(CharacterClass.Warrior, 1)]
    [InlineData(CharacterClass.Ranger, 30)]
    [InlineData(CharacterClass.Mage, 25)]
    public void PerfectInputsFor_ArmorInput_EqualsClassCapTimesLevel(CharacterClass cls, int level)
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(cls, level);
        var expectedArmorInput = CharacterClassDefinitions.Profiles[cls].ArmorPercent * level;

        Assert.Equal(expectedArmorInput, inputs.ArmorInput);
    }

    [Fact]
    public void PerfectInputsFor_Mage_Level10_ReturnsGoldenValues()
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Mage, 10);

        Assert.Equal(CharacterClass.Mage, inputs.Class);
        Assert.Equal(10, inputs.Level);
        Assert.Equal(MageLevel10.StrengthLevel, inputs.StrengthLevel);
        Assert.Equal(MageLevel10.AgilityLevel, inputs.AgilityLevel);
        Assert.Equal(MageLevel10.IntelligenceLevel, inputs.IntelligenceLevel);
        Assert.Equal(MageLevel10.ItemPrimary, inputs.ItemPrimary);
        Assert.Equal(MageLevel10.ItemVitality, inputs.ItemVitality);
        Assert.Equal(MageLevel10.ItemCritPoints, inputs.ItemCritPoints);
        Assert.Equal(MageLevel10.ItemCritDamage, inputs.ItemCritDamage);
        Assert.Equal(MageLevel10.WeaponMin, inputs.WeaponMin);
        Assert.Equal(MageLevel10.WeaponMax, inputs.WeaponMax);
    }

    [Fact]
    public void PerfectInputsFor_Mage_Level50_ReturnsGoldenValues()
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Mage, 50);

        Assert.Equal(CharacterClass.Mage, inputs.Class);
        Assert.Equal(50, inputs.Level);
        Assert.Equal(MageLevel50.StrengthLevel, inputs.StrengthLevel);
        Assert.Equal(MageLevel50.AgilityLevel, inputs.AgilityLevel);
        Assert.Equal(MageLevel50.IntelligenceLevel, inputs.IntelligenceLevel);
        Assert.Equal(MageLevel50.ItemPrimary, inputs.ItemPrimary);
        Assert.Equal(MageLevel50.ItemVitality, inputs.ItemVitality);
        Assert.Equal(MageLevel50.ItemCritPoints, inputs.ItemCritPoints);
        Assert.Equal(MageLevel50.ItemCritDamage, inputs.ItemCritDamage);
        Assert.Equal(MageLevel50.WeaponMin, inputs.WeaponMin);
        Assert.Equal(MageLevel50.WeaponMax, inputs.WeaponMax);
    }

    [Fact]
    public void PerfectInputsFor_Ranger_Level10_ReturnsGoldenValues()
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Ranger, 10);

        Assert.Equal(CharacterClass.Ranger, inputs.Class);
        Assert.Equal(10, inputs.Level);
        Assert.Equal(RangerLevel10.StrengthLevel, inputs.StrengthLevel);
        Assert.Equal(RangerLevel10.AgilityLevel, inputs.AgilityLevel);
        Assert.Equal(RangerLevel10.IntelligenceLevel, inputs.IntelligenceLevel);
        Assert.Equal(RangerLevel10.ItemPrimary, inputs.ItemPrimary);
        Assert.Equal(RangerLevel10.ItemVitality, inputs.ItemVitality);
        Assert.Equal(RangerLevel10.ItemCritPoints, inputs.ItemCritPoints);
        Assert.Equal(RangerLevel10.ItemCritDamage, inputs.ItemCritDamage);
        Assert.Equal(RangerLevel10.WeaponMin, inputs.WeaponMin);
        Assert.Equal(RangerLevel10.WeaponMax, inputs.WeaponMax);
    }

    [Fact]
    public void PerfectInputsFor_Ranger_Level50_ReturnsGoldenValues()
    {
        var inputs = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Ranger, 50);

        Assert.Equal(CharacterClass.Ranger, inputs.Class);
        Assert.Equal(50, inputs.Level);
        Assert.Equal(RangerLevel50.StrengthLevel, inputs.StrengthLevel);
        Assert.Equal(RangerLevel50.AgilityLevel, inputs.AgilityLevel);
        Assert.Equal(RangerLevel50.IntelligenceLevel, inputs.IntelligenceLevel);
        Assert.Equal(RangerLevel50.ItemPrimary, inputs.ItemPrimary);
        Assert.Equal(RangerLevel50.ItemVitality, inputs.ItemVitality);
        Assert.Equal(RangerLevel50.ItemCritPoints, inputs.ItemCritPoints);
        Assert.Equal(RangerLevel50.ItemCritDamage, inputs.ItemCritDamage);
        Assert.Equal(RangerLevel50.WeaponMin, inputs.WeaponMin);
        Assert.Equal(RangerLevel50.WeaponMax, inputs.WeaponMax);
    }

    // Golden values captured by running the factory once with the current calibration.
    // Bound to constants in CombatBalanceConstants and ItemGenerator; intentionally hardcoded to catch drift.
    private static class WarriorLevel50
    {
        public const int StrengthLevel = 344;
        public const int AgilityLevel = 246;
        public const int IntelligenceLevel = 246;
        public const int ItemPrimary = 400;
        public const int ItemVitality = 400;
        public const int ItemCritPoints = 2500;
        public const int ItemCritDamage = 2000;
        public const int WeaponMin = 14;
        public const int WeaponMax = 76;
    }

    private static class MageLevel10
    {
        public const int StrengthLevel = 46;
        public const int AgilityLevel = 46;
        public const int IntelligenceLevel = 64;
        public const int ItemPrimary = 80;
        public const int ItemVitality = 80;
        public const int ItemCritPoints = 500;
        public const int ItemCritDamage = 400;
        public const int WeaponMin = 21;
        public const int WeaponMax = 113;
    }

    private static class MageLevel50
    {
        public const int StrengthLevel = 246;
        public const int AgilityLevel = 246;
        public const int IntelligenceLevel = 344;
        public const int ItemPrimary = 400;
        public const int ItemVitality = 400;
        public const int ItemCritPoints = 2500;
        public const int ItemCritDamage = 2000;
        public const int WeaponMin = 81;
        public const int WeaponMax = 457;
    }

    private static class RangerLevel10
    {
        public const int StrengthLevel = 46;
        public const int AgilityLevel = 64;
        public const int IntelligenceLevel = 46;
        public const int ItemPrimary = 80;
        public const int ItemVitality = 80;
        public const int ItemCritPoints = 500;
        public const int ItemCritDamage = 400;
        public const int WeaponMin = 7;
        public const int WeaponMax = 39;
    }

    private static class RangerLevel50
    {
        public const int StrengthLevel = 246;
        public const int AgilityLevel = 344;
        public const int IntelligenceLevel = 246;
        public const int ItemPrimary = 400;
        public const int ItemVitality = 400;
        public const int ItemCritPoints = 2500;
        public const int ItemCritDamage = 2000;
        public const int WeaponMin = 28;
        public const int WeaponMax = 156;
    }
}
