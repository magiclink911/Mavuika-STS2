using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Mavuika;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    static readonly string[] Tribes =
        ["TribeOfSprings", "ChildrenOfEcho", "LordOfSmoke", "HangingWoods", "NationOfWolu", "FeatherFlowerGuild"];
    static readonly CardDef[] Skills = Catalog.GeneralCombatGenPool.Where(d => d.Type == CardType.Skill).ToArray();
    static readonly CardDef[] Attacks = Catalog.GeneralCombatGenPool.Where(d => d.Type == CardType.Attack).ToArray();

    IEnumerable<CardInstance> AccessibleCards() => S.Hand.Concat(S.DrawPile).Concat(S.DiscardPile);

    void Exhaust(CardInstance card)
    {
        Detach(card);
        if (S.ExhaustPile.Contains(card)) return;
        card.ForceExhaust = false;
        S.ExhaustPile.Add(card);
        S.History.Exhausted++;
        S.Turn.Exhausted++;
        if (card.Id == "DrumOfBattle") S.Energy += card.Upgraded ? 3 : 2;
        if (P[FeelNoPain] > 0) GainBlock(P[FeelNoPain], ValueProp.Unpowered);
        if (Has(Relic.CharonsAshes)) FixedArea(3);
        Draw(P[DarkEmbrace]);
    }

    void Discover(bool upgraded, bool auto)
    {
        var pool = Catalog.SacredFlameLegacyPool;
        var options = new CardInstance[3];
        Span<int> indices = stackalloc int[pool.Count];
        for (int i = 0; i < indices.Length; ++i) indices[i] = i;
        for (int i = 0; i < options.Length; i++)
        {
            int pick = i + S.Rng.CombatCardGeneration.NextInt(indices.Length - i);
            options[i] = S.Create(pool[indices[pick]].Id, upgraded);
            indices[pick] = indices[i];
        }
        var card = options[auto ? 0 : choices.ChooseLegacy(S, options)];
        card.FreeOnce();
        ToHand(card);
    }

    void Smoke(CardInstance card, bool auto)
    {
        int max = Math.Min(S.DiscardPile.Count, card.Upgraded ? 4 : 3);
        var selected = auto ? S.DiscardPile.Take(max).ToArray()
            : choices.ChooseSmoke(S, card, S.DiscardPile, max).Take(max).ToArray();
        foreach (var other in selected)
        {
            if (!S.DiscardPile.Remove(other)) continue;
            ToHand(other);
            other.FreeOnce();
        }
    }

    void GiveRandom(CardType type, bool upgraded)
    {
        var pool = type == CardType.Skill ? Skills : Attacks;
        for (int i = 0; i < 3; ++i)
        {
            var card = S.Create(pool[S.Rng.CombatCardGeneration.NextInt(pool.Length)].Id, upgraded);
            card.FreeOnce();
            ToHand(card);
        }
    }

    void GrantTribe()
    {
        Span<int> options = stackalloc int[Tribes.Length];
        int count = 0;
        for (int i = 0; i < Tribes.Length; ++i)
            if (((S.GrantedTribes | S.SeenTribes) & (1 << i)) == 0) options[count++] = i;
        if (count == 0) return;
        int chosen = options[S.Rng.CombatCardGeneration.NextInt(count)];
        S.GrantedTribes |= 1 << chosen;
        ToHand(S.Create(Tribes[chosen]));
    }

    void Witness(CardInstance card)
    {
        int all = (1 << Tribes.Length) - 1;
        if (P[HeroesPilgrimage] == 0 || S.SeenTribes == all) return;
        S.SeenTribes |= 1 << Array.IndexOf(Tribes, card.Id);
        if (S.SeenTribes == all) Play(S.Create("UnitedFront"), auto: true);
    }
}
