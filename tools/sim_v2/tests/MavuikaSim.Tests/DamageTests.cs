static partial class Suites
{
    public static void D()
    {
        CombatInteractions();
        Test("blocked damage", () =>
        {
            var f = new Fixture();
            f.S.Block = 10;
            f.E.ReceiveDamage(10);
            Eq(3, f.E.Cost(f.Add("BurnOut")));
            Check(!f.E.CanPlay(f.Add("ObsidianPulse")));
        });
        Test("HP change only", () =>
        {
            var f = new Fixture();
            f.Play("NightLordPact");
            f.E.LoseHp(4);
            Eq((10, 0, 0), (f.S.Nightsoul, f.S.History.DamageEvents, f.S.Run.MavuikaRunSelfDamage));
        });
        Test("enemy, thorns, self", () =>
        {
            var f = new Fixture();
            f.E.ReceiveDamage(3, dealer: f.Enemy);
            f.Enemy.Powers[Thorns] = 4;
            f.Play("StrikeMavuika");
            f.E.SelfDamage(2);
            Eq((90, 3, 2), (f.S.Hp, f.S.History.DamageEvents, f.S.Run.MavuikaRunSelfDamage));
            Eq(0, f.E.Cost(f.Add("BurnOut")));
            Check(f.E.CanPlay(f.Add("ObsidianPulse")));
        });
        Test("run ledger", () =>
        {
            var f = new Fixture();
            f.E.ReceiveDamage(11);
            f.E.SelfDamage(5);
            var next = new Fixture(run: f.S.Run);
            next.Play("BlazingReckoning");
            Eq(5, next.Damage);
        });
        Test("merged immolation event", () =>
        {
            var f = new Fixture();
            f.Play("SelfImmolation");
            f.Play("SelfImmolation", true);
            f.Play("BurningHeart");
            f.Play("NightLordPact");
            f.Turn();
            Eq((96, 5, 10, 5, 1, 3), (f.S.Hp, f.S.Energy, f.S.Nightsoul, f.Damage,
                f.S.History.DamageEvents, f.S.Run.MavuikaRunSelfDamage));
            Eq(2, f.E.Cost(f.Add("BurnOut")));
        });
        Test("pact transition with one-shot", () =>
        {
            var f = new Fixture();
            f.Play("NightLordPact");
            f.Play("MoltenFlame");
            f.Play("BurningHeart");
            f.Play("GatheringSpark");
            f.E.SelfDamage(1);
            Eq((10, 6, 16), (f.S.Nightsoul, f.Damage, f.S.Energy));
        });
        foreach (var enemies in new[] { ToadpolesWeak(), SpinyToad() })
            Test($"heart vs {enemies[0].Id}", () =>
            {
                var f = new Fixture(enemies: enemies);
                f.Turn();
                Check(f.Enemy.Powers[Thorns] > 0);
                f.Play("BurningHeart");
                f.S.Nightsoul = 80;
                f.P[Strength] = 3;
                f.P[Weak] = 1;
                f.Enemy.Powers[Vulnerable] = 1;
                int hp = f.S.Hp;
                f.E.SelfDamage(1);
                Eq((hp - 1, 8 * enemies.Length), (f.S.Hp, f.Damage));
                f.P[Strength] = -9;
                f.E.SelfDamage(1);
                Eq(8 * enemies.Length, f.Damage);
            });
        Test("threshold full", () =>
        {
            var f = new Fixture(5);
            f.P[Dexterity] = 8;
            f.Play("DeathsThreshold");
            Eq((99, 0), (f.S.Hp, f.S.Block));
        });
        Test("threshold equal half", () =>
        {
            var f = new Fixture(5);
            f.S.Run.MaxHp = 100;
            f.S.Run.CurrentHp = 50;
            f.P[Frail] = 1;
            f.Play("DeathsThreshold");
            Eq((60, 10), (f.S.Hp, f.S.Block));
        });
        Test("deathbed multi-hit self-dmg aoe", () =>
        {
            var f = new Fixture(enemies: [new EnemyState("DummyA", 200), new EnemyState("DummyB", 200)]);
            f.Play("DeathbedBlaze");
            Eq((95, 42, 4), (f.S.Hp, f.Damage, f.S.Run.MavuikaRunSelfDamage));
            f.Play("DeathbedBlaze", true);
            Eq((91, 98, 8), (f.S.Hp, f.Damage, f.S.Run.MavuikaRunSelfDamage));
        });
        Test("self immolation 0 cost", () =>
        {
            var f = new Fixture();
            var c = f.Add("SelfImmolation");
            Eq(0, f.E.Cost(c));
        });
        Test("scorched and artifact", () =>
        {
            var f = new Fixture(enemies: ToadpolesWeak());
            var other = f.S.Enemies[1];
            other.Powers[Artifact] = 1;
            f.Play("ScorchedEarth", true);
            f.E.SelfDamage(2);
            f.E.SelfDamage(2);
            Eq((-6, 0, 0), (f.Enemy.Powers[Strength], other.Powers[Strength], other.Powers[Artifact]));
            f.Turn();
            Eq(0, f.Enemy.Powers[Strength]);
            f.E.SelfDamage(1);
            Eq(-6, other.Powers[Strength]);
        });
        Test("scorched same round", () =>
        {
            var f = new Fixture();
            f.Play("ScorchedEarth");
            f.Play("ShatterDespair");
            f.E.SelfDamage(1);
            f.Turn();
            f.E.SelfDamage(2);
            Eq((1, 2, -4), (f.S.RoundNumber, f.S.PlayerTurnNumber, f.Enemy.Powers[Strength]));
        });
        Test("scorched player phase only", () =>
        {
            var f = new Fixture();
            f.Play("ScorchedEarth");
            f.S.Phase = Phase.Enemy;
            f.E.SelfDamage(1);
            Eq(0, f.Enemy.Powers[Strength]);
        });
        Test("crucible pre-zero", () =>
        {
            var f = new Fixture();
            f.Play("CrucibleOfLife");
            f.Play("Drift");
            var c = f.Add("FullThrottle");
            Eq((0, 2), (f.E.Cost(c), f.E.Cost(c, true)));
            Check(f.E.Play(c));
            Eq((97, 17), (f.S.Hp, f.S.Energy));
            f.Play("FateWeaverStrike", auto: true);
            Eq(97, f.S.Hp);
        });
        Test("fatal persists", () =>
        {
            var f = new Fixture();
            f.Enemy.Hp = 6;
            f.Play("StrongestName");
            Eq((Phase.Won, 1), (f.S.Phase, f.S.Run.MavuikaPermanentStrength));
            var next = new Fixture(run: f.S.Run);
            Eq(1, next.P[Strength]);
            next.Play("ShatterDespair");
            next.Turn();
            Eq(1, next.P[Strength]);
        });
        Test("fabricator minion", () =>
        {
            var f = new Fixture(enemies: Fabricator());
            f.Turn();
            var bot = f.S.Enemies[1];
            Check(!bot.ShouldOwnerDeathTriggerFatal);
            bot.Hp = 1;
            f.Play("StrongestName", target: bot);
            Eq((0, 0), (f.P[Strength], f.S.Run.MavuikaPermanentStrength));
        });
        Test("shatter auto", () =>
        {
            var f = new Fixture();
            var c = f.Play("ShatterDespair", auto: true);
            Eq(0, f.P[ShatterDespair]);
            Check(f.S.DiscardPile.Contains(c));
            f.Turn();
            Eq(2, f.S.RoundNumber);
        });
        foreach (int hp in new[] { 99, 100 })
            Test($"resurrection {hp}", () =>
            {
                var f = new Fixture();
                f.S.Run.CurrentHp = f.S.Run.MaxHp = hp;
                f.Play("ResurrectionPoem");
                f.Play("ShatterDespair");
                f.Turn();
                Check(f.S.ExtraTurn);
                f.Turn();
                Eq((hp == 99 ? 33 : 34, 0, 2), (f.S.Hp, f.P[ResurrectionPoem], f.S.RoundNumber));
                f.E.Kill(false);
                Eq(Phase.Lost, f.S.Phase);
            });
        Test("lethal ledger and fairy", () =>
        {
            var f = new Fixture();
            f.S.Run.Potions.Add(Potion.FairyInABottle);
            f.E.SelfDamage(200);
            Eq((29, 0, 1, 0), (f.S.Hp, f.S.Run.Potions.Count, f.S.History.DamageEvents, f.S.Run.MavuikaRunSelfDamage));
        });
        Test("sandpit force bypass", () =>
        {
            var f = new Fixture(enemies: TheInsatiable());
            f.Play("ResurrectionPoem");
            f.S.Run.Potions.Add(Potion.FairyInABottle);
            f.Turn();
            Eq(4, f.Enemy.Powers[Sandpit]);
            Eq(6, f.S.Hand.Concat(f.S.DrawPile).Concat(f.S.DiscardPile).Count(c => c.Id == "FranticEscape"));
            for (int i = 0; i < 4; i++) f.Turn();
            Eq((Phase.Lost, 0, 1), (f.S.Phase, f.S.Hp, f.S.Run.Potions.Count));
        });
        Test("escape per instance", () =>
        {
            var f = new Fixture(enemies: TheInsatiable());
            f.Turn();
            var c = f.S.Hand[0];
            Check(f.E.Play(c));
            Eq((5, 2, 1), (f.Enemy.Powers[Sandpit], f.E.Cost(c), f.E.Cost(f.S.Hand[0])));
        });
        Test("status damage, growth and ethereal", () =>
        {
            var f = new Fixture();
            f.Add("Burn");
            f.Add("Wither").Growth = 2;
            f.Add("Dazed");
            f.S.Block = 1;
            f.Turn();
            Eq((89, 10, "Dazed"), (f.S.Hp, f.S.Run.MavuikaRunSelfDamage, f.S.ExhaustPile.Single().Id));
        });
        Test("hive and pheromones", () =>
        {
            var f = new Fixture(enemies: Entomancer());
            f.Play("TwinFlame");
            Eq(2, f.S.DrawPile.Count(c => c.Id == "Dazed"));
            f.Turn();
            Eq((78, 7), (f.S.Hp, f.S.History.DamageEvents));
            f.Turn();
            f.Turn();
            Eq((60, 2, 1), (f.S.Hp, f.Enemy.Powers[PersonalHive], f.Enemy.Powers[Strength]));
        });
        Test("weak vulnerable decimal", () =>
        {
            var f = new Fixture(10);
            f.P[Strength] = 3;
            f.P[Weak] = 1;
            f.Enemy.Powers[Vulnerable] = 1;
            Eq(16, f.E.PreviewDamage(f.Enemy, 10));
            Eq(10, f.E.PreviewDamage(f.Enemy, 10, props: ValueProp.Move | ValueProp.Unpowered));
        });
        Test("enemy plating and decay", () =>
        {
            var enemy = Dummy();
            enemy[0].Powers[Plating] = 3;
            var f = new Fixture(enemies: enemy);
            Eq(3, f.Enemy.Block);
            f.Turn();
            Eq(3, f.Enemy.Block);
            f.Turn();
            Eq(2, f.Enemy.Block);
        });
        Test("fresh debuff", () =>
        {
            var f = new Fixture();
            f.S.Phase = Phase.Enemy;
            f.E.Debuff(Frail, 1);
            f.S.Phase = Phase.Player;
            f.Turn();
            Eq(1, f.P[Frail]);
            f.Turn();
            Eq(0, f.P[Frail]);
        });
    }
}
