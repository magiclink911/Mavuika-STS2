sealed class Picker(int index = 0, int count = 0) : ICombatChoiceProvider
{
    public IReadOnlyList<CardInstance>? Options;
    public int ChooseLegacy(CombatState state, IReadOnlyList<CardInstance> options)
    {
        Options = options;
        return index;
    }
    public IReadOnlyList<CardInstance> ChooseSmoke(CombatState state, CardInstance source,
        IReadOnlyList<CardInstance> discard, int max) => discard.Reverse().Take(Math.Min(count, max)).ToArray();
}

static partial class Suites
{
    public static void E()
    {
        Test("legacy distinct and upgraded", () =>
        {
            var seen = new HashSet<string>();
            for (ulong seed = 0; seed < 500; seed++)
            {
                var picker = new Picker(2);
                var f = new Fixture(seed: seed, choices: picker);
                f.Play("SacredFlameLegacy", true);
                var options = picker.Options!;
                Eq(3, options.Select(c => c.Id).Distinct().Count());
                Check(options.All(c => c.Upgraded && Catalog.SacredFlameLegacyPool.Contains(c.Def)));
                Check(ReferenceEquals(options[2], f.S.Hand.Single()));
                foreach (var c in options) seen.Add(c.Id);
            }
            Eq(77, seen.Count);
        });
        Test("legacy auto first", () =>
        {
            var picker = new Picker(2);
            var f = new Fixture(choices: picker);
            f.Play("SacredFlameLegacy");
            var unused = new Picker(1);
            var g = new Fixture(choices: unused);
            g.Play("SacredFlameLegacy", auto: true);
            Check(unused.Options == null);
            Eq(picker.Options![0].Id, g.S.Hand.Single().Id);
        });
        Test("X discovery still spends", () =>
        {
            for (ulong seed = 0; seed < 1000; ++seed)
            {
                var f = new Fixture(seed: seed);
                f.S.Energy = 4;
                f.Play("SacredFlameLegacy");
                var c = f.S.Hand.Single();
                if (!c.Def.CostsX) continue;
                Eq(3, f.E.Cost(c));
                Check(f.E.Play(c));
                Eq((0, 15, 6), (f.S.Energy, f.S.Nightsoul, f.S.DrawPile.Count));
                return;
            }
            throw new Exception("X not discovered");
        });
        foreach (int n in Enumerable.Range(0, 5))
            Test($"smoke choice {n}", () =>
            {
                var f = new Fixture(choices: new Picker(count: n));
                for (int i = 0; i < 6; ++i) f.S.DiscardPile.Add(f.S.Create("StrikeMavuika"));
                var expected = f.S.DiscardPile.AsEnumerable().Reverse().Take(n).ToArray();
                f.Play("LordOfSmoke", n == 4);
                Check(f.S.Hand.SequenceEqual(expected));
                Check(f.S.Hand.All(c => f.E.Cost(c) == 0));
            });
        Test("auto smoke order", () =>
        {
            var f = new Fixture(choices: new Picker(count: 0));
            for (int i = 0; i < 5; i++) f.S.DiscardPile.Add(f.S.Create("DefendMavuika"));
            var expected = f.S.DiscardPile.Take(3).ToArray();
            f.Play("LordOfSmoke", auto: true);
            Check(f.S.Hand.SequenceEqual(expected));
        });
        Test("pilgrimage grants once without witnessing", () =>
        {
            var f = new Fixture();
            f.Play("HeroesPilgrimage");
            for (int i = 0; i < 7; i++) f.Turn();
            Eq((63, 0), (f.S.GrantedTribes, f.S.SeenTribes));
            Eq(6, f.S.Hand.Concat(f.S.DiscardPile).Concat(f.S.DrawPile).DistinctBy(c => c.Id).Count());
        });
        Test("six witnesses once", () =>
        {
            var log = new Probe();
            var f = new Fixture(observer: log);
            f.Play("HeroesPilgrimage");
            foreach (var id in new[] { "TribeOfSprings", "ChildrenOfEcho", "LordOfSmoke", "HangingWoods",
                "NationOfWolu", "FeatherFlowerGuild", "ChildrenOfEcho" }) f.Play(id, auto: true);
            Eq((0, 63), (f.S.GrantedTribes, f.S.SeenTribes));
            var autos = log.Events.Where(e => e.Kind == EventKind.AutoPlayed).ToArray();
            Eq(1, autos.Count(e => e.Id == "UnitedFront"));
            Eq(21, autos.Count(e => Catalog.UnitedFrontPowerPool.Any(d => d.Id == e.Id)));
            Eq(0, f.P[ResurrectionPoem]);
            f.Turn();
            Eq(0, f.S.GrantedTribes);
        });
        Test("upgraded front", () =>
        {
            var f = new Fixture();
            f.Play("UnitedFront", true);
            Eq((7, 1, 3, 2), (f.P[BurningHeart], f.S.ImmolationLoss, f.P[SacredFlameArena], f.P[Dragonheart]));
        });
        Test("children zones", () =>
        {
            var f = new Fixture();
            var a = f.Add("Drift");
            f.Stack(1, "DefendMavuika");
            f.S.DiscardPile.Add(f.S.Create("StrikeMavuika"));
            f.S.ExhaustPile.Add(f.S.Create("BlazingSun"));
            var status = f.Add("Burn");
            f.Play("ChildrenOfEcho");
            Check(a.Has(Keyword.Retain) && f.S.DrawPile[0].Upgraded && f.S.DiscardPile[0].Upgraded);
            Check(!status.Upgraded && !f.S.ExhaustPile[0].Upgraded);
        });
        Test("burnout per status", () =>
        {
            var f = new Fixture();
            f.P[Dexterity] = 1;
            f.Add("Wither");
            f.Stack(1, "FranticEscape");
            f.S.DiscardPile.Add(f.S.Create("Burn"));
            f.Play("ReigniteWillBurnout");
            Eq((3, 39), (f.S.ExhaustPile.Count, f.S.Block));
        });
        Test("reignite inheritance", () =>
        {
            var f = new Fixture();
            f.Play("ReigniteWill", true);
            Eq(2, f.S.Hand.Count);
            Check(f.S.Hand.All(c => c.Upgraded && c.GeneratedInCombat));
        });
    }
}
