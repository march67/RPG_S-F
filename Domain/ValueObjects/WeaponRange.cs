using BackBase.Domain.Common;

namespace BackBase.Domain.ValueObjects;

public sealed record WeaponRange
{
    public int Min { get; }
    public int Max { get; }
    public double PerLevelGrowth { get; }

    public WeaponRange(int min, int max, double perLevelGrowth)
    {
        if (min < 1 || max < 1 || min > max || perLevelGrowth < 0)
            throw new DomainException("WeaponRange requires Min >= 1, Max >= 1, Min <= Max and PerLevelGrowth >= 0.");

        Min = min;
        Max = max;
        PerLevelGrowth = perLevelGrowth;
    }
}
