namespace BackBase.API.IntegrationTests.Item;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

// Item-aware armor stat generation (AB#777 / Task #784). Every assertion is fully deterministic:
// armor-bearing slots draw the armor roll percent from a queue-based DeterministicRandomSource
// (or MaxRollRandomSource for the explicit 120% cap path). We assert on POST-clamp ArmorPercent
// via CharacterStatsCalculator.CalculateDefensePercent, never on raw pre-clamp equipment defense.
[Trait("Category", "Integration")]
public sealed class ArmorGenerationTests
{
    // Fisher-Yates draws j in [i, len-1]; passing j == i is a no-op swap, so position i keeps its type.
    // Sequence [0,1,2] therefore yields Strength, Agility, Intelligence as the random stats.
    private const int StrengthIndex = 0;
    private const int AgilityIndex = 1;
    private const int IntelligenceIndex = 2;
    private const int FullRollPercent = 100;
    private static readonly DateTime TestNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly ItemSlot[] ArmorSlots =
        ItemConstants.ArmorBearingSlots.ToArray();

    private static readonly ItemSlot[] NonArmorSlots =
    {
        ItemSlot.Weapon,
        ItemSlot.Amulet,
        ItemSlot.Ring
    };

    // ----- 1. MaxRoll / full-roll caps EXACTLY on the class cap at reference levels -----

    [Theory]
    [InlineData(CharacterClass.Warrior, 10)]
    [InlineData(CharacterClass.Warrior, 50)]
    [InlineData(CharacterClass.Warrior, 100)]
    [InlineData(CharacterClass.Ranger, 10)]
    [InlineData(CharacterClass.Ranger, 50)]
    [InlineData(CharacterClass.Ranger, 100)]
    [InlineData(CharacterClass.Mage, 10)]
    [InlineData(CharacterClass.Mage, 50)]
    [InlineData(CharacterClass.Mage, 100)]
    public void FiveArmorItemsAt100Percent_DefensePercentLandsExactlyOnClassCap(
        CharacterClass characterClass, int level)
    {
        // 100% roll: per-item armor = round(2 * level * weight) = 2*level*weight (exact integer).
        // Summed over 5 slots = 10*level*weight; defense = sum/level = 10*weight = the class cap.
        var equipmentDefense = SumArmorOverAllSlots(
            level, characterClass, ItemRarity.Common, () => FullRollSource());

        var defensePercent = CharacterStatsCalculator.CalculateDefensePercent(
            characterClass, level, equipmentDefense);

        var classCap = CharacterClassDefinitions.Profiles[characterClass].ArmorPercent;
        Assert.Equal(classCap, defensePercent);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior, 10)]
    [InlineData(CharacterClass.Warrior, 50)]
    [InlineData(CharacterClass.Warrior, 100)]
    [InlineData(CharacterClass.Ranger, 10)]
    [InlineData(CharacterClass.Ranger, 50)]
    [InlineData(CharacterClass.Ranger, 100)]
    [InlineData(CharacterClass.Mage, 10)]
    [InlineData(CharacterClass.Mage, 50)]
    [InlineData(CharacterClass.Mage, 100)]
    public void FiveArmorItemsAtMaxRoll_DefensePercentClampsToClassCap(
        CharacterClass characterClass, int level)
    {
        // MaxRoll = 120% (Legendary max). Raw defense exceeds the cap, so the clamp pins it to the cap.
        var equipmentDefense = SumArmorOverAllSlots(
            level, characterClass, ItemRarity.Legendary, () => new MaxRollRandomSource());

        var defensePercent = CharacterStatsCalculator.CalculateDefensePercent(
            characterClass, level, equipmentDefense);

        var classCap = CharacterClassDefinitions.Profiles[characterClass].ArmorPercent;
        Assert.Equal(classCap, defensePercent);

        // Sanity: the raw (pre-clamp) defense really did exceed the cap, so the clamp is exercised.
        Assert.True(equipmentDefense / level > classCap);
    }

    // ----- 2. Armor is EXCLUDED from the random stat pool, yet every armor-bearing item carries one -----

    [Theory]
    [InlineData(ItemSlot.Helmet)]
    [InlineData(ItemSlot.Chest)]
    [InlineData(ItemSlot.Gloves)]
    [InlineData(ItemSlot.Boots)]
    [InlineData(ItemSlot.Belt)]
    public void CommonArmorItem_RandomStatNeverArmor_AndExactlyOneArmorStat(ItemSlot slot)
    {
        // Walk every possible random-stat position (shuffle target) for a Common item across many levels.
        // The random pool excludes Armor, so the shuffled stat is NEVER Armor, yet the item always
        // carries exactly one appended Armor stat.
        var randomPoolSize = Enum.GetValues<ItemStatType>().Count(t => t != ItemStatType.Armor);

        for (var level = 1; level <= 100; level += 7)
        {
            for (var shuffleTarget = 0; shuffleTarget < randomPoolSize; shuffleTarget++)
            {
                var rng = new DeterministicRandomSource(intSequence: [shuffleTarget, FullRollPercent]);
                var item = ItemGenerator.Generate(
                    level, CharacterClass.Warrior, ItemRarity.Common, slot, rng);

                var randomStats = item.Stats.Where(s => s.StatType != ItemStatType.Armor).ToList();
                Assert.Single(randomStats);
                Assert.NotEqual(ItemStatType.Armor, randomStats[0].StatType);
                Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
            }
        }
    }

    // ----- 3. Non-armor slots (Weapon/Amulet/Ring) carry ZERO Armor stats -----

    [Theory]
    [InlineData(ItemSlot.Weapon)]
    [InlineData(ItemSlot.Amulet)]
    [InlineData(ItemSlot.Ring)]
    public void NonArmorSlot_Common_HasNoArmorStat(ItemSlot slot)
    {
        // Weapon: 1 shuffle draw + 1 weapon-delta draw. Amulet/Ring: 1 shuffle draw only.
        var intSequence = slot == ItemSlot.Weapon
            ? new[] { StrengthIndex, 0 }
            : new[] { StrengthIndex };
        var rng = new DeterministicRandomSource(intSequence: intSequence);

        var item = ItemGenerator.Generate(20, CharacterClass.Warrior, ItemRarity.Common, slot, rng);

        Assert.DoesNotContain(item.Stats, s => s.StatType == ItemStatType.Armor);
    }

    [Theory]
    [InlineData(ItemSlot.Weapon, ItemRarity.Legendary)]
    [InlineData(ItemSlot.Amulet, ItemRarity.Legendary)]
    [InlineData(ItemSlot.Ring, ItemRarity.Legendary)]
    public void NonArmorSlot_Legendary_HasNoArmorStat(ItemSlot slot, ItemRarity rarity)
    {
        // Legendary -> 3 shuffle draws; Weapon adds 1 delta draw. No armor draw for non-armor slots.
        var intSequence = slot == ItemSlot.Weapon
            ? new[] { StrengthIndex, AgilityIndex, IntelligenceIndex, 0 }
            : new[] { StrengthIndex, AgilityIndex, IntelligenceIndex };
        var rng = new DeterministicRandomSource(intSequence: intSequence);

        var item = ItemGenerator.Generate(40, CharacterClass.Mage, rarity, slot, rng);

        Assert.DoesNotContain(item.Stats, s => s.StatType == ItemStatType.Armor);
    }

    // ----- 4. Per-class / per-rarity armor value matches RoundToPositiveStat(2*level*weight*pct/100) -----

    [Theory]
    [InlineData(CharacterClass.Warrior, ItemRarity.Common, 10, 50)]
    [InlineData(CharacterClass.Warrior, ItemRarity.Common, 10, 100)]
    [InlineData(CharacterClass.Warrior, ItemRarity.Rare, 25, 70)]
    [InlineData(CharacterClass.Warrior, ItemRarity.Rare, 25, 110)]
    [InlineData(CharacterClass.Warrior, ItemRarity.Legendary, 50, 80)]
    [InlineData(CharacterClass.Warrior, ItemRarity.Legendary, 50, 120)]
    [InlineData(CharacterClass.Ranger, ItemRarity.Common, 33, 87)]
    [InlineData(CharacterClass.Ranger, ItemRarity.Legendary, 100, 99)]
    [InlineData(CharacterClass.Mage, ItemRarity.Rare, 7, 105)]
    [InlineData(CharacterClass.Mage, ItemRarity.Legendary, 60, 113)]
    public void ArmorStatValue_MatchesFormula_ForSeededRollPercent(
        CharacterClass characterClass, ItemRarity rarity, int level, int rollPercent)
    {
        var (minPercent, maxPercent) = ItemConstants.ArmorRarityRollPercent[rarity];
        Assert.InRange(rollPercent, minPercent, maxPercent);

        var rng = new DeterministicRandomSource(intSequence: ShuffleThenArmor(rarity, rollPercent));

        var item = ItemGenerator.Generate(level, characterClass, rarity, ItemSlot.Chest, rng);

        var armor = Assert.Single(item.Stats, s => s.StatType == ItemStatType.Armor);
        var expected = ExpectedArmorValue(characterClass, level, rollPercent);
        Assert.Equal(expected, armor.Value);
    }

    // ----- 5. Enemy armor flows through Enemy.Armor (AB#796): snapshot reflects the persisted value
    //         clamped to the class cap -----

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void EnemySnapshot_ArmorPercent_ReflectsPersistedArmorClampedToClassCap(CharacterClass characterClass)
    {
        const int level = 40;
        var classCap = CharacterClassDefinitions.Profiles[characterClass].ArmorPercent;

        var enemy = Enemy.Create(
            "Regression Foe",
            description: null,
            characterClass,
            level,
            strengthLevel: 5,
            agilityLevel: 5,
            intelligenceLevel: 5,
            critChanceLevel: 1,
            armor: classCap);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(classCap, snapshot.ArmorPercent);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void EnemySnapshot_ArmorPercentZero_NoLongerGetsFreeClassCap(CharacterClass characterClass)
    {
        const int level = 40;
        var enemy = Enemy.Create(
            "Regression Foe",
            description: null,
            characterClass,
            level,
            strengthLevel: 5,
            agilityLevel: 5,
            intelligenceLevel: 5,
            critChanceLevel: 1,
            armor: 0);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(0, snapshot.ArmorPercent);
    }

    // ----- 6. EquipmentBonuses accumulates Armor across equipped items; unequipped do not contribute -----

    [Fact]
    public void EquipmentBonuses_FromItems_SumsArmorAcrossEquippedArmorItems()
    {
        // Use the public Character API (Equip marks items equipped; MarkEquipped is internal).
        const int level = 30;
        var character = Character.Create("ArmorHero", CharacterClass.Warrior, Guid.NewGuid(), TestNow);

        var helmet = ArmorItem(character.Id, level, ItemSlot.Helmet, FullRollPercent);
        var chest = ArmorItem(character.Id, level, ItemSlot.Chest, FullRollPercent);
        var boots = ArmorItem(character.Id, level, ItemSlot.Boots, FullRollPercent);

        character.TryAddItem(helmet);
        character.TryAddItem(chest);
        character.TryAddItem(boots);
        character.Equip(helmet.Id);
        character.Equip(chest.Id);
        character.Equip(boots.Id);

        var expected = ArmorValueOf(helmet) + ArmorValueOf(chest) + ArmorValueOf(boots);

        var bonuses = character.GetEquipmentBonuses();

        Assert.Equal(expected, bonuses.EquipmentDefense);
    }

    [Fact]
    public void EquipmentBonuses_FromItems_UnequippedArmorItemsDoNotContribute()
    {
        const int level = 30;
        var character = Character.Create("ArmorHero", CharacterClass.Warrior, Guid.NewGuid(), TestNow);

        var equipped = ArmorItem(character.Id, level, ItemSlot.Helmet, FullRollPercent);
        var unequipped = ArmorItem(character.Id, level, ItemSlot.Chest, FullRollPercent);

        character.TryAddItem(equipped);
        character.TryAddItem(unequipped);
        character.Equip(equipped.Id);

        var bonuses = character.GetEquipmentBonuses();

        // Only the equipped item's armor is summed; the unequipped one is ignored.
        Assert.Equal(ArmorValueOf(equipped), bonuses.EquipmentDefense);
        Assert.True(ArmorValueOf(unequipped) > 0);
    }

    // ----- helpers -----

    private static int ExpectedArmorValue(CharacterClass characterClass, int level, int rollPercent)
    {
        var weight = CharacterClassDefinitions.ClassArmorWeight[characterClass];
        var baseArmor = CharacterClassDefinitions.ArmorBaseFactor * level * weight;
        var value = baseArmor * (rollPercent / (double)GameMath.PercentScale);
        return Math.Max(1, (int)Math.Round(value, MidpointRounding.AwayFromZero));
    }

    private static int SumArmorOverAllSlots(
        int level, CharacterClass characterClass, ItemRarity rarity, Func<IRandomSource> sourceFactory)
    {
        var total = 0;
        foreach (var slot in ArmorSlots)
        {
            var item = ItemGenerator.Generate(level, characterClass, rarity, slot, sourceFactory());
            total += item.Stats
                .Where(s => s.StatType == ItemStatType.Armor)
                .Sum(s => s.Value);
        }

        return total;
    }

    private static DeterministicRandomSource FullRollSource() =>
        // Common armor-bearing slot: 1 shuffle draw (no-op keeps Strength) + 1 armor roll draw at 100%.
        new(intSequence: [StrengthIndex, FullRollPercent]);

    private static int[] ShuffleThenArmor(ItemRarity rarity, int rollPercent) => rarity switch
    {
        ItemRarity.Common => new[] { StrengthIndex, rollPercent },
        ItemRarity.Rare => new[] { StrengthIndex, AgilityIndex, rollPercent },
        ItemRarity.Legendary => new[] { StrengthIndex, AgilityIndex, IntelligenceIndex, rollPercent },
        _ => throw new ArgumentOutOfRangeException(nameof(rarity))
    };

    private static Item ArmorItem(Guid characterId, int level, ItemSlot slot, int rollPercent)
    {
        var rng = new DeterministicRandomSource(intSequence: [StrengthIndex, rollPercent]);
        var generated = ItemGenerator.Generate(level, CharacterClass.Warrior, ItemRarity.Common, slot, rng);
        return Item.FromGenerated(generated, characterId);
    }

    private static int ArmorValueOf(Item item) =>
        item.Stats.Where(s => s.StatType == ItemStatType.Armor).Sum(s => s.Value);
}
