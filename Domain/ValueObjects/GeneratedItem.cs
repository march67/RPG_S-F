using BackBase.Domain.Common;
using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record GeneratedItem
{
    public int Level { get; }
    public CharacterClass CharacterClass { get; }
    public ItemRarity Rarity { get; }
    public ItemSlot Slot { get; }
    public DamageRange? WeaponDamage { get; }
    public IReadOnlyList<ItemStatBonus> Stats { get; }

    public GeneratedItem(
        int level,
        CharacterClass characterClass,
        ItemRarity rarity,
        ItemSlot slot,
        DamageRange? weaponDamage,
        IReadOnlyList<ItemStatBonus> stats)
    {
        if ((slot == ItemSlot.Weapon) != (weaponDamage is not null))
            throw new DomainException("A weapon item must have weapon damage, and a non-weapon item must not.");

        Level = level;
        CharacterClass = characterClass;
        Rarity = rarity;
        Slot = slot;
        WeaponDamage = weaponDamage;
        Stats = stats;
    }
}
