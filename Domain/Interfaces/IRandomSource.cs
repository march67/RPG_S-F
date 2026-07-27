namespace BackBase.Domain.Interfaces;

public interface IRandomSource
{
    int NextInt(int minInclusive, int maxInclusive);

    int NextPercent();

    bool NextBool();

    double NextDouble(double minInclusive, double maxInclusive);
}
