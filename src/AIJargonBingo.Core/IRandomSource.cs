namespace AIJargonBingo.Core;

public interface IRandomSource
{
    int Next(int exclusiveMax);
}

public sealed class SeededRandomSource : IRandomSource
{
    private readonly Random _random;

    public SeededRandomSource(int seed)
    {
        _random = new Random(seed);
    }

    public int Next(int exclusiveMax) => _random.Next(exclusiveMax);
}
