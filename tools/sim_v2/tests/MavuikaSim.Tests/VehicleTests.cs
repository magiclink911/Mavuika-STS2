static partial class Suites
{
    public static void C()
    {
        Test("zero drift stacks", () =>
        {
            var f = new Fixture();
            f.Stack(1);
            f.Play("Drift");
            f.Play("Drift");
            var car = f.Add("FullThrottle");
            Eq((1, 0), (f.E.Cost(car), f.S.History.Drawn));
            Check(f.E.Play(car));
            Eq(0, f.S.DriftDiscount);
        });
        Test("paid drift draw", () =>
        {
            var f = new Fixture(5);
            f.Stack(1);
            f.Play("Drift");
            Eq((1, 0), (f.S.Hand.Count, f.S.Nightsoul));
        });
        Test("Drift+ retained", () =>
        {
            var f = new Fixture();
            var drift = f.Add("Drift", true);
            f.Stack(6);
            f.Turn();
            Check(f.S.Hand.Contains(drift));
            Eq(6, f.S.Hand.Count);
        });
        Test("highest cost", () =>
        {
            var f = new Fixture();
            var a = f.Add("WhoDaresStop");
            var b = f.Add("FullThrottle");
            f.Play("EmergencyBrake");
            Eq((3, 3), (f.E.Cost(a), f.E.Cost(b)));
            f.Turn();
            Eq(4, f.E.Cost(a));
        });
        Test("random ties consume selection", () =>
        {
            var f = new Fixture();
            var a = f.Add("MotorViolence");
            var b = f.Add("FullThrottle");
            var rng = f.S.Rng.CombatCardSelection.Clone();
            int chosen = rng.NextInt(2);
            f.Play("EmergencyBrake");
            Eq((2 + chosen, 3 - chosen), (f.E.Cost(a), f.E.Cost(b)));
            Eq(rng.State, f.S.Rng.CombatCardSelection.State);
        });
        Test("auto vehicle", () =>
        {
            var f = new Fixture();
            var car = f.Add("TailFlame");
            f.Play("Drift");
            f.Play("EngineRoar", auto: true);
            Eq((1, 1, 0), (f.S.Turn.Vehicles, f.E.Cost(car), f.S.DriftDiscount));
        });
        Test("ancient release ignore self", () =>
        {
            var f = new Fixture();
            f.Play("AncientNameRelease");
            Eq(0, f.P[Strength]);
            f.Play("AncientNameRelease", true);
            Eq(2, f.P[Strength]);
            f.Play("EngineRoar");
            Eq(7, f.P[Strength]);
            f.Turn();
            Eq(0, f.P[Strength]);
        });
        Test("speed ignore self", () =>
        {
            var f = new Fixture();
            f.Play("SpeedUp");
            Eq(19, f.S.Energy);
            f.Play("EngineRoar", auto: true);
            f.Play("EngineRoar", auto: true);
            Eq(20, f.S.Energy);
        });
        Test("fishtail", () =>
        {
            var f = new Fixture();
            f.Add("Drift");
            f.Play("Fishtail");
            Eq(9, f.Damage);
            f.Add("Overload");
            f.Play("Fishtail");
            Eq(21, f.Damage);
        });
        Test("razor ordering", () =>
        {
            var f = new Fixture();
            f.Play("RazorOvertake", true);
            Eq(0, f.S.Hand.Count);
            Eq(("Phlogiston", false), (f.S.DiscardPile[0].Id, f.S.DiscardPile[0].Upgraded));
        });
        Test("finished only", () =>
        {
            var f = new Fixture();
            f.Play("EmergencyBrake");
            f.Play("FullThrottle");
            Eq((2, 28), (f.S.History.Hits, f.Damage));
        });
        Test("Overload follows entities", () =>
        {
            var f = new Fixture();
            f.Stack(3, "Phlogiston");
            var original = f.S.DrawPile.ToArray();
            f.Play("Overload", true);
            Eq(3, f.S.Turn.Phlogiston);
            Check(original.SequenceEqual(f.S.ExhaustPile));
            Check(f.S.DrawPile.Single().Upgraded);
        });
        Test("who skips moved and namesake", () =>
        {
            var f = new Fixture();
            f.Stack(1, "Accelerate");
            f.Stack(1, "EmergencyBrake");
            f.Stack(1, "WhoDaresStop");
            f.S.DiscardPile.Add(f.S.Create("TailFlame"));
            f.Stack(1);
            f.Play("WhoDaresStop");
            Eq((0, 3, 22), (f.S.Block, f.S.Turn.Vehicles, f.Damage));
            Check(f.S.Hand.Exists(c => c.Id == "WhoDaresStop"));
        });
        foreach (int limit in new[] { 9, 18 })
            Test($"fuel {limit}/{limit + 1}", () =>
            {
                var f = new Fixture();
                if (limit == 18) f.S.Run.Relics.Add(Relic.ThousandBlazingSuns);
                f.S.Run.CurrentHp = 30;
                f.P[MotorViolence] = 1;
                f.P[NightLordsEdict] = 1;
                for (int i = 0; i < limit; i++)
                {
                    f.Stack(1);
                    f.Play("Phlogiston", auto: true);
                    f.S.Hand.Clear();
                    f.E.SpendNightsoul(10);
                }
                Eq((limit, 30 + limit), (f.S.Turn.Drawn, f.S.Hp));
                f.Stack(1);
                f.Play("Phlogiston", true, true);
                Eq((limit, 30 + limit, 10, 21 + limit), (f.S.Turn.Drawn, f.S.Hp, f.S.Nightsoul, f.S.Energy));
            });
        Test("starter insertion once", () =>
        {
            var f = new Fixture(run: new() { Relics = [Relic.ThousandBlazingSuns] });
            Eq(("Phlogiston", false), (f.S.Hand.Single().Id, f.S.Hand.Single().Upgraded));
            f.Turn();
            Eq(1, f.S.Hand.Count);
        });
        Test("dragon upgrade and expiry", () =>
        {
            var f = new Fixture();
            f.Play("Dragonheart");
            var original = f.Play("TailFlame", true);
            var copy = f.S.Hand.Single();
            Eq((true, 0, original.InstanceId), (copy.Upgraded, f.E.Cost(copy), copy.OriginCardId!.Value));
            f.Turn();
            Eq(2, f.E.Cost(copy));
        });
        Test("dragon until played", () =>
        {
            var f = new Fixture();
            f.Play("Dragonheart");
            f.Play("TailFlame");
            var copy = f.S.Hand.Single();
            Check(f.E.Play(copy));
            Eq(2, f.E.Cost(copy));
        });
        Test("endless track vehicle and phlogiston block", () =>
        {
            var f = new Fixture();
            var et = f.Add("EndlessTrack");
            Eq(2, f.E.Cost(et));
            Check(f.E.Play(et));
            Eq(0, f.S.Block); // 1st play does not self-trigger
            f.Play("EndlessTrack", true); // 2nd play triggers 1st (+3), then rates become 7 / 3
            Eq(3, f.S.Block);
            f.Play("Accelerate"); // vehicle triggers +7 -> 10
            Eq(10, f.S.Block);
            f.Play("Phlogiston"); // phlogiston triggers +3 -> 13
            Eq(13, f.S.Block);
            f.S.DiscardPile.Add(f.S.Create("Wound"));
            f.E.ShuffleDiscard(); // no longer dumps phlogiston on shuffle
            Eq(0, f.S.DrawPile.Count(c => c.Id == "Phlogiston"));
        });
        Test("random auto hits valid target", () =>
        {
            var f = new Fixture(enemies: ToadpolesWeak());
            f.Enemy.Untargetable = true;
            f.Play("TailFlame", auto: true);
            Eq((21, 5), (f.Enemy.Hp, f.S.Enemies[1].Hp));
        });
    }
}
