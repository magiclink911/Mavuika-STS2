using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;

namespace MavuikaSim.Core.Ai;

/// <summary>
/// Constructs public-information-only clones of CombatState for speculative search.
/// Never touches live RNG streams and randomizes unknown draw pile order so the AI cannot peek.
/// </summary>
public static class PublicSandbox
{
    public static CombatState Sanitize(CombatState live, ulong evalSeed)
    {
        var copy = live.Clone();
        copy.Observer = null;
        copy.Rng = new CombatRngSet(evalSeed);
        // Unknown draw pile order must be randomized under evalRng so search cannot peek real draws.
        if (copy.DrawPile.Count > 1)
            copy.Rng.Shuffle.Shuffle(copy.DrawPile);
        return copy;
    }

    /// <summary>Compact state hash for Beam Search deduplication.</summary>
    public static ulong Signature(CombatState s)
    {
        var h = new HashCode();
        h.Add(s.Phase);
        h.Add(s.Hp);
        h.Add(s.Block);
        h.Add(s.Energy);
        h.Add(s.Nightsoul);
        h.Add(s.DriftDiscount);
        h.Add(s.ExtraTurn);
        h.Add(s.Turn.Entered > 0);
        h.Add(s.Turn.Exited > 0);
        h.Add(s.Turn.Vehicles);
        h.Add(s.Turn.Phlogiston);
        h.Add(s.Turn.Finished);
        h.Add(s.Hand.Count);
        h.Add(s.DrawPile.Count);
        h.Add(s.DiscardPile.Count);
        h.Add(s.ExhaustPile.Count);
        h.Add(s.Run.Potions.Count);
        h.Add(s.Run.MavuikaPermanentStrength);
        h.Add(s.Run.MaxHp);

        // Order-insensitive hand fingerprint
        int handXor = 0, handSum = 0;
        foreach (var c in s.Hand)
        {
            int ch = HashCode.Combine(c.Id, c.Upgraded, c.LocalCost, c.TempRetain, c.Growth);
            handXor ^= ch;
            handSum += ch;
        }
        h.Add(handXor);
        h.Add(handSum);

        foreach (var p in s.Powers.Order)
        {
            h.Add((int)p);
            h.Add(s.Powers[p]);
        }

        foreach (var e in s.Enemies)
        {
            h.Add(e.Hp);
            h.Add(e.Block);
            h.Add(e.Move);
            h.Add(e.Powers[Power.Strength]);
            h.Add(e.Powers[Power.Weak]);
            h.Add(e.Powers[Power.Vulnerable]);
            h.Add(e.Powers[Power.ScorchedEarthDebuff]);
            h.Add(e.Powers[Power.Sandpit]);
            h.Add(e.Powers[Power.Thorns]);
        }

        return (ulong)(uint)h.ToHashCode() | ((ulong)(uint)handSum << 32);
    }

    public static int ActionCardKey(CombatEngine engine, CardInstance c) =>
        HashCode.Combine(c.Id, c.Upgraded, engine.Cost(c), c.TempRetain, c.Growth, c.Bound);
}
