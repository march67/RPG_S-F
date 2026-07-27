namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using DomainEnemy = BackBase.Domain.Entities.Enemy;

public sealed class EnemyDomainTests
{
    private const string SampleName = "Goblin";
    private const string SampleDescription = "A scrawny goblin.";
    private const CharacterClass SampleClass = CharacterClass.Warrior;
    private const int SampleLevel = 3;
    private const int SampleStrengthLevel = 2;
    private const int SampleAgilityLevel = 2;
    private const int SampleIntelligenceLevel = 2;
    private const int SampleCritChanceLevel = 1;
    private const int SampleArmor = 20;

    // ----- Enemy.Create -- happy paths -----

    [Fact]
    public void Create_ValidInput_ReturnsInstanceWithAllFields()
    {
        var enemy = DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        Assert.NotEqual(Guid.Empty, enemy.Id);
        Assert.Equal(SampleName, enemy.Name);
        Assert.Equal(SampleDescription, enemy.Description);
        Assert.Equal(SampleClass, enemy.Class);
        Assert.Equal(SampleLevel, enemy.Level);
        Assert.Equal(SampleStrengthLevel, enemy.StrengthLevel);
        Assert.Equal(SampleAgilityLevel, enemy.AgilityLevel);
        Assert.Equal(SampleIntelligenceLevel, enemy.IntelligenceLevel);
        Assert.Equal(SampleCritChanceLevel, enemy.CritChanceLevel);
        Assert.Equal(SampleArmor, enemy.Armor);
    }

    [Fact]
    public void Create_TrimsName()
    {
        var enemy = DomainEnemy.Create(
            "  Goblin  ",
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        Assert.Equal("Goblin", enemy.Name);
    }

    [Fact]
    public void Create_DescriptionTrimmed_EmptyAfterTrimBecomesNull()
    {
        var enemy = DomainEnemy.Create(
            SampleName,
            "   ",
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        Assert.Null(enemy.Description);
    }

    [Fact]
    public void Create_NullDescription_Allowed()
    {
        var enemy = DomainEnemy.Create(
            SampleName,
            null,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        Assert.Null(enemy.Description);
    }

    [Fact]
    public void Create_DescriptionTrimmedToValid_Stored()
    {
        var enemy = DomainEnemy.Create(
            SampleName,
            "  desc  ",
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        Assert.Equal("desc", enemy.Description);
    }

    // ----- Enemy.Create -- name invariants -----

    [Fact]
    public void Create_NameNull_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            null!,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_NameEmpty_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            string.Empty,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_NameWhitespace_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            "   ",
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_NameTooShort_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            "ab",
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.NameLengthInvalid, ex.Message);
    }

    [Fact]
    public void Create_NameTooLong_ThrowsDomainException()
    {
        var name = new string('a', EnemyConstants.MaxNameLength + 1);
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            name,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.NameLengthInvalid, ex.Message);
    }

    // ----- Enemy.Create -- description invariant -----

    [Fact]
    public void Create_DescriptionTooLong_ThrowsDomainException()
    {
        var description = new string('a', EnemyConstants.MaxDescriptionLength + 1);
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            description,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.DescriptionTooLong, ex.Message);
    }

    // ----- Enemy.Create -- class invariant -----

    [Fact]
    public void Create_UndefinedClass_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            (CharacterClass)999,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.UnknownClass, ex.Message);
    }

    // ----- Enemy.Create -- level invariants -----

    [Fact]
    public void Create_LevelZero_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            0,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.LevelOutOfRange, ex.Message);
    }

    [Fact]
    public void Create_LevelAboveMax_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            CharacterConstants.MaxLevel + 1,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.LevelOutOfRange, ex.Message);
    }

    // ----- Enemy.Create -- attribute level invariants -----

    [Fact]
    public void Create_StrengthLevelZero_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            0,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.StrengthLevelInvalid, ex.Message);
    }

    [Fact]
    public void Create_AgilityLevelZero_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            0,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.AgilityLevelInvalid, ex.Message);
    }

    [Fact]
    public void Create_IntelligenceLevelZero_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            0,
            SampleCritChanceLevel,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.IntelligenceLevelInvalid, ex.Message);
    }

    [Fact]
    public void Create_CritChanceLevelZero_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            0,
            SampleArmor));
        Assert.Equal(EnemyDomainErrors.CritChanceLevelInvalid, ex.Message);
    }

    [Fact]
    public void Create_ArmorNegative_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            armor: -1));
        Assert.Equal(EnemyDomainErrors.ArmorOutOfRange, ex.Message);
    }

    [Fact]
    public void Create_ArmorAboveMax_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            armor: EnemyConstants.MaxEnemyArmor + 1));
        Assert.Equal(EnemyDomainErrors.ArmorOutOfRange, ex.Message);
    }

    // ----- Enemy implements ICombatantStats -----

    [Fact]
    public void Create_ImplementsICombatantStats()
    {
        var enemy = DomainEnemy.Create(
            SampleName,
            SampleDescription,
            SampleClass,
            SampleLevel,
            SampleStrengthLevel,
            SampleAgilityLevel,
            SampleIntelligenceLevel,
            SampleCritChanceLevel,
            SampleArmor);

        ICombatantStats stats = enemy;

        Assert.Equal(SampleClass, stats.Class);
        Assert.Equal(SampleLevel, stats.Level);
        Assert.Equal(SampleStrengthLevel, stats.StrengthLevel);
        Assert.Equal(SampleAgilityLevel, stats.AgilityLevel);
        Assert.Equal(SampleIntelligenceLevel, stats.IntelligenceLevel);
        Assert.Equal(SampleCritChanceLevel, stats.CritChanceLevel);
        Assert.Equal(SampleArmor, stats.Armor);
    }
}
