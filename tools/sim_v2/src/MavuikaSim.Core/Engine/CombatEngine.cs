using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Mavuika;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

/// <summary>Deterministic, synchronous resolution. Fork at a decision boundary with new CombatEngine(state.Clone()).</summary>
public sealed partial class CombatEngine(CombatState state, ICombatChoiceProvider? choices = null)
{
    public CombatState State { get; } = state;
    readonly ICombatChoiceProvider choices = choices ?? FirstChoice.Instance;
    CombatState S => State;
    PowerMap P => S.Powers;
    bool Blessed => S.Nightsoul > 0;

    void Emit(EventKind kind, string? id = null, int amount = 0) =>
        S.Observer?.Observe(new(kind, S.PlayerTurnNumber, id, amount));

    public int Cost(CardInstance card, bool beforeCrucible = false)
    {
        if (P[Corruption] > 0 && card.Def.Type == CardType.Skill ||
            P[FreeAttack] > 0 && card.Def.Type == CardType.Attack) return 0;
        if (card.Def.CostsX) return S.Energy;
        if (!beforeCrucible && card.Def.Type == CardType.Attack && P[CrucibleOfLife] > 0) return 0;
        int cost = card.LocalCost;
        if (card.Def.Type == CardType.Attack) cost += P[Tangled];
        if (card.Id == "PrairieFire" && S.Turn.Exited > 0) return 0;
        if (card.Id == "Stomp") cost -= S.Turn.AttacksStarted;
        if (card.Id == "BurnOut") cost -= S.History.DamageEvents;
        if (card.Def.IsVehicle) cost -= S.DriftDiscount;
        return Math.Max(0, cost);
    }

    public bool CanPlay(CardInstance card, bool auto = false)
    {
        if (S.Phase != Phase.Player || card.Has(Keyword.Unplayable)) return false;
        if (Has(Relic.VelvetChoker) && S.Turn.Finished >= 6) return false;
        if (!auto && (P[Ringing] > 0 && S.Turn.Finished > 0 || P[Sloth] > 0 && S.Turn.Finished >= P[Sloth]
            || card.Bound && S.BoundPlayed)) return false;
        if (!auto && (!S.Hand.Contains(card) || S.Energy < Cost(card))) return false;
        if (card.Def.Target is TargetType.SingleEnemy or TargetType.RandomEnemy &&
            !S.Enemies.Exists(e => e.Hittable)) return false;
        return card.Id switch
        {
            "ObsidianPulse" => S.Turn.DamageEvents > 0,
            "NightsoulForging" => CanBurst(5),
            _ => true
        };
    }

    public bool Play(CardInstance card, EnemyState? target = null, bool auto = false)
    {
        if (S.ExhaustPile.Contains(card) || S.PlayPile.Contains(card)) return false;
        if (!CanPlay(card, auto))
        {
            // CardCmd.AutoPlay routes failed attempts without firing play hooks.
            if (auto && S.Phase == Phase.Player)
            {
                Detach(card);
                if (card.Has(Keyword.Exhaust) || card.ForceExhaust) Exhaust(card);
                else S.DiscardPile.Add(card);
            }
            return false;
        }
        if (card.Def.Target == TargetType.SingleEnemy)
        {
            target ??= auto ? RandomTarget() : choices.ChooseTarget(S, card);
            if (target is not { Hittable: true } || !S.Enemies.Contains(target)) return false;
        }

        if (target?.Powers[CrabRage] > 0) S.Facing = target.Id;
        if (card.Bound) S.BoundPlayed = true;
        int hpCost = !auto && P[CrucibleOfLife] > 0 && card.Def.Type == CardType.Attack
            ? Cost(card, beforeCrucible: true) : 0;
        int x = card.Def.CostsX ? S.Energy + (Has(Relic.ChemicalX) ? 2 : 0) : 0;
        if (!auto) S.Energy -= Cost(card);
        Detach(card);
        S.PlayPile.Add(card);
        int snapshot = S.Nightsoul;
        bool attack = card.Def.Type == CardType.Attack;
        int plays = attack && P[OneTwoPunch] > 0 ? 2 : 1;
        if (plays == 2) P[OneTwoPunch]--;
        if (attack && P[FreeAttack] > 0) P[FreeAttack]--;
        for (int play = 0; play < plays && !S.Over; play++)
        {
            if (attack && ++S.Turn.AttacksStarted == 3)
                for (int i = 0; i < P[Juggling]; i++) ToHand(CopyCard(card));
            int pending = S.PendingRupture;
            S.PendingRupture = 0;
            int blocks = S.Turn.BlockCards;
            if (card.Def.Character == "Ironclad") IronPlay(card, target, x);
            else Resolve(card, target, snapshot, x, auto);
            if (S.Turn.BlockCards > blocks) S.Turn.BlockCards = blocks + 1;
            P[Strength] += S.PendingRupture;
            S.PendingRupture = pending;
            if (attack && P[Rage] > 0) GainBlock(P[Rage], ValueProp.Unpowered);

        S.Turn.Finish(card.Def);
        S.History.Finish(card.Def);
        if (!S.Over) MonsterCardHooks(card);
        if (!S.Over) ItemPlayed(card);
        Emit(auto ? EventKind.AutoPlayed : EventKind.Played, card.Id, snapshot);
        if (!S.Over)
        {
            if (card.Def.IsVehicle) AfterVehicle(card);
            if (card.Id == "Phlogiston")
            {
                S.Energy += P[MotorViolence];
                if (S.EndlessPhlogistonBlock > 0) GainBlock(S.EndlessPhlogistonBlock, ValueProp.Unpowered);
            }
            if (hpCost > 0) SelfDamage(hpCost);
        }

        }
        S.PlayPile.Remove(card);
        if (card.Has(Keyword.Exhaust) || card.ForceExhaust ||
            card.Def.Type == CardType.Skill && P[Corruption] > 0) Exhaust(card);
        else if (card.Id is "EmberSurvival" or "UnquenchedEmber") ToHand(card);
        else if (card.Def.Type != CardType.Power) S.DiscardPile.Add(card);
        card.TempCostUntilPlayed = null;
        return true;
    }

    void Detach(CardInstance card)
    {
        if (!S.Hand.Remove(card) && !S.DrawPile.Remove(card)) S.DiscardPile.Remove(card);
    }

    void ToHand(CardInstance card)
    {
        (S.Hand.Count < 10 ? S.Hand : S.DiscardPile).Add(card);
    }

    void InsertRandom(List<CardInstance> pile, CardInstance card) =>
        pile.Insert(S.Rng.Shuffle.NextInt(pile.Count + 1), card);

    void Fuel(int count, bool upgraded = false)
    {
        for (int i = 0; i < count; i++) InsertRandom(S.DrawPile, S.Create("Phlogiston", upgraded));
    }

    public void ShuffleDiscard()
    {
        if (S.DiscardPile.Count == 0 || S.Over) return;
        S.DrawPile.InsertRange(0, S.DiscardPile);
        S.DiscardPile.Clear();
        S.Rng.Shuffle.Shuffle(S.DrawPile);
        S.History.Shuffles++;
        S.Turn.Shuffles++;
        Emit(EventKind.Shuffle);
    }

    public void Draw(int count)
    {
        if (P[NoDraw] > 0) return;
        for (int i = 0; i < count && S.Hand.Count < 10 && !S.Over; i++)
        {
            if (S.DrawPile.Count == 0) ShuffleDiscard();
            if (S.DrawPile.Count == 0) break;
            var card = S.DrawPile[0];
            S.DrawPile.RemoveAt(0);
            S.Hand.Add(card);
            card.Bound = P[ChainsOfBinding] > S.Turn.Drawn;
            S.Turn.Drawn++;
            S.History.Drawn++;
            Emit(EventKind.Draw, card.Id);
            if (P[Hellraiser] > 0 && Strike(card) && S.AutoStrikes++ < 100) Play(card, auto: true);
        }
    }

    void AfterVehicle(CardInstance card)
    {
        S.DriftDiscount = 0;
        int best = 0, ties = 0;
        foreach (var other in S.Hand)
        {
            if (!other.Def.IsVehicle) continue;
            int cost = Cost(other);
            if (cost > best) { best = cost; ties = 1; }
            else if (cost == best) ties++;
        }
        if (best > 0)
        {
            int pick = ties == 1 ? 0 : S.Rng.CombatCardSelection.NextInt(ties);
            foreach (var other in S.Hand)
                if (other.Def.IsVehicle && Cost(other) == best && pick-- == 0)
                {
                    other.TempCostUntilPlayed = best - 1;
                    break;
                }
        }
        if (card.Id != "AncientNameRelease") TempStrength(P[AncientNameRelease]);
        if (card.Id != "EndlessTrack" && P[EndlessTrack] > 0) GainBlock(P[EndlessTrack], ValueProp.Unpowered);
        if (card.Id != "SpeedUp" && S.SpeedUsed < P[SpeedUp])
        {
            S.SpeedUsed++;
            S.Energy++;
        }
        if (S.DragonUsed < P[Dragonheart])
        {
            S.DragonUsed++;
            var copy = S.Create(card.Id, card.Upgraded, origin: card.InstanceId);
            copy.FreeOnce();
            ToHand(copy);
        }
    }

    void AutoFromPiles(bool vehicles)
    {
        int start = S.AutoQueue.Count;
        if (vehicles) QueuePile(S.DiscardPile, vehicles);
        QueuePile(S.DrawPile, vehicles);
        while (S.AutoQueue.Count > start)
        {
            var request = S.AutoQueue[^1];
            S.AutoQueue.RemoveAt(S.AutoQueue.Count - 1);
            if (S.Over) continue;
            var card = Find(S.DrawPile, request.InstanceId) ?? Find(S.DiscardPile, request.InstanceId);
            // Overload follows the original entity even if an earlier fuel drew it.
            if (!request.RequireDrawOrDiscard) card ??= Find(S.Hand, request.InstanceId);
            if (card != null) Play(card, auto: true);
        }
    }

    void QueuePile(List<CardInstance> pile, bool vehicles)
    {
        for (int i = pile.Count - 1; i >= 0; i--)
        {
            var c = pile[i];
            if (vehicles ? c.Def.IsVehicle && c.Id != "WhoDaresStop" : c.Id == "Phlogiston")
                S.AutoQueue.Add(new(c.InstanceId, vehicles));
        }
    }

    static CardInstance? Find(List<CardInstance> pile, int id)
    {
        foreach (var c in pile) if (c.InstanceId == id) return c;
        return null;
    }
}
