using BackBase.Domain.Constants;
using BackBase.Domain.Interfaces;

namespace BackBase.Domain.Services;

public sealed class SeededRandomSource : IRandomSource
{
    private readonly Random _random;

    public SeededRandomSource(int seed)
    {
        _random = new Random(seed);
    }

    public int NextInt(int minInclusive, int maxInclusive) =>
        _random.Next(minInclusive, maxInclusive + 1);

    public int NextPercent() => _random.Next(0, GameMath.PercentScale);

    public bool NextBool() => _random.Next(0, 2) == 0;

    public double NextDouble(double minInclusive, double maxInclusive) =>
        minInclusive + _random.NextDouble() * (maxInclusive - minInclusive);
}
