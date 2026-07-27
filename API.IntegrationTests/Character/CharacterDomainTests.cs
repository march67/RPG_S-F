namespace BackBase.API.IntegrationTests.Character;

using System.Globalization;
using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using DomainCharacter = BackBase.Domain.Entities.Character;
using DomainItem = BackBase.Domain.Entities.Item;

public sealed class CharacterDomainTests
{
    private static readonly Guid SampleUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string SampleName = "Hero";
    private static readonly DateTime TestNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // ----- CharacterStatsCalculator.CalculateHp -----

    [Fact]
    public void CalculateHp_Warrior_Level3_MainStat10_Returns26()
    {
        // floor((5 + 3 + 0) * 10 * 4 / 12) = floor(320 / 12) = floor(26.66) = 26 (Warrior HP multiplier = 4).
        Assert.Equal(26, CharacterStatsCalculator.CalculateHp(CharacterClass.Warrior, 3, 10));
    }

    [Fact]
    public void CalculateHp_Mage_Level3_MainStat10_Returns6()
    {
        // floor((5 + 3 + 0) * 10 * 1 / 12) = floor(80 / 12) = floor(6.66) = 6 (Mage HP multiplier = 1).
        Assert.Equal(6, CharacterStatsCalculator.CalculateHp(CharacterClass.Mage, 3, 10));
    }

    [Fact]
    public void CalculateHp_Ranger_Level3_MainStat10_Returns13()
    {
        // floor((5 + 3 + 0) * 10 * 2 / 12) = floor(160 / 12) = floor(13.33) = 13 (Ranger HP multiplier = 2).
        Assert.Equal(13, CharacterStatsCalculator.CalculateHp(CharacterClass.Ranger, 3, 10));
    }

    [Fact]
    public void CalculateHp_LevelZero_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateHp(CharacterClass.Warrior, 0, 14));
    }

    [Fact]
    public void CalculateHp_LevelAboveMax_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateHp(
                CharacterClass.Warrior,
                CharacterConstants.MaxLevel + 1,
                14));
    }

    [Fact]
    public void CalculateHp_NegativeStrength_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateHp(CharacterClass.Warrior, 1, -1));
    }

    [Fact]
    public void HpFormulaTemplate_ContainsHpBaseLevelOffset()
    {
        Assert.Contains(DerivedStatsFormulas.HpBaseLevelOffset.ToString(CultureInfo.InvariantCulture), DerivedStatsFormulas.HpFormulaTemplate);
        Assert.Contains("mainStat", DerivedStatsFormulas.HpFormulaTemplate);
        Assert.Contains("classMultiplier", DerivedStatsFormulas.HpFormulaTemplate);
    }

    // ----- CharacterStatsCalculator.CalculateDamageRange -----

    private const int UnarmedMin = 3;
    private const int UnarmedMax = 5;

    [Fact]
    public void CalculateDamageRange_Warrior_DefaultBaseStats_Returns4To7()
    {
        // Warrior primary = STR. mainStat = 14 -> multiplier = 14/10 = 1.4.
        // Unarmed weapon (3, 5) -> floor(1.4 * 3) = 4, floor(1.4 * 5) = 7.
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Warrior, level: 1, strength: 14, agility: 6, intelligence: 4,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Ranger_DefaultBaseStats_Returns4To7()
    {
        // Ranger primary = AGI. mainStat = 14 -> multiplier = 1.4.
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Ranger, level: 1, strength: 8, agility: 14, intelligence: 6,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Mage_DefaultBaseStats_Returns4To7()
    {
        // Mage primary = INT. mainStat = 14 -> multiplier = 1.4.
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Mage, level: 1, strength: 5, agility: 7, intelligence: 14,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Warrior_LevelDoesNotAffectDamage_Returns4To7()
    {
        // Level no longer enters the damage formula. mainStat = 14 -> multiplier = 1.4 -> (4, 7).
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Warrior, level: 5, strength: 14, agility: 6, intelligence: 4,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Ranger_LevelDoesNotAffectDamage_Returns4To7()
    {
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Ranger, level: 5, strength: 8, agility: 14, intelligence: 6,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Mage_LevelDoesNotAffectDamage_Returns4To7()
    {
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Mage, level: 5, strength: 5, agility: 7, intelligence: 14,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(4, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_WeaponMinZero_ReturnsZeroFloorForMin()
    {
        // weaponDamageMin = 0 means Min = floor(multiplier * 0) = 0 (the lower bound floor).
        // mainStat = 14 -> multiplier = 1.4 -> Max = floor(1.4 * 5) = 7.
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Warrior, level: 1, strength: 14, agility: 6, intelligence: 4,
            weaponDamageMin: 0, weaponDamageMax: UnarmedMax);

        Assert.Equal(0, damage.Min);
        Assert.Equal(7, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Warrior_PicksStrength_AsMainStat()
    {
        // Distinguishable values: str=20, agi=5, int=5. Warrior must pick STR.
        // multiplier = 20/10 = 2.0 -> floor(2.0 * 3) = 6, floor(2.0 * 5) = 10.
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Warrior, level: 1, strength: 20, agility: 5, intelligence: 5,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(6, damage.Min);
        Assert.Equal(10, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Ranger_PicksAgility_AsMainStat()
    {
        // Distinguishable values: str=5, agi=20, int=5. Ranger must pick AGI.
        // multiplier = 20/10 = 2.0 -> (6, 10).
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Ranger, level: 1, strength: 5, agility: 20, intelligence: 5,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(6, damage.Min);
        Assert.Equal(10, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_Mage_PicksIntelligence_AsMainStat()
    {
        // Distinguishable values: str=5, agi=5, int=20. Mage must pick INT.
        // multiplier = 20/10 = 2.0 -> (6, 10).
        var damage = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Mage, level: 1, strength: 5, agility: 5, intelligence: 20,
            weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax);

        Assert.Equal(6, damage.Min);
        Assert.Equal(10, damage.Max);
    }

    [Fact]
    public void CalculateDamageRange_NegativeLevel_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: -1, strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_LevelZero_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: 0, strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_LevelAboveMax_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: CharacterConstants.MaxLevel + 1,
                strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_NegativeStrength_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: 1, strength: -1, agility: 6, intelligence: 4,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_NegativeAgility_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Ranger, level: 1, strength: 8, agility: -1, intelligence: 6,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_NegativeIntelligence_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Mage, level: 1, strength: 5, agility: 7, intelligence: -1,
                weaponDamageMin: UnarmedMin, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_NegativeWeaponDamageMin_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: 1, strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: -1, weaponDamageMax: UnarmedMax));
    }

    [Fact]
    public void CalculateDamageRange_NegativeWeaponDamageMax_Throws()
    {
        // Max < Min check triggers (max -1, min 1). Either guard fires -> DomainException.
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: 1, strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: UnarmedMin, weaponDamageMax: -1));
    }

    [Fact]
    public void CalculateDamageRange_WeaponMaxLessThanMin_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateDamageRange(
                CharacterClass.Warrior, level: 1, strength: 14, agility: 6, intelligence: 4,
                weaponDamageMin: 5, weaponDamageMax: 3));
    }

    [Fact]
    public void CalculateDamageRange_MaxAlwaysGreaterOrEqualToMin_AcrossValidInputs()
    {
        // Sweep through every class, a range of levels, and a range of weapon (min, max) pairs.
        var classes = new[] { CharacterClass.Warrior, CharacterClass.Ranger, CharacterClass.Mage };
        var levels = new[] { 1, 5, 20, 50, CharacterConstants.MaxLevel };
        var weaponBounds = new[] { (0, 0), (1, 2), (3, 3), (5, 9), (10, 20) };

        foreach (var characterClass in classes)
        foreach (var level in levels)
        foreach (var (wMin, wMax) in weaponBounds)
        {
            var damage = CharacterStatsCalculator.CalculateDamageRange(
                characterClass, level, strength: 14, agility: 14, intelligence: 14,
                weaponDamageMin: wMin, weaponDamageMax: wMax);

            Assert.True(
                damage.Max >= damage.Min,
                $"Invariant violated for class={characterClass}, level={level}, weapon=({wMin},{wMax}): Min={damage.Min}, Max={damage.Max}");
        }
    }

    [Fact]
    public void DamageFormulaTemplate_ContainsExpectedTokens()
    {
        Assert.Contains("mainStat", DerivedStatsFormulas.DamageFormulaTemplate);
        Assert.Contains("weaponDamage", DerivedStatsFormulas.DamageFormulaTemplate);
        Assert.Contains(
            DerivedStatsFormulas.DamagePrimaryStatDivisor.ToString("0.#", CultureInfo.InvariantCulture),
            DerivedStatsFormulas.DamageFormulaTemplate);
        Assert.Equal("(mainStat / 10) × weaponDamage", DerivedStatsFormulas.DamageFormulaTemplate);
    }

    // ----- CharacterStatsCalculator.CalculateDefensePercent / CalculateCritChancePercent / CalculateCritDamagePercent -----

    [Fact]
    public void CalculateDefensePercent_Warrior_Level1_HighEquipmentDefense_ClampsToClassCap50()
    {
        // Warrior class cap = 50. equipmentDefense / level = 200 / 1 = 200 -> clamped to 50.
        Assert.Equal(50, CharacterStatsCalculator.CalculateDefensePercent(
            CharacterClass.Warrior, level: 1, equipmentDefense: 200));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level2_Agility10_Item0_Returns160()
    {
        // Agility-leveraged formula: 100 + floor((12 * agi + 2.5 * item) / level) = 100 + floor(120 / 2) = 160.
        Assert.Equal(160, CharacterStatsCalculator.CalculateCritDamagePercent(level: 2, agility: 10, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level1_Agility0_Item0_Returns100()
    {
        // Baseline floor: 100 + floor((12 * 0 + 2.5 * 0) / 1) = 100.
        Assert.Equal(100, CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 0, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level1_Agility6_Item0_Returns172()
    {
        // Warrior baseline (AGI 6): 100 + floor(12 * 6 / 1) = 172.
        Assert.Equal(172, CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 6, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level1_Agility14_Item0_Returns268()
    {
        // Ranger baseline (AGI 14): 100 + floor(12 * 14 / 1) = 268.
        Assert.Equal(268, CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 14, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level1_Agility7_Item0_Returns184()
    {
        // Mage baseline (AGI 7): 100 + floor(12 * 7 / 1) = 184.
        Assert.Equal(184, CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 7, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_Level1_Agility200_Item5_ClampsTo300()
    {
        // 100 + floor((12 * 200 + 2.5 * 5) / 1) = 2512 -> clamped to CritDamageCapPercent (300).
        Assert.Equal(300, CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 200, itemCritDamage: 5));
    }

    [Fact]
    public void CalculateCritDamagePercent_NegativeAgility_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: -1, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritDamagePercent_NegativeItem_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateCritDamagePercent(level: 1, agility: 6, itemCritDamage: -1));
    }

    [Fact]
    public void CalculateCritDamagePercent_LevelZero_Throws()
    {
        Assert.Throws<DomainException>(() =>
            CharacterStatsCalculator.CalculateCritDamagePercent(level: 0, agility: 6, itemCritDamage: 0));
    }

    [Fact]
    public void CalculateCritChancePercent_FreshCharacter_Returns0()
    {
        // critPoints = CritChanceLevel - 1 = 0 for a fresh character. 0 / 1 = 0.
        Assert.Equal(0, CharacterStatsCalculator.CalculateCritChancePercent(level: 1, critPoints: 0));
    }

    [Fact]
    public void CalculateCritChancePercent_OneUpgrade_Returns1()
    {
        // After one crit upgrade: critPoints = 1, level = 1 -> 1 / 1 = 1.
        Assert.Equal(1, CharacterStatsCalculator.CalculateCritChancePercent(level: 1, critPoints: 1));
    }

    [Fact]
    public void CalculateCritChancePercent_Level1_CritPoints200_ClampsTo60()
    {
        // critPoints / level = 200 / 1 = 200 -> clamped to CritChanceCapPercent (60).
        Assert.Equal(60, CharacterStatsCalculator.CalculateCritChancePercent(level: 1, critPoints: 200));
    }

    // ----- Character factory -----

    [Fact]
    public void Create_ValidInput_ReturnsInitialState()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.NotEqual(Guid.Empty, character.Id);
        Assert.Equal(SampleUserId, character.UserId);
        Assert.Equal(SampleName, character.Name);
        Assert.Equal(CharacterClass.Warrior, character.Class);
        Assert.Equal(1, character.Level);
        Assert.Equal(0L, character.Xp);
        Assert.Equal(CharacterConstants.StarterGold, character.Gold);
        Assert.Equal(1, character.StrengthLevel);
        Assert.Equal(1, character.AgilityLevel);
        Assert.Equal(1, character.IntelligenceLevel);
        Assert.Equal(1, character.CritChanceLevel);
        Assert.Equal(TestNow, character.CreatedAt);
        Assert.Equal(TestNow, character.UpdatedAt);
    }

    [Fact]
    public void Create_ValidInput_InitializesCritChanceLevelToOne()
    {
        // Regression guard: every new character begins with CritChanceLevel == 1 (cost-progression baseline).
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Equal(1, character.CritChanceLevel);
    }

    [Fact]
    public void Create_NameTooShort_Throws()
    {
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create("ab", CharacterClass.Warrior, SampleUserId, TestNow));
    }

    [Fact]
    public void Create_NameTooLong_Throws()
    {
        var name = new string('a', CharacterConstants.MaxNameLength + 1);
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create(name, CharacterClass.Warrior, SampleUserId, TestNow));
    }

    [Fact]
    public void Create_NameEmpty_Throws()
    {
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create(string.Empty, CharacterClass.Warrior, SampleUserId, TestNow));
    }

    [Fact]
    public void Create_NameWhitespace_Throws()
    {
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create("   ", CharacterClass.Warrior, SampleUserId, TestNow));
    }

    [Fact]
    public void Create_NameWithSurroundingWhitespace_IsTrimmed()
    {
        var character = DomainCharacter.Create("  Hero  ", CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Equal("Hero", character.Name);
    }

    [Fact]
    public void Create_EmptyUserId_Throws()
    {
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create(SampleName, CharacterClass.Warrior, Guid.Empty, TestNow));
    }

    [Fact]
    public void Create_UndefinedClass_Throws()
    {
        Assert.Throws<DomainException>(() =>
            DomainCharacter.Create(SampleName, (CharacterClass)999, SampleUserId, TestNow));
    }

    // ----- Character.AddExperience -----

    [Fact]
    public void AddExperience_NegativeAmount_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<DomainException>(() => character.AddExperience(-1));
    }

    [Fact]
    public void AddExperience_ZeroAmount_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<DomainException>(() => character.AddExperience(0));
    }

    [Fact]
    public void AddExperience_BelowNextLevel_NoLevelUp()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        character.AddExperience(199);

        Assert.Equal(1, character.Level);
        Assert.Equal(199L, character.Xp);
    }

    // ----- Character.AddGold / SpendGold -----

    [Fact]
    public void AddGold_PositiveAmount_IncreasesGold()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        character.AddGold(50);

        Assert.Equal(CharacterConstants.StarterGold + 50, character.Gold);
    }

    [Fact]
    public void AddGold_ZeroAmount_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<DomainException>(() => character.AddGold(0));
    }

    [Fact]
    public void AddGold_NegativeAmount_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<DomainException>(() => character.AddGold(-1));
    }

    [Fact]
    public void SpendGold_SufficientBalance_DecreasesGold()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        character.AddGold(100);

        character.SpendGold(40);

        Assert.Equal(CharacterConstants.StarterGold + 60, character.Gold);
    }

    [Fact]
    public void SpendGold_InsufficientBalance_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        character.AddGold(10);

        Assert.Throws<InsufficientGoldDomainException>(() => character.SpendGold(20));
    }

    [Fact]
    public void SpendGold_ZeroAmount_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        character.AddGold(10);

        Assert.Throws<DomainException>(() => character.SpendGold(0));
    }

    // ----- Character.ExperienceForLevel -----

    [Fact]
    public void ExperienceForLevel_Level1_Returns0()
    {
        Assert.Equal(0L, DomainCharacter.ExperienceForLevel(1));
    }

    [Fact]
    public void ExperienceForLevel_Level2_Returns200()
    {
        Assert.Equal(200L, DomainCharacter.ExperienceForLevel(2));
    }

    [Fact]
    public void ExperienceForLevel_Level3_Returns600()
    {
        Assert.Equal(600L, DomainCharacter.ExperienceForLevel(3));
    }

    [Fact]
    public void ExperienceForLevel_LevelZero_Throws()
    {
        Assert.Throws<DomainException>(() => DomainCharacter.ExperienceForLevel(0));
    }

    [Fact]
    public void ExperienceForLevel_NegativeLevel_Throws()
    {
        Assert.Throws<DomainException>(() => DomainCharacter.ExperienceForLevel(-1));
    }

    // ----- AttributeUpgradeCost -----

    [Fact]
    public void AttributeUpgradeCost_For_1_Returns_1()
    {
        Assert.Equal(1L, AttributeUpgradeCost.For(UpgradeableStat.Strength, 1));
    }

    [Fact]
    public void AttributeUpgradeCost_For_2_Returns_2()
    {
        Assert.Equal(2L, AttributeUpgradeCost.For(UpgradeableStat.Strength, 2));
    }

    [Fact]
    public void AttributeUpgradeCost_For_10_Returns_10()
    {
        Assert.Equal(10L, AttributeUpgradeCost.For(UpgradeableStat.Strength, 10));
    }

    [Fact]
    public void AttributeUpgradeCost_For_14_Returns_14()
    {
        Assert.Equal(14L, AttributeUpgradeCost.For(UpgradeableStat.Strength, 14));
    }

    [Fact]
    public void AttributeUpgradeCost_For_ZeroOrNegative_Throws()
    {
        Assert.Throws<DomainException>(() => AttributeUpgradeCost.For(UpgradeableStat.Strength, 0));
        Assert.Throws<DomainException>(() => AttributeUpgradeCost.For(UpgradeableStat.Strength, -1));
    }

    [Fact]
    public void AttributeUpgradeCost_For_CritChance_Level1_Returns1()
    {
        // CritChance honors the same linear formula as the three primary stats.
        Assert.Equal(1L, AttributeUpgradeCost.For(UpgradeableStat.CritChance, 1));
    }

    [Fact]
    public void AttributeUpgradeCost_For_AllStats_ParityAtLevel5()
    {
        // MVP invariant: cost = factor * level, regardless of which stat is upgraded.
        var expected = (long)AttributeUpgradeCost.Factor * 5L;

        foreach (var stat in Enum.GetValues<UpgradeableStat>())
        {
            Assert.Equal(expected, AttributeUpgradeCost.For(stat, 5));
        }
    }

    [Fact]
    public void AttributeUpgradeCost_For_InvalidStatValue_Throws()
    {
        Assert.Throws<DomainException>(() => AttributeUpgradeCost.For((UpgradeableStat)999, 1));
    }

    [Fact]
    public void AttributeUpgradeCost_For_LevelZeroOrNegative_CritChance_Throws()
    {
        Assert.Throws<DomainException>(() => AttributeUpgradeCost.For(UpgradeableStat.CritChance, 0));
        Assert.Throws<DomainException>(() => AttributeUpgradeCost.For(UpgradeableStat.CritChance, -1));
    }

    // ----- Character.UpgradeAttribute -----

    [Fact]
    public void UpgradeAttribute_Strength_HappyPath_IncrementsLevel_AndDebitsGold()
    {
        // Fresh Warrior: StrengthLevel = 1 -> cost = 1.
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        var goldBefore = character.Gold;

        character.UpgradeAttribute(UpgradeableStat.Strength);

        Assert.Equal(2, character.StrengthLevel);
        Assert.Equal(goldBefore - 1L, character.Gold);
    }

    [Fact]
    public void UpgradeAttribute_Agility_HappyPath_IncrementsLevel_AndDebitsGold()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        var goldBefore = character.Gold;

        character.UpgradeAttribute(UpgradeableStat.Agility);

        Assert.Equal(2, character.AgilityLevel);
        Assert.Equal(goldBefore - 1L, character.Gold);
    }

    [Fact]
    public void UpgradeAttribute_Intelligence_HappyPath_IncrementsLevel_AndDebitsGold()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        var goldBefore = character.Gold;

        character.UpgradeAttribute(UpgradeableStat.Intelligence);

        Assert.Equal(2, character.IntelligenceLevel);
        Assert.Equal(goldBefore - 1L, character.Gold);
    }

    [Fact]
    public void UpgradeAttribute_InsufficientGold_Throws_InsufficientGoldDomainException()
    {
        // Drain starter gold via successive upgrades until the next call cannot afford itself.
        // StarterGold = 5, costs = 1, 2, 3 -> after 3 upgrades, gold = 5 - 1 - 2 - 3 = -1? No:
        // First upgrade: cost = 1 (level 1 -> 2), gold = 4.
        // Second upgrade: cost = 2 (level 2 -> 3), gold = 2.
        // Third upgrade: cost = 3 (level 3 -> 4) -> would need 3, gold = 2 -> InsufficientGold.
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        character.UpgradeAttribute(UpgradeableStat.Strength); // 5 -> 4, level 1 -> 2
        character.UpgradeAttribute(UpgradeableStat.Strength); // 4 -> 2, level 2 -> 3

        Assert.Equal(3, character.StrengthLevel);
        Assert.Equal(CharacterConstants.StarterGold - 1L - 2L, character.Gold);
        Assert.Throws<InsufficientGoldDomainException>(() => character.UpgradeAttribute(UpgradeableStat.Strength));
    }

    [Fact]
    public void UpgradeAttribute_InvalidEnum_Throws_DomainException()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<DomainException>(() => character.UpgradeAttribute((UpgradeableStat)999));
    }

    [Fact]
    public void UpgradeAttribute_CritChance_HappyPath_IncrementsLevelAndDebitsGold()
    {
        // Fresh Warrior: CritChanceLevel = 1 -> cost = 1. StarterGold = 5 -> after upgrade, Gold = 4.
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        var goldBefore = character.Gold;

        character.UpgradeAttribute(UpgradeableStat.CritChance);

        Assert.Equal(2, character.CritChanceLevel);
        Assert.Equal(goldBefore - 1L, character.Gold);
    }

    [Fact]
    public void UpgradeAttribute_CritChance_NotEnoughGold_Throws()
    {
        // Drain starter gold: 5 - 1 - 2 = 2 after two STR upgrades. Next CritChance upgrade costs 1
        // (CritChanceLevel = 1) -- still affordable. Drain more: third STR costs 3, gold = 2 < 3 -> simulate
        // by spending all gold manually so CritChance upgrade itself fails on first attempt.
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        character.SpendGold(character.Gold); // gold = 0

        Assert.Throws<InsufficientGoldDomainException>(() =>
            character.UpgradeAttribute(UpgradeableStat.CritChance));
    }

    // ----- Character energy (#744 continuous accrual) -----

    private static readonly DateTime EnergyT0 =
        new(2026, 6, 14, 12, 0, 0, DateTimeKind.Utc);

    private static DateTime PlusIntervals(int intervals) =>
        EnergyT0 + TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes) * intervals;

    [Fact]
    public void Create_ValidInput_StartsAtFullEnergyAnchoredToCreatedAt()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        Assert.Equal(CharacterConstants.MaxEnergy, character.Energy);
        Assert.Equal(CharacterConstants.MaxEnergy, character.CurrentEnergy(EnergyT0));
        Assert.Equal(character.CreatedAt, character.EnergyUpdatedAt);
        Assert.Equal(EnergyT0, character.EnergyUpdatedAt);
    }

    [Fact]
    public void SpendEnergy_AffordableAmount_AtAnchor_DecrementsEnergy()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);

        Assert.Equal(CharacterConstants.MaxEnergy - CharacterConstants.EnergyCostPerQuest, character.Energy);
        Assert.Equal(CharacterConstants.MaxEnergy - CharacterConstants.EnergyCostPerQuest, character.CurrentEnergy(EnergyT0));
    }

    [Fact]
    public void SpendEnergy_AmountGreaterThanAvailable_Throws_InsufficientEnergyDomainException()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        Assert.Throws<InsufficientEnergyDomainException>(() =>
            character.SpendEnergy(CharacterConstants.MaxEnergy + 1, EnergyT0));
    }

    [Fact]
    public void SpendEnergy_ZeroAmount_Throws_DomainException()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        Assert.Throws<DomainException>(() => character.SpendEnergy(0, EnergyT0));
    }

    [Fact]
    public void SpendEnergy_NegativeAmount_Throws_DomainException()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        Assert.Throws<DomainException>(() => character.SpendEnergy(-1, EnergyT0));
    }

    [Fact]
    public void CurrentEnergy_NoTimePassed_ReturnsSnapshot()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);

        // Reading at the anchor must not accrue anything.
        Assert.Equal(character.Energy, character.CurrentEnergy(EnergyT0));
        Assert.Equal(CharacterConstants.MaxEnergy - CharacterConstants.EnergyCostPerQuest, character.CurrentEnergy(EnergyT0));
    }

    [Fact]
    public void CurrentEnergy_OneIntervalElapsed_AddsOnePoint()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);
        var snapshot = character.Energy;

        Assert.Equal(snapshot + 1, character.CurrentEnergy(PlusIntervals(1)));
    }

    [Fact]
    public void CurrentEnergy_ManyIntervalsElapsed_CapsAtMax()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);
        character.SpendEnergy(CharacterConstants.MaxEnergy / 2, EnergyT0);

        // Far more intervals than needed to refill -> hard cap at MaxEnergy.
        Assert.Equal(CharacterConstants.MaxEnergy, character.CurrentEnergy(PlusIntervals(1000)));
    }

    [Fact]
    public void CurrentEnergy_ClockBeforeAnchor_ReturnsSnapshotUnchanged()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);
        var snapshot = character.Energy;

        // Negative elapsed must never roll energy back nor add anything.
        Assert.Equal(snapshot, character.CurrentEnergy(PlusIntervals(-5)));
    }

    [Fact]
    public void SpendEnergy_AfterAccrual_FoldsWholeIntervalsThenDeducts_CarriesRemainder()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        // T0: snapshot drops to 57.
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);
        Assert.Equal(CharacterConstants.MaxEnergy - CharacterConstants.EnergyCostPerQuest, character.Energy);
        var anchorAfterFirst = character.EnergyUpdatedAt;

        // T0 + one interval: accrue +1 -> 58, then spend 3 -> 55.
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, PlusIntervals(1));

        Assert.Equal(55, character.Energy);
        // One whole interval folded -> anchor advanced by exactly one interval (no sub-interval remainder here).
        Assert.Equal(anchorAfterFirst + TimeSpan.FromMinutes(CharacterConstants.RegenIntervalMinutes), character.EnergyUpdatedAt);
    }

    [Fact]
    public void EnergyAt_NotFull_HasOrderedNextPointAndFullAt()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);
        character.SpendEnergy(CharacterConstants.EnergyCostPerQuest, EnergyT0);

        var energy = character.EnergyAt(EnergyT0);

        Assert.Equal(CharacterConstants.MaxEnergy - CharacterConstants.EnergyCostPerQuest, energy.Current);
        Assert.Equal(CharacterConstants.MaxEnergy, energy.Max);
        Assert.Equal(CharacterConstants.RegenIntervalSeconds, energy.RegenIntervalSeconds);
        Assert.NotNull(energy.NextPointAt);
        Assert.NotNull(energy.FullAt);
        Assert.True(energy.NextPointAt!.Value <= energy.FullAt!.Value,
            $"NextPointAt ({energy.NextPointAt}) must be <= FullAt ({energy.FullAt}).");
    }

    [Fact]
    public void EnergyAt_Full_NextPointAndFullAtAreNull()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, EnergyT0);

        var energy = character.EnergyAt(EnergyT0);

        Assert.Equal(CharacterConstants.MaxEnergy, energy.Current);
        Assert.Null(energy.NextPointAt);
        Assert.Null(energy.FullAt);
    }

    // ----- Character.TryAddItem (inventory capacity invariant) -----

    private static DomainItem NewUnequippedItem(Guid characterId)
    {
        // Helmet is armor-bearing: one shuffle draw + one armor roll draw.
        var rng = new DeterministicRandomSource(intSequence: [0, 100]);
        var generated = ItemGenerator.Generate(10, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, rng);
        return DomainItem.FromGenerated(generated, characterId);
    }

    [Fact]
    public void TryAddItem_NullItem_Throws()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        Assert.Throws<ArgumentNullException>(() => character.TryAddItem(null!));
    }

    [Fact]
    public void TryAddItem_BelowCap_ReturnsGranted_AndAddsItem()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        var result = character.TryAddItem(NewUnequippedItem(character.Id));

        Assert.Equal(AddItemResult.Granted, result);
        Assert.Single(character.Items);
    }

    [Fact]
    public void TryAddItem_AddsUpToMaxUnequipped_AllGranted()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);

        for (var i = 0; i < ItemConstants.MaxUnequippedItems; i++)
        {
            var result = character.TryAddItem(NewUnequippedItem(character.Id));
            Assert.Equal(AddItemResult.Granted, result);
        }

        Assert.Equal(ItemConstants.MaxUnequippedItems, character.Items.Count);
    }

    [Fact]
    public void TryAddItem_BeyondMaxUnequipped_ReturnsInventoryFull_AndDoesNotAddItem()
    {
        var character = DomainCharacter.Create(SampleName, CharacterClass.Warrior, SampleUserId, TestNow);
        for (var i = 0; i < ItemConstants.MaxUnequippedItems; i++)
            character.TryAddItem(NewUnequippedItem(character.Id));

        var overflow = character.TryAddItem(NewUnequippedItem(character.Id));

        Assert.Equal(AddItemResult.InventoryFull, overflow);
        Assert.Equal(ItemConstants.MaxUnequippedItems, character.Items.Count);
    }
}
