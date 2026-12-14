using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    public bool CanBurst(int amount) => S.Nightsoul >= amount || Blessed && P[NightLordsEdict] > 0;

    bool Burst(int amount)
    {
        if (!CanBurst(amount)) return false;
        SpendNightsoul(amount);
        return true;
    }

    public int SpendNightsoul(int amount)
    {
        int spent = Math.Clamp(amount, 0, S.Nightsoul);
        if (spent == 0) return 0;
        S.Nightsoul -= spent;
        Emit(EventKind.Nightsoul, amount: -spent);
        S.Block += P[NightWarden];
        if (!Blessed) Transition(false);
        return spent;
    }

    public void GainNightsoul(int amount)
    {
        if (amount <= 0 || S.Over) return;
        bool entering = !Blessed;
        int gained = Math.Min(S.NightsoulMax - S.Nightsoul, amount * (P[NightLordsEdict] > 0 ? 2 : 1));
        S.Nightsoul += gained;
        S.Turn.NightsoulGained += gained;
        S.History.NightsoulGained += gained;
        Emit(EventKind.Nightsoul, amount: gained);
        S.Block += P[NightWarden]; // touched even at cap
        if (P[LeyLineCommunion] > 0)
        {
            S.LeyRemainder += gained;
            while (S.LeyRemainder >= 30)
            {
                S.LeyRemainder -= 30;
                S.Energy += 2 * P[LeyLineCommunion];
                Draw(2 * P[LeyLineCommunion]);
            }
        }
        if (entering) Transition(true);
    }

    void Transition(bool entering)
    {
        if (entering) { S.History.Entered++; S.Turn.Entered++; }
        else { S.History.Exited++; S.Turn.Exited++; }
        DiscountBlossom(S.Hand);
        DiscountBlossom(S.DrawPile);
        DiscountBlossom(S.DiscardPile);
        DiscountBlossom(S.PlayPile);
        DiscountBlossom(S.ExhaustPile);
        if (entering) Draw(P[NameOfHumanity]);
        else
        {
            S.Energy += P[NameOfHumanity];
            FixedArea(P[UndyingEmbers]);
        }
        P[Strength] += P[MoltenFlame];
        if (!entering)
        {
            S.Block += S.WardenExitBlock;
            Fuel(P[ObsidianTome]);
            Fuel(P[UpgradedObsidianTome], true);
        }
        S.Energy += P.Take(GatheringSpark);
        if (entering)
        {
            Rekindle(S.DrawPile);
            Rekindle(S.DiscardPile);
        }
    }

    static void DiscountBlossom(List<CardInstance> pile)
    {
        foreach (var card in pile) if (card.Id == "FlameBlossom") card.FreeOnce();
    }

    void Rekindle(List<CardInstance> pile)
    {
        for (int i = 0; i < pile.Count && S.Hand.Count < 10; i++)
        {
            var card = pile[i];
            if (card.Id != "RekindledFlame") continue;
            pile.RemoveAt(i--);
            card.FreeOnce();
            S.Hand.Add(card);
        }
    }
}
