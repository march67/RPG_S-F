namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Interfaces;

internal sealed class DeterministicRandomSource : IRandomSource
{
    private readonly Queue<int> _intSequence;
    private readonly Queue<int> _percentSequence;
    private readonly Queue<bool> _boolSequence;
    private readonly Queue<double> _doubleSequence;

    public DeterministicRandomSource(
        int[]? intSequence = null,
        int[]? percentSequence = null,
        bool[]? boolSequence = null,
        double[]? doubleSequence = null)
    {
        _intSequence = new Queue<int>(intSequence ?? []);
        _percentSequence = new Queue<int>(percentSequence ?? []);
        _boolSequence = new Queue<bool>(boolSequence ?? []);
        _doubleSequence = new Queue<double>(doubleSequence ?? []);
    }

    public int NextInt(int minInclusive, int maxInclusive)
    {
        if (_intSequence.Count == 0)
            throw new InvalidOperationException(
                "DeterministicRandomSource: NextInt sequence exhausted (test bug)");
        return _intSequence.Dequeue();
    }

    public int NextPercent()
    {
        if (_percentSequence.Count == 0)
            throw new InvalidOperationException(
                "DeterministicRandomSource: NextPercent sequence exhausted (test bug)");
        return _percentSequence.Dequeue();
    }

    public bool NextBool()
    {
        if (_boolSequence.Count == 0)
            throw new InvalidOperationException(
                "DeterministicRandomSource: NextBool sequence exhausted (test bug)");
        return _boolSequence.Dequeue();
    }

    public double NextDouble(double minInclusive, double maxInclusive)
    {
        if (_doubleSequence.Count == 0)
            throw new InvalidOperationException(
                "DeterministicRandomSource: NextDouble sequence exhausted (test bug)");
        return _doubleSequence.Dequeue();
    }
}
