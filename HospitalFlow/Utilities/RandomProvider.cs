using System;
using System.Threading;

namespace HospitalFlow.Utilities;

public sealed class RandomProvider
{
    private readonly Random? _seededRandom;
    private readonly Lock _lock = new();

    public RandomProvider(int? seed = null)
    {
        if (seed.HasValue)
        {
            _seededRandom = new Random(seed.Value);
        }
    }

    public bool IsSeeded => _seededRandom is not null;

    public int NextInt(int minInclusive, int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minInclusive, maxExclusive);

        if (_seededRandom is null)
        {
            return Random.Shared.Next(minInclusive, maxExclusive);
        }

        // System.Threading.Lock protegge l'istanza Random con seed (non thread-safe) per garantire riproducibilità.
        lock (_lock)
        {
            return _seededRandom.Next(minInclusive, maxExclusive);
        }
    }

    public double NextDouble()
    {
        if (_seededRandom is null)
        {
            return Random.Shared.NextDouble();
        }

        lock (_lock)
        {
            return _seededRandom.NextDouble();
        }
    }

    public int NextDelayMs(int minInclusive, int maxInclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minInclusive);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minInclusive, maxInclusive);

        if (minInclusive == maxInclusive)
        {
            return minInclusive;
        }

        if (maxInclusive < int.MaxValue)
        {
            return NextInt(minInclusive, maxInclusive + 1);
        }

        // Gestisce il limite superiore int.MaxValue evitando overflow sul +1.
        if (_seededRandom is null)
        {
            return (int)Random.Shared.NextInt64(minInclusive, (long)maxInclusive + 1);
        }

        lock (_lock)
        {
            return (int)_seededRandom.NextInt64(minInclusive, (long)maxInclusive + 1);
        }
    }
}