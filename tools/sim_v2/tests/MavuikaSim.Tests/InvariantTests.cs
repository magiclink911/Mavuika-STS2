using System.Text.Json;
using MavuikaSim.Core.Rng;

static partial class Suites
{
    static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    static string Digest(CombatState s)
    {
        // Include dense map values (indexers aren't serialized) and every RNG word.
        object Values(PowerMap p) => Enumerable.Range(0, (int)Power.Count).Select(i => p[(Power)i]).ToArray();
        var observer = s.Observer;
        try
        {
            s.Observer = null;
            return JsonSerializer.Serialize(new { s, Player = Values(s.Powers), Enemies = s.Enemies.Select(e => Values(e.Powers)) }, Json);
        }
        finally { s.Observer = observer; }
    }

    public static void F()
    {
        Test("xoshiro reference", () =>
        {
            var r = new Xoshiro256StarStar(1);
            Eq(12966619160104079557UL, r.NextUInt64());
            Eq(9600361134598540522UL, r.NextUInt64());
        });
        Test("domain independence", () =>
        {
            var a = new CombatRngSet(77);
            var b = a.Clone();
            b.Shuffle.NextDouble();
            Check(a.Shuffle.State != b.Shuffle.State);
            Eq(a.CombatCardGeneration.State, b.CombatCardGeneration.State);
            Check(a.MonsterAi.State != a.CombatTargets.State);
        });
        Test("deep isolation", () =>
        {
            var f = new Fixture(run: RunPersistentState.Starter(), observer: new Probe());
            var s = f.S;
            s.DiscardPile.Add(s.Create("Drift"));
            s.ExhaustPile.Add(s.Create("Phlogiston"));
            s.PlayPile.Add(s.Create("Accelerate"));
            s.AutoQueue.Add(new(1, false));
            s.BlazeFallbacks.Add(5);
            s.Run.Potions.Add(Potion.FairyInABottle);
            var baseline = Digest(s);
            var copy = s.Clone();
            Check(copy.Observer == null);
            Eq(baseline, Digest(copy));
            foreach (var pile in new[] { copy.Hand, copy.DrawPile, copy.ExhaustPile, copy.PlayPile, copy.DiscardPile })
                pile[0].Growth++;
            copy.AutoQueue.Clear();
            copy.BlazeFallbacks.Clear();
            copy.Run.Potions.Clear();
            copy.Run.Relics.Clear();
            copy.Run.Deck.Clear();
            copy.Run.CurrentHp = 1;
            copy.Run.MavuikaRunSelfDamage++;
            copy.Turn.Finished++;
            copy.History.Entered++;
            copy.Powers[Strength]++;
            copy.Enemies[0].Hp--;
            copy.Enemies[0].Powers[Weak]++;
            foreach (var r in new[] { copy.Rng.Shuffle, copy.Rng.CombatTargets, copy.Rng.MonsterAi,
                copy.Rng.CombatCardSelection, copy.Rng.CombatCardGeneration }) r.NextUInt64();
            Eq(baseline, Digest(s));
            Check(baseline != Digest(copy));
        });
        Test("replay equal seeds", () =>
        {
            string Replay()
            {
                var f = new Fixture(enemies: Fabricator(), seed: 719, run: RunPersistentState.Starter());
                for (int i = 0; i < 3; i++)
                {
                    f.Play("SacredFlameLegacy", auto: true);
                    f.Play("BurningSky", auto: true);
                    f.Turn();
                }
                return Digest(f.S);
            }
            Eq(Replay(), Replay());
        });
        Func<EnemyState[]>[] encounters = [Dummy, ToadpolesWeak, SpinyToad, Fabricator, Entomancer, TheInsatiable];
        foreach (var encounter in encounters)
            Test($"fork and replay {encounter.Method.Name}", () =>
            {
                var run = RunPersistentState.Starter();
                run.Relics.Add(Relic.ThousandBlazingSuns);
                run.Deck.AddRange([new("BurningSky"), new("WhoDaresStop"), new("EngineRoar"),
                    new("NightLordPact"), new("SoulBurn"), new("Overload"), new("FullThrottle"),
                    new("SacredFlameLegacy"), new("SpeedUp"), new("Drift", true)]);
                var f = new Fixture(enemies: encounter(), seed: 721, run: run);
                for (int turn = 0; turn < 9 && !f.S.Over; turn++)
                {
                    var before = Digest(f.S);
                    var branch = new CombatEngine(f.S.Clone());
                    SimulateTurn(branch);
                    Check(before == Digest(f.S), "branch contaminated live state");
                    SimulateTurn(f.E);
                    Check(Digest(f.S) == Digest(branch.State), "replay diverged");
                }
            });
        foreach (var def in Catalog.All)
            Test($"telemetry {def.Id}", () =>
            {
                foreach (var ns in new[] { 0, 5, 30 })
                foreach (var upgraded in new[] { false, true })
                {
                    var probe = new Probe();
                    var a = new Fixture(ns);
                    var b = new Fixture(ns, observer: probe);
                    a.Smoke(def, upgraded);
                    b.Smoke(def, upgraded);
                    Check(probe.Events.Exists(e => e.Kind == EventKind.Played && e.Id == def.Id));
                    Check(Digest(a.S) == Digest(b.S), $"{def.Id} up={upgraded} NS={ns}");
                }
            });
    }

    static void SimulateTurn(CombatEngine engine)
    {
        for (int play = 0; play < 32 && !engine.State.Over; ++play)
        {
            var card = engine.State.Hand.Find(c => engine.CanPlay(c));
            if (card == null) break;
            Check(engine.Play(card));
        }
        engine.EndTurn();
    }
}
