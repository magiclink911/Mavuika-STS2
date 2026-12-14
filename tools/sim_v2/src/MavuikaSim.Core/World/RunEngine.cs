using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Encounters;
using MavuikaSim.Core.Cards.Mavuika;
using MavuikaSim.Core.Model;

namespace MavuikaSim.Core.World;

public enum DeckAction { Remove, Upgrade, Transform }
public readonly record struct Purchase(int Item, int DeckIndex = -1, int ReplacePotion = -1);
public sealed record BattleContext(string Encounter, int Floor, ulong Seed, int Attempt);

// All choices use indices into the current offer. Negative card/potion/shop choices decline.
public interface IRunDecisionProvider : ICombatChoiceProvider
{
    int Route(RunState state, IReadOnlyList<Point> paths) => 0;
    int Ancient(RunState state, string name, IReadOnlyList<Relic> options) => 0;
    int Event(RunState state, string name, IReadOnlyList<string> options) => 0;
    int Reward(RunState state, IReadOnlyList<DeckCard> cards) => 0;
    int SelectDeck(RunState state, DeckAction action, IReadOnlyList<int> eligible) => eligible[0];
    bool Rest(RunState state) => state.Player.CurrentHp * 2 < state.Player.MaxHp;
    Purchase Buy(RunState state, Shop shop) => new(-1);
    int ReplacePotion(RunState state, Potion incoming) => -1;
    bool Disaster(CombatState combat, BattleContext context) => false;
    void PlayTurn(CombatEngine game, BattleContext context)
    {
        for (int i = 0; i < 60 && !game.State.Over; i++)
        {
            var card = game.State.Hand.Find(c => game.CanPlay(c));
            if (card == null || !game.Play(card)) break;
        }
    }
}

public sealed class Baseline : IRunDecisionProvider
{
    public int Route(RunState state, IReadOnlyList<Point> paths) =>
        Enumerable.Range(0, paths.Count).MinBy(i => paths[i].Type switch
        {
            Room.Rest => 0, Room.Unknown => 1, Room.Shop when state.Player.Gold >= 100 => 2,
            Room.Elite => 5, _ => 3
        });

    public int Reward(RunState state, IReadOnlyList<DeckCard> cards) =>
        Enumerable.Range(0, cards.Count).MaxBy(i => (int)Catalog.Get(cards[i].Id).Rarity +
            (Catalog.Get(cards[i].Id).Type == CardType.Attack ? 2 : 0));

    public Purchase Buy(RunState state, Shop shop)
    {
        for (int i = 0; i < shop.Items.Count; i++)
        {
            var item = shop.Items[i];
            if (item.Price(state.Player) <= state.Player.Gold && (item.Relic.HasValue || item.Sale))
                return new(i);
        }
        return new(-1);
    }

    public void PlayTurn(CombatEngine game, BattleContext context)
    {
        var s = game.State;
        for (int i = s.Run.Potions.Count-1; i >= 0 && !s.Over; i--)
            if (s.Boss || s.Hp < s.MaxHp*.6 || s.Run.Potions.Count == s.Run.PotionSlots)
                game.UsePotion(i, s.Enemies.Find(a => a.Hittable));
        for (int i = 0; i < 60 && !s.Over; i++)
        {
            var card = s.Hand.Where(c => game.CanPlay(c)).MaxBy(c =>
                c.Id == "FranticEscape" ? 10 : game.Cost(c) == 0 && !c.Def.CostsX ? 6 :
                c.Def.Type == CardType.Attack ? 5 : c.Def.Type == CardType.Power ? 4 : 1);
            if (card == null || !game.Play(card, s.Enemies.Where(a => a.Hittable).MinBy(a => a.Hp))) break;
        }
    }
}

public sealed class BattleSnapshot(RunPersistentState player, ulong seed)
{
    readonly RunPersistentState saved = player.Clone();
    public ulong Seed { get; } = seed;
    public RunPersistentState Restore() => saved.Clone();
}

public sealed partial class RunEngine(RunState state, IRunDecisionProvider? policy = null,
    IRunDecisionProvider? retry = null, int slPerFight = 1, Func<ITelemetryObserver?>? createObserver = null,
    Action<ITelemetryObserver>? commitObserver = null)
{
    public RunState State { get; } = state;
    public BattleSnapshot? LastSnapshot { get; private set; }
    readonly IRunDecisionProvider decisions = policy ?? new Baseline();
    RunState S => State;
    RunPersistentState P => S.Player;

    public RunState Run()
    {
        while (!S.Over) Step();
        return S;
    }

    public void Step()
    {
        if (S.Over) return;
        if (S.Phase == RunPhase.Reward) { ChooseReward(decisions.Reward(S, S.Pending)); return; }
        if (S.Location == S.Map.Boss)
        {
            S.Act++;
            S.Location = null;
            S.Unknown = new();
            S.OrdinaryFights = 0;
            P.CurrentHp = P.MaxHp;
        }
        var paths = S.Location?.Children;
        var point = paths == null ? S.Map.Start : paths[paths.Count == 1 ? 0 : decisions.Route(S, paths)];
        S.Location = point;
        S.Floor++;
        var room = point.Type == Room.Unknown ? S.Unknown.Roll(S.Events.NextDouble()) : point.Type;
        string? detail = null;
        switch (room)
        {
            case Room.Ancient: detail = VisitAncient(); break;
            case Room.Event: detail = VisitEvent(); break;
            case Room.Rest:
                if (decisions.Rest(S) || !DeckChange(DeckAction.Upgrade))
                    P.Heal(P.MaxHp * 3 / 10 + (P.Has(Relic.RegalPillow) ? 15 : 0));
                break;
            case Room.Shop:
                var shop = new Shop(S);
                while (shop.Items.Count > 0)
                {
                    var buy = decisions.Buy(S, shop);
                    if (buy.Item < 0 || !shop.Buy(P, buy.Item, buy.DeckIndex, buy.ReplacePotion)) break;
                }
                break;
            case Room.Chest:
                P.GainGold(Economy.Gold(room, S.Rewards));
                GiveRelic(S.Shared);
                break;
            case Room.Monster: case Room.Elite: case Room.Boss:
                var encounter = S.DrawEncounter(room);
                detail = encounter.Id;
                if (!Fight(encounter)) S.Phase = RunPhase.Lost;
                else if (room == Room.Boss && S.Act == 3) S.Phase = RunPhase.Won;
                else Rewards(room);
                break;
            default: throw new InvalidOperationException();
        }
        if (P.CurrentHp <= 0) S.Phase = RunPhase.Lost;
        S.Visits.Add(new(S.Floor, S.Act, point.Row, point.Col, room, detail));
    }

    void Rewards(Room room)
    {
        P.GainGold(Economy.Gold(room, S.Rewards));
        if (room == Room.Elite) GiveRelic(S.Personal);
        if (P.Has(Relic.WhiteBeastStatue) || S.PotionOdds.Roll(S.Rewards.NextDouble(), room == Room.Elite))
            GivePotion(Potions.Roll(S.Rewards));
        S.Pending = Array.AsReadOnly(Economy.Offer(S, room));
        S.Phase = RunPhase.Reward;
    }

    public void ChooseReward(int index)
    {
        if (S.Phase != RunPhase.Reward) throw new InvalidOperationException("No pending offer");
        if (index >= 0) P.Deck.Add(S.Pending[index]);
        S.Pending = [];
        S.Phase = RunPhase.Route;
    }

    void GivePotion(Potion potion)
    {
        if (!P.Has(Relic.Sozu)) Potions.Add(P, potion,
            P.Potions.Count < P.PotionSlots ? -1 : decisions.ReplacePotion(S, potion));
    }

    void GiveRelic(RelicBag bag)
    {
        if (bag.Take(S.Rewards, P) is { } relic) Relics.Grant(P, relic);
    }

    public bool Fight(Encounter encounter, int dummyHp = 0)
    {
        ulong seed = S.Scenarios.NextUInt64();
        var saved = LastSnapshot = new(P, seed);
        int hp = P.CurrentHp;
        bool firstWon = false;
        for (int attempt = 0; ; attempt++)
        {
            var ai = attempt == 0 ? decisions : retry!;
            var ctx = new BattleContext(encounter.Id, S.Floor, seed, attempt);
            var obs = createObserver?.Invoke();
            var combat = new CombatState(saved.Restore(), seed) { Boss = encounter.Kind == EncounterKind.Boss, Observer = obs };
            var game = new CombatEngine(combat, ai);
            game.StartCombat(dummyHp > 0 ? [new EnemyState("Dummy", dummyHp)] : encounter.Create(seed));
            int limit = dummyHp > 0 ? 3 : 150;
            while (!combat.Over && combat.PlayerTurnNumber <= limit)
            {
                int turn = combat.PlayerTurnNumber;
                ai.PlayTurn(game, ctx);
                if (combat.PlayerTurnNumber == turn) game.EndTurn();
            }
            if (!combat.Over && dummyHp == 0) game.Kill(true);
            bool won = combat.Phase == Phase.Won;
            if (attempt == 0) firstWon = won;
            if (attempt < slPerFight && retry != null && (combat.Phase == Phase.Lost || ai.Disaster(combat, ctx)))
            {
                S.SlTriggers++;
                continue;
            }
            if (obs != null) commitObserver?.Invoke(obs);
            if (won && !firstWon) S.SlRescues++;
            S.Player = combat.Run;
            if (++P.CombatsSinceGuilty >= 5) P.Deck.RemoveAll(c => c.Id == "Guilty");
            S.Battles.Add(new(S.Floor, encounter.Id, seed, attempt+1, firstWon, won, hp, P.CurrentHp,
                Math.Min(limit, combat.PlayerTurnNumber)));
            return won;
        }
    }
}
