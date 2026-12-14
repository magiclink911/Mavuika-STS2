static partial class Suites
{
    public static void B()
    {
        TurnEffects();
        Test("before combat", () => Eq(0, new CombatState(new(), 1).Nightsoul));
        Test("draw then ignite", () =>
        {
            var log = new Probe();
            var run = new RunPersistentState { Relics = [Relic.HeartOfFire], Deck = [new("FlameBlossom"), new("SoulBurst")] };
            var f = new Fixture(run: run, observer: log);
            Eq(2, log.Events.TakeWhile(e => e.Kind != EventKind.Nightsoul).Count(e => e.Kind == EventKind.Draw));
            Eq((10, 1, 0), (f.S.Nightsoul, f.S.Turn.Entered, f.E.Cost(f.S.Hand.Single(c => c.Id == "FlameBlossom"))));
            Check(f.E.Play(f.S.Hand.Single(c => c.Id == "SoulBurst")));
            Eq(16, f.Damage);
        });
        Test("opening rekindle", () =>
        {
            var run = new RunPersistentState { Relics = [Relic.HeartOfFire], Deck = [new("RekindledFlame")] };
            for (int i = 0; i < 5; i++) run.Deck.Add(new("SacredFlameArena", true));
            var f = new Fixture(run: run);
            Eq(6, f.S.Hand.Count);
            Eq(0, f.E.Cost(f.S.Hand[^1]));
        });
        Test("innate cap", () =>
        {
            var f = new Fixture(run: new() { Deck = Enumerable.Repeat(new DeckCard("NightLordsEdict"), 12).ToList() });
            Eq(10, f.S.Hand.Count);
        });
        Test("Fate snapshot", () => { var f = new Fixture(10); f.Play("FateWeaverStrike"); Eq((22, 5), (f.Damage, f.S.Nightsoul)); });
        Test("second hit updates NS", () =>
        {
            var f = new Fixture();
            f.P[Strength] = 12;
            f.Play("BlazingSun");
            Eq(41, f.Damage);
        });
        foreach (var (ns, hits) in new[] { (0, 1), (15, 2), (10, 3) })
            Test($"GodName {ns}", () => { var f = new Fixture(ns); f.Play("GodNameRelease"); Eq(hits, f.S.History.Hits); });
        foreach (var (ns, burning, expected) in new[] { (15, false, 43), (80, false, 244), (80, true, 299) })
            Test($"Sunfall {ns} burning={burning}", () =>
            {
                var f = new Fixture(ns);
                if (burning) f.S.Run.Relics.Add(Relic.BurningHeartOfFire);
                f.Play("SunfallSlash", true);
                Eq((expected, 0), (f.Damage, f.S.Nightsoul));
            });
        Test("SunsFall", () => { var f = new Fixture(30); f.Play("SunsFall"); Eq((4, 28), (f.S.History.Hits, f.Damage)); });
        Test("late arena", () =>
        {
            var f = new Fixture();
            f.Play("SacredFlameArena");
            f.E.GainNightsoul(5);
            f.Turn();
            Eq((2, 1, 1), (f.P[Strength], f.S.History.Entered, f.S.History.Exited));
            f.Turn();
            Eq(2, f.P[Strength]);
        });
        Test("exit alone", () => { var f = new Fixture(5); f.Play("SacredFlameArena", true); f.Turn(); Eq(0, f.P[Strength]); });
        Test("Edict cap", () =>
        {
            var f = new Fixture();
            f.Play("NightLordsEdict");
            Eq((120, 10), (f.S.NightsoulMax, f.S.Nightsoul));
            f.E.GainNightsoul(70);
            Eq((120, 120), (f.S.Nightsoul, f.S.History.NightsoulGained));
        });
        Test("Edict 1 NS", () =>
        {
            var f = new Fixture(1);
            f.P[NightLordsEdict] = 1;
            f.Play("FateWeaverStrike");
            Eq((20, 0), (f.Damage, f.S.Nightsoul));
        });
        Test("Edict does not add chunks", () =>
        {
            var f = new Fixture(1);
            f.P[NightLordsEdict] = 1;
            f.Play("BurningSky");
            Eq((1, 1), (f.S.History.Hits, f.S.Nightsoul));
        });
        foreach (int ns in Enumerable.Range(1, 4))
            Test($"ambition insufficient {ns}", () =>
            {
                var f = new Fixture(ns + 5);
                f.Play("BlazeAmbition");
                f.Turn();
                Eq((3, ns), (f.S.Energy, f.S.Nightsoul));
            });
        Test("ambition ordered stacks", () =>
        {
            var f = new Fixture();
            f.Play("BlazeAmbition", true);
            f.Play("BlazeAmbition");
            f.Turn();
            Eq((4, 5), (f.S.Energy, f.S.Nightsoul));
        });
        Test("ley thresholds and capped delta", () =>
        {
            var f = new Fixture();
            f.Play("LeyLineCommunion");
            f.Stack(6);
            f.E.GainNightsoul(65);
            Eq((22, 4, 5), (f.S.Energy, f.S.Hand.Count, f.S.LeyRemainder));
            f.E.GainNightsoul(60);
            Eq(20, f.S.LeyRemainder);
        });
        Test("condense doubled", () => { var f = new Fixture(); f.Play("NightLordsEdict"); f.Play("PhlogistonCondense"); Eq(30, f.S.Nightsoul); });
        Test("warden cap touch and exit", () =>
        {
            var f = new Fixture(80);
            f.Play("NightWarden", true);
            f.P[Dexterity] = 20;
            f.E.GainNightsoul(5);
            f.E.SpendNightsoul(80);
            Eq(11, f.S.Block);
        });
        Test("unpowered block and frail", () =>
        {
            var f = new Fixture();
            f.P[Dexterity] = 3;
            f.P[Frail] = 1;
            Eq(5, f.E.GainBlock(4));
            Eq(4, f.E.GainBlock(4, ValueProp.Unpowered));
        });
    }
}
