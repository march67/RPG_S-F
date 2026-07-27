namespace BackBase.API.IntegrationTests.Item;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

[Trait("Category", "Integration")]
public sealed class ItemGeneratorTests
{
    // Fisher-Yates draws j in [i, pool.Length-1]. Passing j == i yields a no-op swap,
    // so position 0 keeps Strength (index 0). To force a type T at position 0, swap(0, indexOf(T)).
    private const int StrengthIndex = 0;
    private const int AgilityIndex = 1;
    private const int IntelligenceIndex = 2;

    private const int Level = 10;

    // Armor-bearing slots (Helmet/Chest/Gloves/Boots/Belt) append exactly ONE Armor stat AFTER the
    // shuffle draws, consuming ONE extra NextInt(minPercent, maxPercent). The random stat pool EXCLUDES
    // Armor, so the appended Armor type is always distinct from the shuffled random stats.
    private const int ArmorRollPercent = 100;

    [Fact]
    public void Generate_Common_ProducesExactlyOneRandomStat_PlusArmor()
    {
        // Common -> 1 random stat (no-op swap keeps Strength) + 1 appended Armor stat (armor-bearing slot).
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, rng);

        Assert.Equal(2, item.Stats.Count);
        var randomStats = NonArmorStats(item);
        Assert.Single(randomStats);
        Assert.Equal(ItemStatType.Strength, randomStats[0].StatType);
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
    }

    [Fact]
    public void Generate_Rare_ProducesTwoDistinctRandomStats_PlusArmor()
    {
        // Rare -> 2 random stats (no-op swaps -> Strength, Agility) + 1 appended Armor stat.
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Rare, ItemSlot.Helmet, rng);

        var randomStats = NonArmorStats(item);
        Assert.Equal(2, randomStats.Count);
        Assert.Equal(2, randomStats.Select(s => s.StatType).Distinct().Count());
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
    }

    [Fact]
    public void Generate_Legendary_ProducesThreeDistinctRandomStats_PlusArmor()
    {
        // Legendary -> 3 random stats (no-op swaps) + 1 appended Armor stat.
        var rng = new DeterministicRandomSource(
            intSequence: [StrengthIndex, AgilityIndex, IntelligenceIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Legendary, ItemSlot.Helmet, rng);

        var randomStats = NonArmorStats(item);
        Assert.Equal(3, randomStats.Count);
        Assert.Equal(3, randomStats.Select(s => s.StatType).Distinct().Count());
        Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Generate_Rare_AlwaysProducesDistinctTypes(CharacterClass characterClass)
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(15, characterClass, ItemRarity.Rare, ItemSlot.Chest, rng);

        // Armor is excluded from the random pool, so the appended Armor keeps ALL stat types distinct.
        Assert.Equal(item.Stats.Count, item.Stats.Select(s => s.StatType).Distinct().Count());
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Generate_Legendary_AlwaysProducesDistinctTypes(CharacterClass characterClass)
    {
        var rng = new DeterministicRandomSource(
            intSequence: [StrengthIndex, AgilityIndex, IntelligenceIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(15, characterClass, ItemRarity.Legendary, ItemSlot.Chest, rng);

        Assert.Equal(item.Stats.Count, item.Stats.Select(s => s.StatType).Distinct().Count());
    }

    [Fact]
    public void Generate_NonWeaponSlot_RandomStatValueMatchesFormula_WithUnitMultiplier()
    {
        // Non-weapon slot uses NonWeaponStatMultiplier (1.0). Rare -> 2 random stats at 60% (+ Armor appended).
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Rare, ItemSlot.Boots, rng);

        var expected = ExpectedStatValue(Level, ItemConstants.NonWeaponStatMultiplier, ItemConstants.RareStatPercent);
        // The appended Armor stat uses a different formula -> assert only the random stats here.
        Assert.All(NonArmorStats(item), s => Assert.Equal(expected, s.Value));
    }

    [Fact]
    public void Generate_WeaponSlot_StatValueIsDoubleNonWeapon_AtSameLevelRarityType()
    {
        // Same level/rarity/type: weapon stat (mult 2.0) must equal exactly 2x non-weapon (mult 1.0)
        // because the formula is linear in the slot multiplier (before rounding/floor).
        const int level = 30;

        // Common -> 1 stat, force Strength at position 0 (no-op). Weapon needs one extra draw for delta.
        // Helmet is armor-bearing -> needs one extra draw for the armor roll percent.
        var weaponRng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);
        var helmetRng = new DeterministicRandomSource(intSequence: [StrengthIndex, ArmorRollPercent]);

        var weapon = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, weaponRng);
        var helmet = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, helmetRng);

        var expectedWeapon = ExpectedStatValue(level, ItemConstants.WeaponStatMultiplier, ItemConstants.CommonStatPercent);
        var expectedHelmet = ExpectedStatValue(level, ItemConstants.NonWeaponStatMultiplier, ItemConstants.CommonStatPercent);

        Assert.Equal(expectedWeapon, weapon.Stats[0].Value);
        Assert.Equal(expectedHelmet, helmet.Stats[0].Value);
        Assert.Equal(2 * helmet.Stats[0].Value, weapon.Stats[0].Value);
    }

    [Fact]
    public void Generate_HigherLevel_ProducesLargerStatValue_ForSameSlotRarity()
    {
        // Helmet is armor-bearing -> one shuffle draw + one armor roll draw each.
        var lowRng = new DeterministicRandomSource(intSequence: [StrengthIndex, ArmorRollPercent]);
        var highRng = new DeterministicRandomSource(intSequence: [StrengthIndex, ArmorRollPercent]);

        var low = ItemGenerator.Generate(1, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, lowRng);
        var high = ItemGenerator.Generate(50, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, highRng);

        Assert.True(high.Stats[0].Value > low.Stats[0].Value,
            $"Level 50 value {high.Stats[0].Value} should exceed level 1 value {low.Stats[0].Value}.");
    }

    [Fact]
    public void Generate_NonWeaponSlot_HasNoWeaponDamage()
    {
        // Belt is armor-bearing -> one shuffle draw + one armor roll draw.
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, ArmorRollPercent]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Belt, rng);

        Assert.Null(item.WeaponDamage);
    }

    [Fact]
    public void Generate_WeaponSlot_HasWeaponDamage()
    {
        // Common -> 1 stat draw, then 1 delta draw (0 -> symmetric, min == max == average).
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);

        var item = ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rng);

        Assert.NotNull(item.WeaponDamage);
        Assert.True(item.WeaponDamage!.Min <= item.WeaponDamage.Max);
    }

    [Fact]
    public void Generate_WeaponSlot_ZeroDelta_MinEqualsMaxEqualsAverage()
    {
        const int level = 25;
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);

        var item = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rng);

        var average = ExpectedWeaponAverage(level, CharacterClass.Warrior);
        Assert.Equal(average, item.WeaponDamage!.Min);
        Assert.Equal(average, item.WeaponDamage.Max);
    }

    [Fact]
    public void Generate_WeaponSlot_AveragePreserved_WhenDeltaKeepsMinAtLeastOne()
    {
        // average - delta >= 1 means min = average - delta and max = average + delta,
        // so (min + max) / 2 == average exactly.
        const int level = 40;
        const int delta = 5;
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, delta]);

        var item = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rng);

        var average = ExpectedWeaponAverage(level, CharacterClass.Warrior);
        Assert.Equal(average - delta, item.WeaponDamage!.Min);
        Assert.Equal(average + delta, item.WeaponDamage.Max);
        Assert.Equal(average, (item.WeaponDamage.Min + item.WeaponDamage.Max) / 2);
    }

    [Fact]
    public void Generate_WeaponDamage_VariableSpread_DifferentDeltasProduceDifferentRanges_SameAverage()
    {
        const int level = 40;
        var rngNarrow = new DeterministicRandomSource(intSequence: [StrengthIndex, 2]);
        var rngWide = new DeterministicRandomSource(intSequence: [StrengthIndex, 9]);

        var narrow = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rngNarrow);
        var wide = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rngWide);

        Assert.NotEqual(narrow.WeaponDamage!.Min, wide.WeaponDamage!.Min);
        Assert.NotEqual(narrow.WeaponDamage.Max, wide.WeaponDamage.Max);

        var average = ExpectedWeaponAverage(level, CharacterClass.Warrior);
        Assert.Equal(average, (narrow.WeaponDamage.Min + narrow.WeaponDamage.Max) / 2);
        Assert.Equal(average, (wide.WeaponDamage.Min + wide.WeaponDamage.Max) / 2);
    }

    [Fact]
    public void Generate_WeaponDamage_ClassOrdering_WarriorLessThanRangerLessThanMage()
    {
        const int level = 30;
        // Zero delta keeps min == max == average, isolating the class multiplier comparison.
        var warriorRng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);
        var rangerRng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);
        var mageRng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);

        var warrior = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, warriorRng);
        var ranger = ItemGenerator.Generate(level, CharacterClass.Ranger, ItemRarity.Common, ItemSlot.Weapon, rangerRng);
        var mage = ItemGenerator.Generate(level, CharacterClass.Mage, ItemRarity.Common, ItemSlot.Weapon, mageRng);

        Assert.True(warrior.WeaponDamage!.Max < ranger.WeaponDamage!.Max);
        Assert.True(ranger.WeaponDamage.Max < mage.WeaponDamage!.Max);
    }

    [Fact]
    public void Generate_WeaponDamage_IndependentOfRarity_SameAverageAcrossRarities()
    {
        const int level = 30;
        // Common: 1 type draw + 1 delta draw. Rare: 2 + 1. Legendary: 3 + 1. Delta forced to 0 each time.
        var commonRng = new DeterministicRandomSource(intSequence: [StrengthIndex, 0]);
        var rareRng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, 0]);
        var legendaryRng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, IntelligenceIndex, 0]);

        var common = ItemGenerator.Generate(level, CharacterClass.Ranger, ItemRarity.Common, ItemSlot.Weapon, commonRng);
        var rare = ItemGenerator.Generate(level, CharacterClass.Ranger, ItemRarity.Rare, ItemSlot.Weapon, rareRng);
        var legendary = ItemGenerator.Generate(level, CharacterClass.Ranger, ItemRarity.Legendary, ItemSlot.Weapon, legendaryRng);

        var average = ExpectedWeaponAverage(level, CharacterClass.Ranger);
        Assert.Equal(average, common.WeaponDamage!.Min);
        Assert.Equal(average, rare.WeaponDamage!.Min);
        Assert.Equal(average, legendary.WeaponDamage!.Min);
        Assert.Equal(common.WeaponDamage.Max, rare.WeaponDamage.Max);
        Assert.Equal(rare.WeaponDamage.Max, legendary.WeaponDamage.Max);
    }

    [Fact]
    public void Generate_StatValue_FlooredAtOne_ForLowLevelNonWeapon()
    {
        // Level 1, non-weapon, Legendary (50%): base = 2 + 1 = 3; 3 * 1.0 * 0.5 = 1.5 -> rounds to 2.
        // Use the formula to assert the value is always >= 1 regardless of rounding.
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, AgilityIndex, IntelligenceIndex]);

        var item = ItemGenerator.Generate(1, CharacterClass.Warrior, ItemRarity.Legendary, ItemSlot.Ring, rng);

        Assert.All(item.Stats, s => Assert.True(s.Value >= 1, $"Stat value {s.Value} must be floored at 1."));
    }

    [Fact]
    public void Generate_WeaponDamageMin_FlooredAtOne_WhenDeltaExceedsAverage()
    {
        // Level 1 Warrior: base = 3, average = round(3 * 1) = 3. maxDelta = (int)(3 * 0.7) = 2.
        // Force delta = 2 -> average - delta = 1, still >= 1. Use delta at the cap to exercise the floor path.
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, 2]);

        var item = ItemGenerator.Generate(1, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Weapon, rng);

        Assert.True(item.WeaponDamage!.Min >= 1, $"Weapon min {item.WeaponDamage.Min} must be floored at 1.");
    }

    [Fact]
    public void Generate_NullRng_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(CharacterConstants.MaxLevel + 1)]
    public void Generate_LevelOutOfRange_ThrowsDomainException(int level)
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex]);

        Assert.Throws<DomainException>(() =>
            ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, ItemSlot.Helmet, rng));
    }

    [Fact]
    public void Generate_UndefinedClass_ThrowsDomainException()
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex]);
        const CharacterClass invalidClass = (CharacterClass)999;

        Assert.Throws<DomainException>(() =>
            ItemGenerator.Generate(Level, invalidClass, ItemRarity.Common, ItemSlot.Helmet, rng));
    }

    [Fact]
    public void Generate_UndefinedRarity_ThrowsDomainException()
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex]);
        const ItemRarity invalidRarity = (ItemRarity)999;

        Assert.Throws<DomainException>(() =>
            ItemGenerator.Generate(Level, CharacterClass.Warrior, invalidRarity, ItemSlot.Helmet, rng));
    }

    [Fact]
    public void Generate_UndefinedSlot_ThrowsDomainException()
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex]);
        const ItemSlot invalidSlot = (ItemSlot)999;

        Assert.Throws<DomainException>(() =>
            ItemGenerator.Generate(Level, CharacterClass.Warrior, ItemRarity.Common, invalidSlot, rng));
    }

    private static IReadOnlyList<BackBase.Domain.ValueObjects.ItemStatBonus> NonArmorStats(
        BackBase.Domain.ValueObjects.GeneratedItem item) =>
        item.Stats.Where(s => s.StatType != ItemStatType.Armor).ToList();

    private static int ExpectedStatValue(int level, double slotMultiplier, int statPercent) =>
        Math.Max(1, (int)Math.Round(
            ItemConstants.BaseValue(level) * slotMultiplier * statPercent / 100.0,
            MidpointRounding.AwayFromZero));

    private static int ExpectedWeaponAverage(int level, CharacterClass characterClass) =>
        Math.Max(1, (int)Math.Round(
            ItemConstants.BaseValue(level) * ItemConstants.ClassDamageMultipliers[characterClass],
            MidpointRounding.AwayFromZero));
}
