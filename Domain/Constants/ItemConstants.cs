using BackBase.Domain.Enums;

namespace BackBase.Domain.Constants;

public static class ItemConstants
{
    public const int MaxUnequippedItems = 16;

    public const int CommonStatCount = 1;
    public const int RareStatCount = 2;
    public const int LegendaryStatCount = 3;

    public const int CommonStatPercent = 100;
    public const int RareStatPercent = 60;
    public const int LegendaryStatPercent = 50;

    public const double WeaponStatMultiplier = 2.0;
    public const double NonWeaponStatMultiplier = 1.0;

    public const double WeaponDamageMaxSpreadFraction = 0.7;

    public const double WeaponDamageScale = 1.0;

    public const double BaseValueLevelExponent = 0.96;
    public const int BaseValueOffset = 2;

    public static double BaseValue(int level) =>
        BaseValueOffset + Math.Pow(level, BaseValueLevelExponent);

    public static readonly IReadOnlySet<ItemSlot> ArmorBearingSlots = new HashSet<ItemSlot>
    {
        ItemSlot.Helmet,
        ItemSlot.Chest,
        ItemSlot.Gloves,
        ItemSlot.Boots,
        ItemSlot.Belt
    };

    public static readonly IReadOnlyDictionary<ItemRarity, (int MinPercent, int MaxPercent)> ArmorRarityRollPercent =
        new Dictionary<ItemRarity, (int MinPercent, int MaxPercent)>
        {
            [ItemRarity.Common] = (50, 100),
            [ItemRarity.Rare] = (70, 110),
            [ItemRarity.Legendary] = (80, 120)
        };

    public static readonly IReadOnlyDictionary<CharacterClass, double> ClassDamageMultipliers =
        new Dictionary<CharacterClass, double>
        {
            [CharacterClass.Warrior] = 1.0,
            [CharacterClass.Ranger] = 2.05,
            [CharacterClass.Mage] = 6.0
        };
}
