using BackBase.Domain.Common;
using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record ItemStatBonus
{
    public ItemStatType StatType { get; }
    public int Value { get; }

    public ItemStatBonus(ItemStatType statType, int value)
    {
        if (value < 1)
            throw new DomainException("ItemStatBonus value must be >= 1.");

        StatType = statType;
        Value = value;
    }
}
