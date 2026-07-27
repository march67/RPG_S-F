using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record GeneratedItemOutput(
    int Level,
    CharacterClass CharacterClass,
    ItemRarity Rarity,
    ItemSlot Slot,
    WeaponDamageOutput? WeaponDamage,
    IReadOnlyList<ItemStatBonusOutput> Stats)
{
    public static GeneratedItemOutput FromGenerated(GeneratedItem item) =>
        new(
            item.Level,
            item.CharacterClass,
            item.Rarity,
            item.Slot,
            item.WeaponDamage is null ? null : new WeaponDamageOutput(item.WeaponDamage.Min, item.WeaponDamage.Max),
            item.Stats.Select(s => new ItemStatBonusOutput(s.StatType, s.Value)).ToList());
}
