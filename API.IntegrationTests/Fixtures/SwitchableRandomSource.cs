namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Combat;

// Process-wide IRandomSource installed by the test factory in place of SystemRandomSource.
// By default it delegates to a real SystemRandomSource, so every test that does NOT configure
// an override behaves exactly as production. A test can install a deterministic override for the
// duration of a single call and MUST reset it afterwards (the "Integration" collection runs its
// tests sequentially, so a single shared instance is safe as long as each test cleans up).
public sealed class SwitchableRandomSource : IRandomSource
{
    private static readonly IRandomSource Default = new SystemRandomSource();

    private IRandomSource _current = Default;

    public void Override(IRandomSource source) => _current = source;

    public void Reset() => _current = Default;

    public int NextInt(int minInclusive, int maxInclusive) => _current.NextInt(minInclusive, maxInclusive);

    public int NextPercent() => _current.NextPercent();

    public bool NextBool() => _current.NextBool();

    public double NextDouble(double minInclusive, double maxInclusive)
        => _current.NextDouble(minInclusive, maxInclusive);
}
