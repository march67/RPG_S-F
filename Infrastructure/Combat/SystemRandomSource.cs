using BackBase.Domain.Constants;
using BackBase.Domain.Interfaces;

namespace BackBase.Infrastructure.Combat;

public sealed class SystemRandomSource : IRandomSource
{
    public int NextInt(int minInclusive, int maxInclusive)
        => Random.Shared.Next(minInclusive, maxInclusive + 1);

    public int NextPercent() => Random.Shared.Next(0, GameMath.PercentScale);

    public bool NextBool() => Random.Shared.Next(0, 2) == 0;

    public double NextDouble(double minInclusive, double maxInclusive)
        => minInclusive + Random.Shared.NextDouble() * (maxInclusive - minInclusive);
}
