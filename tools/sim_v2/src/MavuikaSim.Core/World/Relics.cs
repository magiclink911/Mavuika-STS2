using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;
using static MavuikaSim.Core.Model.Relic;

namespace MavuikaSim.Core.World;

public static class Relics
{
    public static readonly IReadOnlyList<Relic> Shared = Array.AsReadOnly<Relic>(
    [
        Anchor, BagOfPreparation, Lantern, Vajra, OddlySmoothStone,
        BloodVial, BronzeScales, CentennialPuzzle, BagOfMarbles, Orichalcum,
        Strawberry, RegalPillow, PotionBelt, HappyFlower, HornCleat,
        Kunai, Shuriken, OrnamentalFan, LetterOpener, MeatOnTheBone,
        MercuryHourglass, Pantograph, Mango, OldCoin, IceCream,
        TungstenRod, WhiteBeastStatue, MembershipCard, ChemicalX, LeesWaffle
    ]);
    public static readonly IReadOnlyList<Relic> Ironclad = Array.AsReadOnly<Relic>(
        [CharonsAshes, PaperPhrog, RedSkull, SelfFormingClay, Brimstone]);

    public static Rarity Tier(Relic r) => r switch
    {
        Anchor or BagOfPreparation or Lantern or Vajra or OddlySmoothStone or BloodVial or BronzeScales or CentennialPuzzle or BagOfMarbles or Strawberry or RegalPillow or PotionBelt or HappyFlower or RedSkull => Rarity.Common,
        Orichalcum or HornCleat or OrnamentalFan or LetterOpener or MercuryHourglass or Pantograph or PaperPhrog or SelfFormingClay => Rarity.Uncommon,
        Kunai or Shuriken or MeatOnTheBone or Mango or OldCoin or IceCream or TungstenRod or WhiteBeastStatue or CharonsAshes => Rarity.Rare,
        MembershipCard or ChemicalX or LeesWaffle or Brimstone => Rarity.Shop,
        ThousandBlazingSuns => Rarity.Uncommon,
        BurningBlood or HeartOfFire => Rarity.Basic,
        _ => Rarity.Ancient
    };

    public static void Grant(RunPersistentState p, Relic r)
    {
        if (p.Has(r)) return;
        p.Relics.Add(r);
        switch (r)
        {
            case Strawberry: p.Grow(7); break;
            case Mango: p.Grow(14); break;
            case LeesWaffle: p.Grow(7); p.Heal(p.MaxHp); break;
            case OldCoin: p.GainGold(300); break;
            case PotionBelt: p.PotionSlots += 2; break;
            case PhilosophersStone: case VelvetChoker: case Sozu: case Ectoplasm: p.MaxEnergy++; break;
        }
    }
}

public sealed class RelicBag
{
    public List<Relic> Remaining { get; private set; }
    public RelicBag(bool? ironclad = null)
    {
        Remaining = new(Relics.Shared);
        if (ironclad == true) Remaining.AddRange(Relics.Ironclad);
        if (ironclad == false) Remaining.Add(ThousandBlazingSuns);
    }
    public RelicBag Clone() => new() { Remaining = new(Remaining) };
    public Relic? Take(Xoshiro256StarStar rng, RunPersistentState player, bool shop = false, Rarity? fixedTier = null)
    {
        Remaining.RemoveAll(player.Has);
        var tier = shop ? Rarity.Shop : fixedTier ?? Roll(rng.NextDouble());
        var candidates = Remaining.FindAll(r => Relics.Tier(r) == tier);
        if (candidates.Count == 0 && !shop) candidates = Remaining.FindAll(r => Relics.Tier(r) != Rarity.Shop);
        if (candidates.Count == 0) return null;
        var relic = candidates[rng.NextInt(candidates.Count)];
        Remaining.Remove(relic);
        return relic;
    }
    public static Rarity Roll(double r) => r < .5 ? Rarity.Common : r < .83 ? Rarity.Uncommon : Rarity.Rare;
}
