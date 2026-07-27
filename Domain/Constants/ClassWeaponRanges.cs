using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Constants;

public static class ClassWeaponRanges
{
    public const int WarriorWeaponDamageMin = 2;
    public const int WarriorWeaponDamageMax = 3;
    public const double WarriorWeaponDamagePerLevelGrowth = 0.08;

    public const int RangerWeaponDamageMin = 4;
    public const int RangerWeaponDamageMax = 7;
    public const double RangerWeaponDamagePerLevelGrowth = 0.10;

    public const int MageWeaponDamageMin = 9;
    public const int MageWeaponDamageMax = 11;
    public const double MageWeaponDamagePerLevelGrowth = 0.32;

    public static readonly IReadOnlyDictionary<CharacterClass, WeaponRange> RangesByClass =
        new Dictionary<CharacterClass, WeaponRange>
        {
            [CharacterClass.Warrior] = new(
                WarriorWeaponDamageMin,
                WarriorWeaponDamageMax,
                WarriorWeaponDamagePerLevelGrowth),
            [CharacterClass.Ranger] = new(
                RangerWeaponDamageMin,
                RangerWeaponDamageMax,
                RangerWeaponDamagePerLevelGrowth),
            [CharacterClass.Mage] = new(
                MageWeaponDamageMin,
                MageWeaponDamageMax,
                MageWeaponDamagePerLevelGrowth)
        };
}
