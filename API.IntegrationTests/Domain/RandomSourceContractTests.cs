namespace BackBase.API.IntegrationTests.Domain;

using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Infrastructure.Combat;

public sealed class RandomSourceContractTests
{
    private const int SampleSize = 100_000;
    private const int MinPercentInclusive = 0;
    private const int MaxPercentInclusive = 99;

    [Fact]
    public void SystemRandomSource_NextPercent_AlwaysInZeroToNinetyNine()
    {
        IRandomSource source = new SystemRandomSource();

        for (var i = 0; i < SampleSize; i++)
        {
            var value = source.NextPercent();
            Assert.InRange(value, MinPercentInclusive, MaxPercentInclusive);
        }
    }

    [Fact]
    public void SeededRandomSource_NextPercent_AlwaysInZeroToNinetyNine()
    {
        IRandomSource source = new SeededRandomSource(seed: 12345);

        for (var i = 0; i < SampleSize; i++)
        {
            var value = source.NextPercent();
            Assert.InRange(value, MinPercentInclusive, MaxPercentInclusive);
        }
    }
}
