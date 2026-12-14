static partial class Suites
{
    static void TurnEffects()
    {
        Test("mixed turn-start powers", () =>
        {
            var f = new Fixture();
            f.Play("UndyingEmbers", true);
            f.Play("NatlanOath", true);
            f.Play("PyroArchonForm");
            f.Play("NingningXiuxiu");
            f.Play("NingningXiuxiu", true);
            f.Turn();
            Eq((9, 3, 5, 10), (f.Damage, f.P[Strength], f.S.Block, f.S.Nightsoul));
            Eq(2, f.S.Hand.Count(c => c.Id == "Phlogiston"));
            Eq(1, f.S.Hand.Count(c => c.Id == "Phlogiston" && c.Upgraded));
            Eq((2, 1), (f.S.Turn.Entered, f.S.Turn.Exited));
        });
        Test("heroic flame tutor and nightsoul", () =>
        {
            var f = new Fixture();
            f.S.DrawPile.Add(f.S.Create("SunfallSlash"));
            f.S.DrawPile.Add(f.S.Create("SunsFall"));
            var c0 = f.Add("HeroicFlame");
            Eq(0, f.E.Cost(c0));
            Check(f.E.Play(c0));
            Eq((1, 5, 1), (f.S.Hand.Count, f.S.Nightsoul, f.S.ExhaustPile.Count));
            f.S.DrawPile.Add(f.S.Create("PyroArchonForm"));
            f.Play("HeroicFlame", true);
            Eq((3, 10, 2), (f.S.Hand.Count, f.S.Nightsoul, f.S.ExhaustPile.Count));
        });
        Test("two tome powers resolve on exit", () =>
        {
            var f = new Fixture(5);
            f.Play("ObsidianTome");
            f.Play("ObsidianTome", true);
            f.Play("FateWeaverStrike");
            Eq(2, f.S.DrawPile.Count(c => c.Id == "Phlogiston"));
            Eq(1, f.S.DrawPile.Count(c => c.Upgraded));
        });
        Test("next-turn block uses actual block", () =>
        {
            var f = new Fixture(10);
            f.P[Dexterity] = 2;
            f.P[Frail] = 1;
            f.Play("FlameDance");
            f.Turn();
            Eq(9, f.S.Block);
            f.Turn();
            Eq(0, f.S.Block);
        });
        Test("fire wall initial draw modifier", () =>
        {
            var f = new Fixture(10);
            f.Stack(14);
            f.Play("FireWall");
            f.Turn();
            Eq(7, f.S.Hand.Count);
            f.Turn();
            Eq(5, f.S.Hand.Count);
        });
        Test("Kiongozi selects across piles", () =>
        {
            var f = new Fixture();
            f.Play("Kiongozi");
            f.Stack(6, "DefendMavuika");
            f.Stack(1, "Burn");
            f.Turn();
            Eq((6, 4, "Burn"), (f.S.Hand.Count, f.S.Energy, f.S.ExhaustPile.Single().Id));
        });
        Test("exit enables free prairie", () =>
        {
            var f = new Fixture(10);
            var card = f.Add("PrairieFire");
            f.Play("FuelDraw");
            Eq((0, 21), (f.E.Cost(card), f.S.Energy));
            f.Turn();
            Eq(2, f.E.Cost(card));
        });
        Test("stun after transition pair", () =>
        {
            var f = new Fixture(enemies: Entomancer());
            f.E.GainNightsoul(5);
            f.Play("FateWeaverStrike");
            f.Play("StrifeFlame");
            f.Turn();
            Eq(99, f.S.Hp);
            f.Turn();
            Eq(78, f.S.Hp);
        });
        Test("rekindle draw then discard up to cap", () =>
        {
            var f = new Fixture();
            for (int i = 0; i < 9; i++) f.Add("Wound");
            f.Stack(1, "RekindledFlame");
            var other = f.S.Create("RekindledFlame", true);
            f.S.DiscardPile.Add(other);
            f.E.GainNightsoul(5);
            Eq((10, false, 0), (f.S.Hand.Count, f.S.Hand[^1].Upgraded, f.E.Cost(f.S.Hand[^1])));
            Check(f.S.DiscardPile.Contains(other));
        });
        Test("full hand overflow", () =>
        {
            var f = new Fixture();
            for (int i = 0; i < 10; i++) f.Add("Wound");
            f.Play("ReigniteWill", auto: true);
            Eq((10, 2), (f.S.Hand.Count, f.S.DiscardPile.Count));
        });
    }

    static void CombatInteractions()
    {
        Test("fatal before extra turn expires", () =>
        {
            var f = new Fixture();
            f.Play("ShatterDespair");
            f.Turn();
            f.Enemy.Hp = 1;
            f.Play("StrikeMavuika");
            f.Turn();
            Eq((Phase.Won, 99), (f.S.Phase, f.S.Hp));
        });
        Test("frantic and wither growth distinct", () =>
        {
            var f = new Fixture();
            f.Add("Wither");
            f.S.IncreaseWitherLevel();
            f.Add("Wither");
            f.Turn();
            Eq((87, 12), (f.S.Hp, f.S.Run.MavuikaRunSelfDamage));
        });
        Test("fabricator capacity includes self", () =>
        {
            var f = new Fixture(enemies: [new("Fabricator", 150), new("Dummy", 9), new("Dummy", 9), new("Dummy", 9)]);
            f.S.Enemies[1].Hp = 0; // intent is already locked
            f.Turn();
            Eq((88, 4), (f.S.Hp, f.S.Enemies.Count));
        });
        Test("toadpole pattern", () =>
        {
            var f = new Fixture(enemies: ToadpolesWeak());
            f.Turn();
            Eq((92, 2, 0), (f.S.Hp, f.Enemy.Powers[Thorns], f.S.Enemies[1].Powers[Thorns]));
            f.Turn();
            Eq((83, 0, 2), (f.S.Hp, f.Enemy.Powers[Thorns], f.S.Enemies[1].Powers[Thorns]));
            f.Turn();
            Eq((67, 8), (f.S.Hp, f.S.History.DamageEvents));
        });
        Test("reflected damage goes through block", () =>
        {
            var f = new Fixture(enemies: SpinyToad());
            f.Turn();
            f.S.Block = 5;
            f.Play("TwinFlame");
            Eq((94, 1, 0), (f.S.Hp, f.S.History.DamageEvents, f.S.Run.MavuikaRunSelfDamage));
        });
        Test("invalid manual preserves state", () =>
        {
            var f = new Fixture();
            f.S.Energy = 1;
            var c = f.Add("SunfallSlash");
            Check(!f.E.Play(c));
            Check(f.S.Hand.Contains(c));
            Eq((1, 0), (f.S.Energy, f.S.Turn.Finished));
        });
        Test("auto blocked by hook", () =>
        {
            var f = new Fixture();
            var c = f.Add("ObsidianPulse");
            Check(!f.E.Play(c, auto: true));
            Check(f.S.DiscardPile.Contains(c));
            Eq(0, f.S.Turn.Finished);
        });
        Test("artifact and enemy duration", () =>
        {
            var f = new Fixture(enemies: ToadpolesWeak());
            f.Enemy.Powers[Artifact] = 1;
            f.Play("NightbreakFlame");
            f.Turn();
            Eq((0, 2), (f.Enemy.Powers[Vulnerable], f.S.Enemies[1].Powers[Vulnerable]));
        });
        Test("direct lethal", () =>
        {
            var f = new Fixture();
            f.E.LoseHp(99);
            Eq((Phase.Lost, 0), (f.S.Phase, f.S.History.DamageEvents));
        });
    }
}
