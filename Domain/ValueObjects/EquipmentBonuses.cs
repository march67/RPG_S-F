using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record EquipmentBonuses(
    int Strength,
    int Agility,
    int Intelligence,
    int Vitality,
    int CritPoints,
    int CritDamage,
    int EquipmentDefense,
    int WeaponMin,
    int WeaponMax)
{
    public static EquipmentBonuses Empty { get; } = new(
        0, 0, 0, 0, 0, 0, 0,
        DerivedStatsFormulas.UnarmedWeaponDamageMin,
        DerivedStatsFormulas.UnarmedWeaponDamageMax);

    public static EquipmentBonuses FromItems(IEnumerable<Item> equippedItems)
    {
        ArgumentNullException.ThrowIfNull(equippedItems);

        var strength = 0;
        var agility = 0;
        var intelligence = 0;
        var vitality = 0;
        var critPoints = 0;
        var critDamage = 0;
        var equipmentDefense = 0;

        var weaponMin = DerivedStatsFormulas.UnarmedWeaponDamageMin;
        var weaponMax = DerivedStatsFormulas.UnarmedWeaponDamageMax;

        foreach (var item in equippedItems)
        {
            if (!item.IsEquipped)
                continue;

            if (item.Slot == ItemSlot.Weapon && item.WeaponDamage is not null)
            {
                weaponMin = item.WeaponDamage.Min;
                weaponMax = item.WeaponDamage.Max;
            }

            foreach (var bonus in item.Stats)
            {
                switch (bonus.StatType)
                {
                    case ItemStatType.Strength:
                        strength += bonus.Value;
                        break;
                    case ItemStatType.Agility:
                        agility += bonus.Value;
                        break;
                    case ItemStatType.Intelligence:
                        intelligence += bonus.Value;
                        break;
                    case ItemStatType.Hp:
                        vitality += bonus.Value;
                        break;
                    case ItemStatType.CritChance:
                        critPoints += bonus.Value;
                        break;
                    case ItemStatType.CritDamage:
                        critDamage += bonus.Value;
                        break;
                    case ItemStatType.Armor:
                        equipmentDefense += bonus.Value;
                        break;
                }
            }
        }

        return new EquipmentBonuses(
            strength,
            agility,
            intelligence,
            vitality,
            critPoints,
            critDamage,
            equipmentDefense,
            weaponMin,
            weaponMax);
    }
}
