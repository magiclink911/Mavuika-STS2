using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    public void StartCombat(IEnumerable<EnemyState> encounter)
    {
        if (S.Phase != Phase.Setup) throw new InvalidOperationException("Combat already started");
        S.Enemies.AddRange(encounter);
        if (!S.Enemies.Exists(e => e.Alive)) throw new ArgumentException("Empty encounter");
        foreach (var c in S.Run.Deck) S.DrawPile.Add(S.Create(c.Id, c.Upgraded, generated: false));
        S.Rng.Shuffle.Shuffle(S.DrawPile);
        P[Strength] += S.Run.MavuikaPermanentStrength;
        StartPlayerTurn();
    }

    void StartPlayerTurn()
    {
        S.Phase = Phase.Player;
        S.PlayerTurnNumber++;
        S.Turn = default;
        S.Energy = Math.Max(0, S.Run.MaxEnergy + (Has(Relic.IceCream) && S.PlayerTurnNumber > 1 ? S.Energy : 0) + P[Pyre] - P[WasteAway]);
        S.BoundPlayed = false;
        S.AutoStrikes = P[FlameBarrier] = 0;
        for (int i = 0; i < P[Aggression]; i++)
        {
            var options = S.DiscardPile.FindAll(a => a.Def.Type == CardType.Attack);
            if (options.Count == 0) break;
            var a = options[S.Rng.CombatCardSelection.NextInt(options.Count)];
            Detach(a);
            a.Upgraded = true;
            ToHand(a);
        }
        S.Block = (S.PlayerTurnNumber == 1 || P[Barricade] > 0 ? S.Block : 0) + P.Take(BlockNextTurn);
        S.SpeedUsed = S.DragonUsed = S.DriftDiscount = 0;
        bool first = S.PlayerTurnNumber == 1;
        Emit(EventKind.TurnStart);
        foreach (var e in S.Enemies)
        {
            if (!e.Alive) continue;
            if (S.RoundNumber == 1) e.Block += e.Powers[Plating];
            if (!S.ExtraTurn) PrepareIntent(e);
        }
        int draw = 5 - P[MindRot] + P.Take(DrawNextTurn);
        if (first)
        {
            if (S.Run.Relics.Contains(Relic.ThousandBlazingSuns)) Fuel(1);
            var innate = S.DrawPile.FindAll(c => c.Has(Keyword.Innate));
            foreach (var c in innate)
            {
                S.DrawPile.Remove(c);
                S.DrawPile.Insert(0, c);
            }
            draw = Math.Max(draw, innate.Count);
        }
        ItemStart(first, ref draw);
        if (S.Over) return;
        Draw(draw);
        if (first)
            foreach (var relic in S.Run.Relics)
                if (relic is Relic.HeartOfFire or Relic.BurningHeartOfFire)
                {
                    if (S.Run.AblateNoTurn1Ignite) S.Nightsoul = Math.Min(S.NightsoulMax, S.Nightsoul + 10);
                    else GainNightsoul(10);
                }

        // Snapshot registration order: gaining strength or consuming a one-shot mutates the map.
        Span<Power> hooks = stackalloc Power[(int)Power.Count];
        int count = P.Order.Count;
        for (int i = 0; i < count; i++) hooks[i] = P.Order[i];
        foreach (var hook in hooks[..count])
        {
            if (S.Over) return;
            int n = P[hook];
            if (n == 0) continue;
            switch (hook)
            {
                case DemonForm: P[Strength] += n; break;
                case CrimsonMantle: SelfDamage(S.MantleLoss); GainBlock(n, ValueProp.Unpowered); break;
                case Inferno: SelfDamage(S.InfernoLoss); break;
                case Plating: if (!first) P[Plating]--; break;
                case SelfImmolation:
                    SelfDamage(S.ImmolationLoss > 0 ? S.ImmolationLoss : 2 * n);
                    S.Energy += n;
                    break;
                case BlazeAmbition:
                    for (int i = 0; i < n; i++)
                    {
                        if (!Blessed) GainNightsoul(i < S.BlazeFallbacks.Count ? S.BlazeFallbacks[i] : 5);
                        else if (Burst(5)) S.Energy++;
                    }
                    break;
                case UndyingEmbers: if (!Blessed) GainNightsoul(5); break;
                case NatlanOath: if (Burst(5)) P[Strength] += n; break;
                case NingningXiuxiu:
                    for (int i = 0; i < n - S.UpgradedNing; i++) ToHand(S.Create("Phlogiston", false));
                    for (int i = 0; i < S.UpgradedNing; i++) ToHand(S.Create("Phlogiston", true));
                    break;
                case Kiongozi:
                    Draw(n);
                    for (int i = 0; i < n; i++)
                    {
                        var statuses = AccessibleCards().Where(c => c.Def.Type == CardType.Status).ToList();
                        if (statuses.Count == 0) break;
                        Exhaust(statuses[S.Rng.CombatCardSelection.NextInt(statuses.Count)]);
                        S.Energy++;
                    }
                    break;
                case PyroArchonForm:
                    GainNightsoul(10 * n);
                    GainBlock(5 * n);
                    P[Strength] += n;
                    break;
                case HeroesPilgrimage: GrantTribe(); break;
            }
        }
    }

    public void EndTurn()
    {
        if (S.Phase != Phase.Player) return;
        for (int i = 0; i < P[Stampede] && !S.Over; i++)
        {
            var attacks = S.Hand.FindAll(a => a.Def.Type == CardType.Attack);
            if (attacks.Count == 0) break;
            Play(attacks[S.Rng.Shuffle.NextInt(attacks.Count)], auto: true);
        }
        foreach (var howl in S.ExhaustPile.FindAll(a => a.Id == "HowlFromBeyond"))
            if (!S.Over && S.ExhaustPile.Remove(howl)) Play(howl, auto: true);
        if (S.Over) return;
        if (P[Regen] > 0) Heal(P[Regen]--);
        if (Has(Relic.Orichalcum) && S.Block == 0) GainBlock(6, ValueProp.Unpowered);
        S.Block += P[Plating];
        foreach (var card in S.Hand.ToArray())
        {
            if (card.Has(Keyword.Ethereal) || P[Hex] > 0) Exhaust(card);
            else if (card.Id is "Burn" or "Wither" or "Infection")
            {
                S.Hand.Remove(card);
                S.PlayPile.Add(card);
            }
        }
        while (S.PlayPile.Count > 0 && !S.Over)
        {
            var status = S.PlayPile[0];
            ReceiveDamage(status.Id == "Burn" ? 2 : 3 * (1 + status.Growth),
                ValueProp.Move | ValueProp.Unpowered, self: true);
            S.PlayPile.RemoveAt(0);
            S.DiscardPile.Add(status);
        }
        if (S.Over) return;
        for (int i = 0; i < S.Hand.Count; ++i)
        {
            var c = S.Hand[i];
            if (c.Has(Keyword.Retain) || c.TempRetain) continue;
            S.DiscardPile.Add(c);
            S.Hand.RemoveAt(i--);
        }
        Cleanup(S.Hand);
        Cleanup(S.DrawPile);
        Cleanup(S.DiscardPile);
        Cleanup(S.ExhaustPile);
        if (P[Disintegration] > 0) ReceiveDamage(P[Disintegration], ValueProp.Unpowered, self: true);
        if (P[Tender] > 0) { P[Strength] += S.Turn.Finished; P[Dexterity] += S.Turn.Finished; }
        P[Tangled] = P[Ringing] = 0;
        bool arenaBeforeDecay = S.Turn.HasEnteredAndExitedBlessedThisTurn;
        SpendNightsoul(5);
        if (S.ExtraTurn)
        {
            S.ExtraTurn = false;
            P[ShatterDespair] = 0;
            if (!S.Over) Kill(force: false);
        }
        if (S.Over) return;
        P[Strength] -= P.Take(TemporaryStrength);
        P[NoDraw] = P[OneTwoPunch] = P[Rage] = 0;
        P[MotorViolence] = P[AncientNameRelease] = 0;

        // AfterSideTurnEndLate: include the natural decay exit in this same player's turn (unless ablated).
        if (S.Run.AblateNoNaturalDecayArena ? arenaBeforeDecay : S.Turn.HasEnteredAndExitedBlessedThisTurn)
            P[Strength] += P[SacredFlameArena];
        Emit(EventKind.TurnEnd);
        S.ExtraTurn = P[ShatterDespair] > 0;
        if (!S.ExtraTurn) EnemyTurn();
        if (!S.Over) StartPlayerTurn();
    }

    static void Cleanup(List<CardInstance> pile)
    {
        foreach (var c in pile)
        {
            c.Bound = c.TempRetain = false;
            c.TempCostThisTurn = c.TempCostUntilPlayed = null;
        }
    }

    void EnemyTurn()
    {
        S.Phase = Phase.Enemy;
        int participants = S.Enemies.Count;
        foreach (var enemy in S.Enemies)
        {
            if (!enemy.Alive) continue;
            if (enemy.Powers[Burrowed] == 0) enemy.Block = 0;
            if (S.RoundNumber > 1 && enemy.Powers[Plating] > 0) enemy.Powers[Plating]--;
            if (enemy.Powers[Sandpit] > 0 && --enemy.Powers[Sandpit] == 0)
            {
                Kill(force: true);
                return;
            }
        }
        for (int i = 0; i < participants && !S.Over; ++i)
        {
            var e = S.Enemies[i];
            if (!e.Alive) ReviveMonster(e);
            else if (e.Powers.Take(Stun) == 0) EnemyMove(e);
        }
        if (S.Over) return;
        foreach (var e in S.Enemies)
        {
            if (!e.Alive) continue;
            e.Block += e.Powers[Plating];
            e.Powers[Strength] += e.Powers.Take(ScorchedEarthDebuff) + e.Powers.Take(Mangle);
            e.Powers[Strength] += e.Powers[Territorial] + (e.Move > 1 ? e.Powers[Ritual] : 0);
            if (e.Id == "Zapbot") e.Powers[Strength] += 2;
            Tick(e.Powers, 0);
        }
        if (P[Colossus] > 0) P[Colossus]--;
        P[Tainted] = 0;
        Tick(P, S.FreshDebuffs);
        S.FreshDebuffs = 0;
        S.RoundNumber++;
    }

    static void Tick(PowerMap powers, ulong skip)
    {
        ReadOnlySpan<Power> timed = [Weak, Vulnerable, Frail];
        foreach (var p in timed)
            if (powers[p] > 0 && (skip & (1UL << (int)p)) == 0) powers[p]--;
    }
}
