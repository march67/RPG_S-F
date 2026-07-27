using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Entities;

public sealed class Item : Entity
{
    private readonly List<ItemStatBonus> _stats = new();

    public Guid CharacterId { get; private set; }
    public CharacterClass Class { get; private set; }
    public ItemSlot Slot { get; private set; }
    public ItemRarity Rarity { get; private set; }
    public int Level { get; private set; }
    public DamageRange? WeaponDamage { get; private set; }
    public IReadOnlyCollection<ItemStatBonus> Stats => _stats.AsReadOnly();
    public bool IsEquipped { get; private set; }

    private Item()
    {
    }

    public static Item FromGenerated(GeneratedItem generated, Guid characterId)
    {
        ArgumentNullException.ThrowIfNull(generated);
        if (characterId == Guid.Empty)
            throw new DomainException(ItemDomainErrors.CharacterIdRequired);
        if (!Enum.IsDefined(generated.CharacterClass))
            throw new DomainException(CommonDomainErrors.UnknownCharacterClass);

        var item = new Item
        {
            Id = Guid.NewGuid(),
            CharacterId = characterId,
            Class = generated.CharacterClass,
            Slot = generated.Slot,
            Rarity = generated.Rarity,
            Level = generated.Level,
            WeaponDamage = generated.WeaponDamage,
            IsEquipped = false
        };

        item._stats.AddRange(generated.Stats);

        return item;
    }

    internal void MarkEquipped() => IsEquipped = true;

    internal void MarkUnequipped() => IsEquipped = false;
}
