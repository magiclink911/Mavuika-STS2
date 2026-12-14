using System.Numerics;

namespace MavuikaSim.Core.Rng;

public sealed class Xoshiro256StarStar
{
    ulong a, b, c, d;
    public (ulong A, ulong B, ulong C, ulong D) State => (a, b, c, d);

    public Xoshiro256StarStar(ulong seed)
    {
        a = SplitMix(ref seed);
        b = SplitMix(ref seed);
        c = SplitMix(ref seed);
        d = SplitMix(ref seed);
    }

    static ulong SplitMix(ref ulong seed)
    {
        unchecked
        {
            ulong z = seed += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    public static ulong Derive(ulong seed, string domain)
    {
        foreach (char ch in domain)
            seed = unchecked((seed ^ ch) * 1099511628211UL);
        return SplitMix(ref seed);
    }

    public Xoshiro256StarStar Clone() => (Xoshiro256StarStar)MemberwiseClone();

    public ulong NextUInt64()
    {
        ulong result = unchecked(BitOperations.RotateLeft(b * 5, 7) * 9);
        ulong t = b << 17;
        c ^= a;
        d ^= b;
        b ^= c;
        a ^= d;
        c ^= t;
        d = BitOperations.RotateLeft(d, 45);
        return result;
    }

    public int NextInt(int exclusiveMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exclusiveMax);
        // Multiply-high with rejection to avoid modulo bias.
        uint n = (uint)exclusiveMax;
        ulong product;
        do product = (NextUInt64() >> 32) * n;
        while ((uint)product < n && (uint)product < unchecked(0u - n) % n);
        return (int)(product >> 32);
    }

    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    public void Shuffle<T>(IList<T> cards)
    {
        for (int i = cards.Count - 1; i > 0; --i)
        {
            int j = NextInt(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }
}

public sealed class CombatRngSet
{
    public Xoshiro256StarStar Shuffle { get; }
    public Xoshiro256StarStar CombatCardGeneration { get; }
    public Xoshiro256StarStar CombatCardSelection { get; }
    public Xoshiro256StarStar CombatTargets { get; }
    public Xoshiro256StarStar MonsterAi { get; }

    public CombatRngSet(ulong seed)
    {
        Shuffle = new(Xoshiro256StarStar.Derive(seed, nameof(Shuffle)));
        CombatCardGeneration = new(Xoshiro256StarStar.Derive(seed, nameof(CombatCardGeneration)));
        CombatCardSelection = new(Xoshiro256StarStar.Derive(seed, nameof(CombatCardSelection)));
        CombatTargets = new(Xoshiro256StarStar.Derive(seed, nameof(CombatTargets)));
        MonsterAi = new(Xoshiro256StarStar.Derive(seed, nameof(MonsterAi)));
    }

    CombatRngSet(CombatRngSet source)
    {
        Shuffle = source.Shuffle.Clone();
        CombatCardGeneration = source.CombatCardGeneration.Clone();
        CombatCardSelection = source.CombatCardSelection.Clone();
        CombatTargets = source.CombatTargets.Clone();
        MonsterAi = source.MonsterAi.Clone();
    }

    public CombatRngSet Clone() => new(this);
}
