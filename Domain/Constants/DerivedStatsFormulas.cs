using System.Globalization;
using BackBase.Domain.Enums;

namespace BackBase.Domain.Constants;

public static class DerivedStatsFormulas
{
    public const int HpBaseLevelOffset = 5;

    public const int HpDivisor = 12;

    public const int CritChanceCapPercent = 60;
    public const int CritDamageCapPercent = 300;

    public static readonly IReadOnlyDictionary<CharacterClass, decimal> HpClassMultipliers =
        new Dictionary<CharacterClass, decimal>
        {
            [CharacterClass.Warrior] = 4m,
            [CharacterClass.Ranger]  = 2m,
            [CharacterClass.Mage]    = 1m
        };

    public static readonly string HpFormulaTemplate =
        $"({HpBaseLevelOffset} + level + itemVitality) × mainStat × classMultiplier / {HpDivisor}";

    public const decimal DamagePrimaryStatDivisor = 10m;

    public const int UnarmedWeaponDamageMin = 3;
    public const int UnarmedWeaponDamageMax = 5;

    public static readonly string DamageFormulaTemplate = string.Create(
        CultureInfo.InvariantCulture,
        $"(mainStat / {DamagePrimaryStatDivisor:0.#}) × weaponDamage");

    public const int BaseEquipmentDefense = 0;

    public const int NoItemBonus = 0;

    public const int CritDamageBaseFloorPercent = 100;

    public const decimal CritDamageAgilityMultiplier = 12m;

    public const decimal CritDamageItemMultiplier = 2.5m;

    public static readonly string DefenseFormulaTemplate = "equipmentDefense / level";
    public static readonly string EnemyDefenseFormulaTemplate = "min(armor, classCap)";
    public static readonly string CritChanceFormulaTemplate = "critPoints / level";
    public static readonly string CritDamageFormulaTemplate = string.Create(
        CultureInfo.InvariantCulture,
        $"{CritDamageBaseFloorPercent} + {CritDamageAgilityMultiplier:0.#} × agi / level + {CritDamageItemMultiplier:0.#} × item / level");
}
