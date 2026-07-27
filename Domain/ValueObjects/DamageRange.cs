using BackBase.Domain.Common;

namespace BackBase.Domain.ValueObjects;

public sealed record DamageRange
{
    public int Min { get; }
    public int Max { get; }

    public DamageRange(int min, int max)
    {
        if (min < 0 || max < min)
            throw new DomainException("DamageRange requires Min >= 0 and Max >= Min.");

        Min = min;
        Max = max;
    }
}
