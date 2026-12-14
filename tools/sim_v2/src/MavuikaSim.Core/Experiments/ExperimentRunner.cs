using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using MavuikaSim.Core.Ai;
using MavuikaSim.Core.Cards.Mavuika;
using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Model;
using MavuikaSim.Core.World;

namespace MavuikaSim.Core.Experiments;

public sealed class CardRunTelemetry : ITelemetryObserver
{
    public Dictionary<string, int> Offered = new();
    public Dictionary<string, int> FirstOfferFloor = new();
    public Dictionary<string, bool> FirstOfferPicked = new();
    public Dictionary<string, int> Picked = new();
    public Dictionary<string, int> Played = new();
    public Dictionary<string, int> AutoPlayed = new();
    public Dictionary<string, int> Drawn = new();
    public Dictionary<string, int> FightsHeld = new();

    public void RecordOffer(int floor, IReadOnlyList<DeckCard> offer, int chosenIdx)
    {
        for (int i = 0; i < offer.Count; i++)
        {
            string id = offer[i].Id;
            Offered[id] = Offered.GetValueOrDefault(id) + 1;
            if (!FirstOfferFloor.ContainsKey(id))
            {
                FirstOfferFloor[id] = floor;
                FirstOfferPicked[id] = (i == chosenIdx);
            }
            if (i == chosenIdx)
                Picked[id] = Picked.GetValueOrDefault(id) + 1;
        }
    }

    public void Observe(in CombatEvent entry)
    {
        if (entry.Id == null) return;
        switch (entry.Kind)
        {
            case EventKind.Played: Played[entry.Id] = Played.GetValueOrDefault(entry.Id) + 1; break;
            case EventKind.AutoPlayed: AutoPlayed[entry.Id] = AutoPlayed.GetValueOrDefault(entry.Id) + 1; break;
            case EventKind.Draw: Drawn[entry.Id] = Drawn.GetValueOrDefault(entry.Id) + 1; break;
        }
    }
}

public sealed record RunRecord(
    ulong Seed,
    string Character,
    bool SlEnabled,
    bool Won,
    bool WonWithoutSl,
    bool WonWithSl,
    int MaxAct,
    int Floor,
    int FinalHp,
    int MaxHp,
    int FinalGold,
    int DeckSize,
    int ElitesFought,
    int ShopsVisited,
    int RestsVisited,
    int EventsVisited,
    int SlTriggers,
    int SlRescues,
    int PermStrength,
    int RunSelfDamage,
    string? DeathEncounter,
    string Archetype,
    List<string> FinalDeck,
    List<string> FinalRelics,
    Dictionary<string, int> Offered,
    Dictionary<string, int> Picked,
    Dictionary<string, int> FirstOfferFloor,
    Dictionary<string, bool> FirstOfferPicked,
    Dictionary<string, int> Played,
    Dictionary<string, int> AutoPlayed,
    Dictionary<string, int> Drawn);

public sealed record CalibrationSummary(
    string Label,
    int Runs,
    double Act2Pct,
    double Act3Pct,
    double WinPct,
    double WinNoSlPct,
    double Ci95Half,
    double AvgFloor,
    double WinDeckSize,
    double WinElites,
    double AvgSlTriggers,
    double AvgSlRescues,
    double MsPerRun,
    List<(string Encounter, int Deaths)> TopDeaths);

public sealed record PairedCardResult(
    string CardId,
    string CardName,
    int Pairs,
    int TakeWins,
    int SkipWins,
    double DeltaWinPp,
    double Ci95HalfPp,
    double DeltaFloor,
    double DeltaNext3Hp);

public static class ExperimentRunner
{
    /// <summary>Wraps NormalPlayerPolicy to record card offers cleanly for per-card telemetry.</summary>
    sealed class InstrumentedPolicy(NormalPlayerPolicy inner, CardRunTelemetry telemetry) : IRunDecisionProvider
    {
        public int Route(RunState s, IReadOnlyList<Point> p) => inner.Route(s, p);
        public int Ancient(RunState s, string n, IReadOnlyList<Relic> o) => inner.Ancient(s, n, o);
        public int Event(RunState s, string n, IReadOnlyList<string> o) => inner.Event(s, n, o);
        public int SelectDeck(RunState s, DeckAction a, IReadOnlyList<int> e) => inner.SelectDeck(s, a, e);
        public bool Rest(RunState s) => inner.Rest(s);
        public Purchase Buy(RunState s, Shop sh) => inner.Buy(s, sh);
        public int ReplacePotion(RunState s, Potion inc) => inner.ReplacePotion(s, inc);
        public bool Disaster(CombatState c, BattleContext ctx) => inner.Disaster(c, ctx);
        public void PlayTurn(CombatEngine g, BattleContext ctx) => inner.PlayTurn(g, ctx);
        public EnemyState? ChooseTarget(CombatState s, CardInstance c) => inner.ChooseTarget(s, c);
        public int ChooseLegacy(CombatState s, IReadOnlyList<CardInstance> o) => inner.ChooseLegacy(s, o);
        public IReadOnlyList<CardInstance> ChooseSmoke(CombatState s, CardInstance src, IReadOnlyList<CardInstance> d, int m) => inner.ChooseSmoke(s, src, d, m);
        public IReadOnlyList<CardInstance> ChooseCards(CombatState s, CardInstance src, IReadOnlyList<CardInstance> o, int mn, int mx) => inner.ChooseCards(s, src, o, mn, mx);
        public int ChoosePotionCard(CombatState s, Potion p, IReadOnlyList<CardInstance> o) => inner.ChoosePotionCard(s, p, o);

        public int Reward(RunState state, IReadOnlyList<DeckCard> cards)
        {
            int chosen = inner.Reward(state, cards);
            telemetry.RecordOffer(state.Floor, cards, chosen);
            return chosen;
        }
    }

    public static RunRecord RunSingle(ulong seed, bool ironclad, int slPerFight, ReplayBuffer? replay = null,
        Action<RunPersistentState>? configure = null)
    {
        var rs = new RunState(seed, ironclad);
        configure?.Invoke(rs.Player);
        var tel = new CardRunTelemetry();
        var normal = new InstrumentedPolicy(NormalPlayerPolicy.CreateNormal(replay), tel);
        var retry = slPerFight > 0 ? NormalPlayerPolicy.CreateDeepSl(replay) : null;
        var engine = new RunEngine(rs, normal, retry, slPerFight,
            createObserver: () => new CardRunTelemetry(),
            commitObserver: obs =>
            {
                if (obs is not CardRunTelemetry fightTel) return;
                foreach (var kv in fightTel.Played) tel.Played[kv.Key] = tel.Played.GetValueOrDefault(kv.Key) + kv.Value;
                foreach (var kv in fightTel.AutoPlayed) tel.AutoPlayed[kv.Key] = tel.AutoPlayed.GetValueOrDefault(kv.Key) + kv.Value;
                foreach (var kv in fightTel.Drawn) tel.Drawn[kv.Key] = tel.Drawn.GetValueOrDefault(kv.Key) + kv.Value;
            });
        engine.Run();

        int maxAct = rs.Visits.Count > 0 ? rs.Visits.Max(v => v.Act) : 1;
        int elites = rs.Visits.Count(v => v.Room == Room.Elite);
        int shops = rs.Visits.Count(v => v.Room == Room.Shop);
        int rests = rs.Visits.Count(v => v.Room == Room.Rest);
        int events = rs.Visits.Count(v => v.Room == Room.Event);
        string? deathEnc = rs.Phase == RunPhase.Lost
            ? (rs.Battles.Count > 0 && !rs.Battles[^1].Won ? rs.Battles[^1].Encounter
                : rs.Visits.Count > 0 ? $"Event/NonCombat:{rs.Visits[^1].Detail}" : "Unknown")
            : null;

        string arch = ClassifyArchetype(rs.Player);
        return new RunRecord(
            seed,
            ironclad ? "Ironclad" : "Mavuika",
            slPerFight > 0,
            rs.Phase == RunPhase.Won,
            rs.WonWithoutSl,
            rs.WonWithSl,
            maxAct,
            rs.Floor,
            rs.Player.CurrentHp,
            rs.Player.MaxHp,
            rs.Player.Gold,
            rs.Player.Deck.Count,
            elites, shops, rests, events,
            rs.SlTriggers, rs.SlRescues,
            rs.Player.MavuikaPermanentStrength,
            rs.Player.MavuikaRunSelfDamage,
            deathEnc,
            arch,
            rs.Player.Deck.Select(c => c.Upgraded ? c.Id + "+" : c.Id).ToList(),
            rs.Player.Relics.Select(r => r.ToString()).ToList(),
            tel.Offered, tel.Picked, tel.FirstOfferFloor, tel.FirstOfferPicked,
            tel.Played, tel.AutoPlayed, tel.Drawn);
    }

    public static string ClassifyArchetype(RunPersistentState p)
    {
        if (p.Ironclad)
        {
            var prof = NormalPlayerPolicy.AnalyzeDeck(p);
            if (prof.ExhaustPayoffs >= 3) return "消耗体系";
            if (prof.BlockCards >= 6 && p.Deck.Any(c => c.Id is "Barricade" or "BodySlam" or "Juggernaut")) return "格挡壁垒";
            if (prof.SelfHarmPayoffs >= 3) return "自伤卖血";
            if (prof.Scaling >= 3) return "力量直伤";
            return "均衡混搭";
        }
        else
        {
            var prof = NormalPlayerPolicy.AnalyzeDeck(p);
            int ext = prof.ExtinguishPayoffs;
            int soul = prof.HighNsPayoffs + (prof.NsGen >= 4 ? 1 : 0);
            int veh = prof.Vehicles;
            int blood = prof.SelfHarmPayoffs;
            int best = Math.Max(Math.Max(ext, soul), Math.Max(veh, blood));
            if (best < 2) return "混搭过渡";
            int tied = (ext >= best - 1 && ext >= 2 ? 1 : 0)
                     + (soul >= best - 1 && soul >= 2 ? 1 : 0)
                     + (veh >= best - 1 && veh >= 2 ? 1 : 0)
                     + (blood >= best - 1 && blood >= 2 ? 1 : 0);
            if (tied >= 2) return "混搭复合";
            if (ext == best) return "熄燃流";
            if (veh == best) return "驰轮车流";
            if (blood == best) return "自残流";
            return "蓄魂流";
        }
    }

    public static (CalibrationSummary Summary, List<RunRecord> Records) RunBatch(
        string label, bool ironclad, int runs, int slPerFight, int threads, ulong seedOffset = 1,
        Action<RunPersistentState>? configure = null)
    {
        var sw = Stopwatch.StartNew();
        var bag = new ConcurrentBag<RunRecord>();
        var opts = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, threads) };
        Parallel.For(0, runs, opts, i =>
        {
            bag.Add(RunSingle(seedOffset + (ulong)i, ironclad, slPerFight, null, configure));
        });
        sw.Stop();
        var list = bag.OrderBy(r => r.Seed).ToList();
        double n = list.Count;
        double winRate = list.Count(r => r.Won) / n;
        double ci95 = 1.96 * Math.Sqrt(Math.Max(0.0, winRate * (1.0 - winRate)) / n) * 100.0;
        var winners = list.Where(r => r.Won).ToList();
        var deaths = list.Where(r => r.DeathEncounter != null)
            .GroupBy(r => r.DeathEncounter!)
            .Select(g => (g.Key, g.Count()))
            .OrderByDescending(x => x.Item2)
            .Take(10).ToList();

        var summary = new CalibrationSummary(
            label, runs,
            list.Count(r => r.MaxAct >= 2) * 100.0 / n,
            list.Count(r => r.MaxAct >= 3) * 100.0 / n,
            winRate * 100.0,
            list.Count(r => r.WonWithoutSl) * 100.0 / n,
            ci95,
            list.Average(r => r.Floor),
            winners.Count > 0 ? winners.Average(r => r.DeckSize) : 0,
            winners.Count > 0 ? winners.Average(r => r.ElitesFought) : 0,
            list.Average(r => r.SlTriggers),
            list.Average(r => r.SlRescues),
            sw.Elapsed.TotalMilliseconds / n,
            deaths);
        return (summary, list);
    }

    /// <summary>
    /// Paired counterfactual Add-One-In experiment at real Act 1/2/3 reward forks:
    /// captures realistic mid-run states (after Floor 5 / 14 / 24), forks into Take(card) vs Skip,
    /// continues both branches with identical normal+SL policy and shared external scenario RNG.
    /// </summary>
    public static List<PairedCardResult> RunPairedCounterfactuals(
        IReadOnlyList<string> cardIds, int pairsPerCard, int slPerFight, int threads, ulong baseSeed = 50_000)
    {
        // Step 1: harvest realistic mid-run fork states across Acts 1, 2, 3
        var forkStates = new ConcurrentBag<RunState>();
        int targetHarvest = Math.Max(pairsPerCard, 200);
        Parallel.For(0, targetHarvest * 3, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            if (forkStates.Count >= targetHarvest) return;
            var rs = new RunState(baseSeed + (ulong)i, ironclad: false);
            var pol = NormalPlayerPolicy.CreateNormal();
            var ret = slPerFight > 0 ? NormalPlayerPolicy.CreateDeepSl() : null;
            var eng = new RunEngine(rs, pol, ret, slPerFight);
            int targetAct = (i % 3) + 1;
            int minFloor = targetAct == 1 ? 4 : targetAct == 2 ? 19 : 35;
            while (!rs.Over)
            {
                eng.Step();
                if (rs.Phase == RunPhase.Reward && rs.Floor >= minFloor)
                {
                    forkStates.Add(rs.Clone());
                    break;
                }
            }
        });
        var forks = forkStates.OrderBy(s => s.Seed).Take(pairsPerCard).ToList();

        // Step 2: for each target card, compare Take(card) vs Skip from the exact same fork states!
        var results = new ConcurrentBag<PairedCardResult>();
        Parallel.ForEach(cardIds, new ParallelOptions { MaxDegreeOfParallelism = threads }, cardId =>
        {
            int takeWins = 0, skipWins = 0;
            double sumDeltaWin = 0, sumDeltaWinSq = 0, sumDeltaFloor = 0, sumDeltaHp = 0;
            int n = forks.Count;
            foreach (var origin in forks)
            {
                var stTake = origin.Clone();
                var stSkip = origin.Clone();
                // Replace pending choice cleanly: Skip vs Force-Add cardId
                var engSkip = new RunEngine(stSkip, NormalPlayerPolicy.CreateNormal(),
                    slPerFight > 0 ? NormalPlayerPolicy.CreateDeepSl() : null, slPerFight);
                engSkip.ChooseReward(-1);
                engSkip.Run();

                var engTake = new RunEngine(stTake, NormalPlayerPolicy.CreateNormal(),
                    slPerFight > 0 ? NormalPlayerPolicy.CreateDeepSl() : null, slPerFight);
                stTake.Player.Deck.Add(new DeckCard(cardId));
                engTake.ChooseReward(-1); // clear pending reward
                engTake.Run();

                int wTake = stTake.Phase == RunPhase.Won ? 1 : 0;
                int wSkip = stSkip.Phase == RunPhase.Won ? 1 : 0;
                takeWins += wTake;
                skipWins += wSkip;
                double dw = wTake - wSkip;
                sumDeltaWin += dw;
                sumDeltaWinSq += dw * dw;
                sumDeltaFloor += stTake.Floor - stSkip.Floor;

                // Next 3 battles HP delta if both survived at least 1 battle after fork
                int b0 = origin.Battles.Count;
                int hpTake = stTake.Battles.Count > b0 ? stTake.Battles[Math.Min(stTake.Battles.Count - 1, b0 + 2)].AfterHp : 0;
                int hpSkip = stSkip.Battles.Count > b0 ? stSkip.Battles[Math.Min(stSkip.Battles.Count - 1, b0 + 2)].AfterHp : 0;
                sumDeltaHp += hpTake - hpSkip;
            }
            double meanDw = n > 0 ? sumDeltaWin / n : 0;
            double varDw = n > 1 ? Math.Max(0, (sumDeltaWinSq - n * meanDw * meanDw) / (n - 1)) : 0;
            double ci95 = n > 1 ? 1.96 * Math.Sqrt(varDw / n) * 100.0 : 0;
            results.Add(new PairedCardResult(
                cardId, Catalog.Get(cardId).Name, n, takeWins, skipWins,
                meanDw * 100.0, ci95, n > 0 ? sumDeltaFloor / n : 0, n > 0 ? sumDeltaHp / n : 0));
        });

        return results.OrderByDescending(r => r.DeltaWinPp).ToList();
    }

    public static void SaveJsonl<T>(string path, IEnumerable<T> items)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var sw = new StreamWriter(path);
        foreach (var item in items)
            sw.WriteLine(JsonSerializer.Serialize(item));
    }
}
