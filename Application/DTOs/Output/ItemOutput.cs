using BackBase.Domain.Entities;
using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record ItemOutput(
    Guid Id,
    Guid CharacterId,
    CharacterClass Class,
    ItemSlot Slot,
    ItemRarity Rarity,
    int Level,
    WeaponDamageOutput? WeaponDamage,
    IReadOnlyList<ItemStatBonusOutput> Stats,
    bool IsEquipped)
{
    public static ItemOutput FromEntity(Item item) =>
        new(
            item.Id,
            item.CharacterId,
            item.Class,
            item.Slot,
            item.Rarity,
            item.Level,
            item.WeaponDamage is null ? null : new WeaponDamageOutput(item.WeaponDamage.Min, item.WeaponDamage.Max),
            item.Stats.Select(s => new ItemStatBonusOutput(s.StatType, s.Value)).ToList(),
            item.IsEquipped);
}
