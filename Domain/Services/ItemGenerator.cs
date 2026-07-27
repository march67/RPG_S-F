using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class ItemGenerator
{
    private static readonly ItemStatType[] RandomStatPool =
        Enum.GetValues<ItemStatType>()
            .Where(stat => stat != ItemStatType.Armor)
            .ToArray();

    public static GeneratedItem Generate(
        int level,
        CharacterClass characterClass,
        ItemRarity rarity,
        ItemSlot slot,
        IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        DomainGuards.EnsureValidLevel(level);
        EnsureDefinedClass(characterClass);
        EnsureDefinedRarity(rarity);
        EnsureDefinedSlot(slot);

        var (statCount, statPercent) = ResolveRarityProfile(rarity);

        var pool = (ItemStatType[])RandomStatPool.Clone();
        for (var i = 0; i < statCount; i++)
        {
            var j = rng.NextInt(i, pool.Length - 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        var baseValue = ItemConstants.BaseValue(level);
        var slotStatMultiplier = slot == ItemSlot.Weapon
            ? ItemConstants.WeaponStatMultiplier
            : ItemConstants.NonWeaponStatMultiplier;

        var stats = new List<ItemStatBonus>(statCount);
        for (var i = 0; i < statCount; i++)
        {
            var type = pool[i];
            var value = RoundToPositiveStat(baseValue * slotStatMultiplier * statPercent / GameMath.PercentScale);

            stats.Add(new ItemStatBonus(type, value));
        }

        var weaponDamage = slot == ItemSlot.Weapon
            ? BuildWeaponDamage(baseValue, characterClass, rng)
            : null;

        if (ItemConstants.ArmorBearingSlots.Contains(slot))
            stats.Add(BuildArmorStat(level, characterClass, rarity, rng));

        return new GeneratedItem(level, characterClass, rarity, slot, weaponDamage, stats);
    }

    private static ItemStatBonus BuildArmorStat(
        int level,
        CharacterClass characterClass,
        ItemRarity rarity,
        IRandomSource rng)
    {
        var weight = CharacterClassDefinitions.ClassArmorWeight[characterClass];
        var baseArmor = CharacterClassDefinitions.ArmorBaseFactor * level * weight;

        var (minPercent, maxPercent) = ItemConstants.ArmorRarityRollPercent[rarity];
        var rollPercent = rng.NextInt(minPercent, maxPercent);
        var rarityRoll = rollPercent / (double)GameMath.PercentScale;

        var rolledArmor = RoundToPositiveStat(baseArmor * rarityRoll);

        return new ItemStatBonus(ItemStatType.Armor, rolledArmor);
    }

    private static DamageRange BuildWeaponDamage(double baseValue, CharacterClass characterClass, IRandomSource rng)
    {
        var average = RoundToPositiveStat(
            baseValue * ItemConstants.ClassDamageMultipliers[characterClass] * ItemConstants.WeaponDamageScale);

        var maxDelta = (int)(average * ItemConstants.WeaponDamageMaxSpreadFraction);
        var delta = rng.NextInt(0, maxDelta);
        var min = Math.Max(1, average - delta);
        var max = average + delta;

        return new DamageRange(min, max);
    }

    private static int RoundToPositiveStat(double value) =>
        Math.Max(1, (int)Math.Round(value, MidpointRounding.AwayFromZero));

    private static (int statCount, int statPercent) ResolveRarityProfile(ItemRarity rarity) =>
        rarity switch
        {
            ItemRarity.Common => (ItemConstants.CommonStatCount, ItemConstants.CommonStatPercent),
            ItemRarity.Rare => (ItemConstants.RareStatCount, ItemConstants.RareStatPercent),
            ItemRarity.Legendary => (ItemConstants.LegendaryStatCount, ItemConstants.LegendaryStatPercent),
            _ => throw new DomainException(ItemDomainErrors.UnknownRarity)
        };

    private static void EnsureDefinedClass(CharacterClass characterClass)
    {
        if (!Enum.IsDefined(characterClass))
            throw new DomainException(CommonDomainErrors.UnknownCharacterClass);
    }

    private static void EnsureDefinedRarity(ItemRarity rarity)
    {
        if (!Enum.IsDefined(rarity))
            throw new DomainException(ItemDomainErrors.UnknownRarity);
    }

    private static void EnsureDefinedSlot(ItemSlot slot)
    {
        if (!Enum.IsDefined(slot))
            throw new DomainException(ItemDomainErrors.UnknownSlot);
    }
}
