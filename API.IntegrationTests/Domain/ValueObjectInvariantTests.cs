namespace BackBase.API.IntegrationTests.Domain;

using BackBase.Domain.Common;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

public sealed class ValueObjectInvariantTests
{
    // ----- DamageRange -----

    [Fact]
    public void DamageRange_MaxLessThanMin_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new DamageRange(5, 3));
    }

    [Fact]
    public void DamageRange_NegativeMin_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new DamageRange(-1, 5));
    }

    [Fact]
    public void DamageRange_ZeroZero_IsValid()
    {
        var range = new DamageRange(0, 0);

        Assert.Equal(0, range.Min);
        Assert.Equal(0, range.Max);
    }

    [Fact]
    public void DamageRange_MinBelowMax_IsValid()
    {
        var range = new DamageRange(3, 5);

        Assert.Equal(3, range.Min);
        Assert.Equal(5, range.Max);
    }

    // ----- ItemStatBonus -----

    [Fact]
    public void ItemStatBonus_ZeroValue_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ItemStatBonus(ItemStatType.Strength, 0));
    }

    [Fact]
    public void ItemStatBonus_NegativeValue_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ItemStatBonus(ItemStatType.Strength, -1));
    }

    [Fact]
    public void ItemStatBonus_ValueOne_IsValid()
    {
        var bonus = new ItemStatBonus(ItemStatType.Strength, 1);

        Assert.Equal(ItemStatType.Strength, bonus.StatType);
        Assert.Equal(1, bonus.Value);
    }

    // ----- WeaponRange -----

    [Fact]
    public void WeaponRange_MinBelowOne_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new WeaponRange(0, 5, 0.5));
    }

    [Fact]
    public void WeaponRange_MaxBelowOne_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new WeaponRange(1, 0, 0.5));
    }

    [Fact]
    public void WeaponRange_MinGreaterThanMax_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new WeaponRange(6, 4, 0.5));
    }

    [Fact]
    public void WeaponRange_NegativePerLevelGrowth_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new WeaponRange(2, 5, -0.1));
    }

    [Fact]
    public void WeaponRange_ValidValues_IsValid()
    {
        var range = new WeaponRange(2, 5, 0.5);

        Assert.Equal(2, range.Min);
        Assert.Equal(5, range.Max);
        Assert.Equal(0.5, range.PerLevelGrowth);
    }

    [Fact]
    public void WeaponRange_MinEqualsMaxZeroGrowth_IsValid()
    {
        var range = new WeaponRange(3, 3, 0);

        Assert.Equal(3, range.Min);
        Assert.Equal(3, range.Max);
        Assert.Equal(0, range.PerLevelGrowth);
    }

    // ----- GeneratedItem -----

    [Fact]
    public void GeneratedItem_WeaponSlotWithoutWeaponDamage_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new GeneratedItem(
            1,
            CharacterClass.Warrior,
            ItemRarity.Common,
            ItemSlot.Weapon,
            null,
            []));
    }

    [Fact]
    public void GeneratedItem_NonWeaponSlotWithWeaponDamage_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new GeneratedItem(
            1,
            CharacterClass.Warrior,
            ItemRarity.Common,
            ItemSlot.Helmet,
            new DamageRange(3, 5),
            []));
    }

    [Fact]
    public void GeneratedItem_WeaponSlotWithWeaponDamage_IsValid()
    {
        var weaponDamage = new DamageRange(3, 5);
        var stats = new List<ItemStatBonus> { new(ItemStatType.Strength, 4) };

        var item = new GeneratedItem(
            1,
            CharacterClass.Warrior,
            ItemRarity.Rare,
            ItemSlot.Weapon,
            weaponDamage,
            stats);

        Assert.Equal(ItemSlot.Weapon, item.Slot);
        Assert.Equal(weaponDamage, item.WeaponDamage);
        Assert.Equal(stats, item.Stats);
    }

    [Fact]
    public void GeneratedItem_NonWeaponSlotWithoutWeaponDamage_IsValid()
    {
        var stats = new List<ItemStatBonus> { new(ItemStatType.Agility, 2) };

        var item = new GeneratedItem(
            1,
            CharacterClass.Warrior,
            ItemRarity.Common,
            ItemSlot.Helmet,
            null,
            stats);

        Assert.Equal(ItemSlot.Helmet, item.Slot);
        Assert.Null(item.WeaponDamage);
        Assert.Equal(stats, item.Stats);
    }

    // ----- CharacterClassProfile -----

    private static CharacterClassProfile BuildProfile(
        int dodgeChancePercent,
        int armorPercent,
        int armorPierceChancePercent)
        => new(
            "A sturdy melee fighter.",
            CharacterRole.Tank,
            PrimaryAttribute.Strength,
            10,
            5,
            3,
            new ClassTechnique("Cleave", "Hits multiple foes."),
            dodgeChancePercent,
            armorPercent,
            armorPierceChancePercent);

    [Fact]
    public void CharacterClassProfile_NegativeDodgeChance_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(-1, 20, 10));
    }

    [Fact]
    public void CharacterClassProfile_DodgeChanceAboveHundred_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(101, 20, 10));
    }

    [Fact]
    public void CharacterClassProfile_NegativeArmorPercent_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(10, -1, 10));
    }

    [Fact]
    public void CharacterClassProfile_ArmorPercentAboveHundred_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(10, 101, 10));
    }

    [Fact]
    public void CharacterClassProfile_NegativeArmorPierceChance_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(10, 20, -1));
    }

    [Fact]
    public void CharacterClassProfile_ArmorPierceChanceAboveHundred_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => BuildProfile(10, 20, 101));
    }

    [Fact]
    public void CharacterClassProfile_BoundaryPercentValues_IsValid()
    {
        var profile = BuildProfile(0, 100, 50);

        Assert.Equal(0, profile.DodgeChancePercent);
        Assert.Equal(100, profile.ArmorPercent);
        Assert.Equal(50, profile.ArmorPierceChancePercent);
    }
}
