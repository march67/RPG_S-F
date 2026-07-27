using BackBase.Domain.Constants;
using BackBase.Domain.Interfaces;

namespace BackBase.Domain.Services;

public sealed class MaxRollRandomSource : IRandomSource
{
    public int NextInt(int minInclusive, int maxInclusive) => maxInclusive;

    public int NextPercent() => GameMath.PercentScale - 1;

    public bool NextBool() => true;

    public double NextDouble(double minInclusive, double maxInclusive) => maxInclusive;
}
