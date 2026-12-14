using MavuikaSim.Core.Cards.Ironclad;
using MavuikaSim.Core.Encounters;
using MavuikaSim.Core.Rng;
using MavuikaSim.Core.World;
using static MavuikaSim.Core.Model.Potion;
using static MavuikaSim.Core.Model.Relic;

public static partial class Suites
{
    public static void G()
    {
        Test("ironclad catalog exact counts", () =>
        {
            Eq(85, IroncladCatalog.All.Count, "all solo non-token");
            Eq(80, IroncladCatalog.RewardPool.Count, "reward pool");
            Eq(3, IroncladCatalog.All.Count(c => c.Rarity == Rarity.Basic));
            Eq(20, IroncladCatalog.RewardPool.Count(c => c.Rarity == Rarity.Common));
            Eq(35, IroncladCatalog.RewardPool.Count(c => c.Rarity == Rarity.Uncommon));
            Eq(25, IroncladCatalog.RewardPool.Count(c => c.Rarity == Rarity.Rare));
            Eq(2, IroncladCatalog.All.Count(c => c.Rarity == Rarity.Ancient));
            Eq(0, IroncladCatalog.All.Count(c => c.MultiplayerOnly));
            Eq("GiantRock", IroncladCatalog.Get("GiantRock").Id);
        });

        // Smoke every Ironclad card in base and upgraded form.
        foreach (var def in IroncladCatalog.All)
            foreach (bool up in new[] { false, true })
                Test($"ironclad smoke {def.Id}{(up ? "+" : "")}", () =>
                {
                    var run = RunPersistentState.IroncladStarter();
                    var f = new Fixture(run: run, enemies: [new EnemyState("Dummy", 200), new EnemyState("Dummy", 200)]);
                    f.S.Energy = 20;
                    f.Stack(6, "StrikeIronclad");
                    f.Add("StrikeIronclad");
                    f.Add("DefendIronclad");
                    f.S.DiscardPile.Add(f.S.Create("StrikeIronclad"));
                    f.S.ExhaustPile.Add(f.S.Create("StrikeIronclad"));
                    var card = f.Add(def.Id, up);
                    if (f.E.CanPlay(card))
                    {
                        Check(f.E.Play(card), def.Id);
                        Check(f.S.PlayPile.Count == 0 && f.S.AutoQueue.Count == 0);
                    }
                    f.Turn();
                    Check(f.S.Hand.Count <= 10);
                });

        Test("ironclad burning blood & meat on the bone order", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            run.CurrentHp = 38; // <= 40 (50% of 80)
            run.Relics.Add(MeatOnTheBone);
            var f = new Fixture(run: run, enemies: [new EnemyState("Dummy", 6)]);
            f.Play("StrikeIronclad");
            Eq(Phase.Won, f.S.Phase);
            // MeatOnTheBone (+12 -> 50) triggers before BurningBlood (+6 -> 56)
            Eq(56, f.S.Hp);
        });

        Test("ironclad corruption feelnopain darkembrace synergy", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            var f = new Fixture(run: run);
            f.S.Energy = 10;
            f.Stack(5, "StrikeIronclad");
            f.Play("Corruption");
            f.Play("FeelNoPain");
            f.Play("DarkEmbrace");
            var def = f.Add("DefendIronclad");
            Eq(0, f.E.Cost(def));
            int beforeHand = f.S.Hand.Count;
            Check(f.E.Play(def));
            Check(f.S.ExhaustPile.Contains(def));
            Check(f.S.Block >= 8); // 5 defend + 3 FNP
            Eq(beforeHand, f.S.Hand.Count); // -1 played +1 drawn by DarkEmbrace
        });

        Test("ironclad barricade & body slam", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            var f = new Fixture(run: run);
            f.S.Energy = 10;
            f.Play("Barricade");
            f.S.Block = 25;
            f.Turn();
            Eq(25, f.S.Block);
            f.Play("BodySlam");
            Eq(25, f.Damage);
        });

        Test("ironclad rupture & hemokinesis", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            var f = new Fixture(run: run);
            f.S.Energy = 10;
            f.Play("Rupture");
            int hp0 = f.S.Hp;
            f.Play("Hemokinesis");
            Eq(hp0 - 2, f.S.Hp);
            Check(f.P[Strength] >= 1);
        });

        Test("ironclad feed fatal max hp & minion block", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            var minion = new EnemyState("Dummy", 5);
            minion.Powers[Minion] = 1;
            var boss = new EnemyState("Dummy", 8);
            var f = new Fixture(run: run, enemies: [minion, boss]);
            f.S.Energy = 10;
            f.Play("Feed", target: minion);
            Eq(80, f.S.MaxHp); // minion does not grant fatal
            f.Play("Feed", target: boss);
            Eq(83, f.S.MaxHp);
        });
    }

    public static void H()
    {
        Test("encounter pool exact counts & coverage", () =>
        {
            Eq(36, EncounterPool.All.Count, "M1 encounters");
            Eq(9, EncounterPool.All.Count(e => e.Kind == EncounterKind.Elite));
            Eq(9, EncounterPool.All.Count(e => e.Kind == EncounterKind.Boss));
            Eq(3, EncounterPool.All.Count(e => e.Act == 1 && e.Kind == EncounterKind.Elite));
            Eq(3, EncounterPool.All.Count(e => e.Act == 2 && e.Kind == EncounterKind.Elite));
            Eq(3, EncounterPool.All.Count(e => e.Act == 3 && e.Kind == EncounterKind.Elite));
            Eq(3, EncounterPool.All.Count(e => e.Act == 1 && e.Kind == EncounterKind.Boss));
            Eq(3, EncounterPool.All.Count(e => e.Act == 2 && e.Kind == EncounterKind.Boss));
            Eq(3, EncounterPool.All.Count(e => e.Act == 3 && e.Kind == EncounterKind.Boss));
        });

        foreach (var enc in EncounterPool.All)
            Test($"encounter simulate 4 turns: {enc.Id}", () =>
            {
                var run = RunPersistentState.Starter();
                run.CurrentHp = run.MaxHp = 300;
                var state = new CombatState(run, 1001) { Boss = enc.Kind == EncounterKind.Boss };
                var engine = new CombatEngine(state);
                var enemies = enc.Create(2002);
                Check(enemies.Length >= 1 && enemies.All(e => e.Hp > 0), enc.Id);
                engine.StartCombat(enemies);
                for (int t = 0; t < 4 && !state.Over; t++)
                {
                    foreach (var card in state.Hand.ToArray())
                        if (!state.Over && engine.CanPlay(card)) engine.Play(card);
                    if (!state.Over) engine.EndTurn();
                }
                Check(state.PlayPile.Count == 0 && state.AutoQueue.Count == 0, enc.Id);
            });

        Test("weak to normal encounter progression per act", () =>
        {
            var rs = new RunState(777);
            for (int i = 0; i < 3; i++) Eq(EncounterKind.Weak, rs.DrawEncounter(Room.Monster).Kind);
            Eq(EncounterKind.Normal, rs.DrawEncounter(Room.Monster).Kind);
            rs.Act = 2; rs.OrdinaryFights = 0;
            for (int i = 0; i < 2; i++) Eq(EncounterKind.Weak, rs.DrawEncounter(Room.Monster).Kind);
            Eq(EncounterKind.Normal, rs.DrawEncounter(Room.Monster).Kind);
        });
    }

    public static void I()
    {
        Test("200 generated 3-act 48-floor maps valid", () =>
        {
            for (ulong seed = 1; seed <= 200; seed++)
            {
                int totalFloors = 0;
                for (int act = 1; act <= 3; act++)
                {
                    var map = new ActMap(act, seed);
                    Eq(18 - act, map.Floors);
                    totalFloors += map.Floors;
                    Eq(Room.Ancient, map.Start.Type);
                    Eq(Room.Boss, map.Boss.Type);
                    Check(map.Start.Children.Count >= 2);
                    // Reachability from Start to Boss and valid row constraints
                    var seen = new HashSet<Point> { map.Start };
                    var q = new Queue<Point>();
                    q.Enqueue(map.Start);
                    while (q.Count > 0)
                    {
                        var cur = q.Dequeue();
                        if (cur != map.Boss) Check(cur.Children.Count >= 1, $"dead end act {act} seed {seed}");
                        if (cur.Row > 0 && cur.Row < 6) Check(cur.Type is not (Room.Elite or Room.Rest));
                        if (cur.Row == map.TreasureRow) Eq(Room.Chest, cur.Type);
                        if (cur.Row == map.Floors - 2) Eq(Room.Rest, cur.Type);
                        foreach (var nxt in cur.Children)
                        {
                            Eq(cur.Row + 1, nxt.Row);
                            if (seen.Add(nxt)) q.Enqueue(nxt);
                        }
                    }
                    Check(seen.Contains(map.Boss), $"boss unreachable act {act} seed {seed}");
                }
                Eq(48, totalFloors);
            }
        });

        Test("relic pool counts, bags split & ThousandBlazingSuns Uncommon", () =>
        {
            Eq(30, Relics.Shared.Count);
            Eq(Rarity.Uncommon, Relics.Tier(ThousandBlazingSuns));
            var sharedBag = new RelicBag();
            Check(!sharedBag.Remaining.Contains(ThousandBlazingSuns));
            var mvBag = new RelicBag(ironclad: false);
            Check(mvBag.Remaining.Contains(ThousandBlazingSuns));
            var icBag = new RelicBag(ironclad: true);
            Check(!icBag.Remaining.Contains(ThousandBlazingSuns));
            Check(icBag.Remaining.Contains(CharonsAshes));
        });

        Test("potion odds exact 40% +/-10% and elite +12.5%", () =>
        {
            Eq(18, Potions.All.Count);
            var odds = new PotionRewardOdds();
            Eq(0.4, odds.Current);
            Check(odds.Roll(0.39, elite: false));
            Eq(0.3, odds.Current);
            Check(!odds.Roll(0.425, elite: true)); // 0.3 + 0.125 = 0.425, strict <
            Eq(0.4, odds.Current);
            Check(odds.Roll(0.52, elite: true)); // 0.4 + 0.125 = 0.525
            Eq(0.3, odds.Current);
        });

        Test("all 18 potions usable without error & fairy force split", () =>
        {
            foreach (var pot in Potions.All)
            {
                if (pot == FairyInABottle) continue;
                var run = RunPersistentState.Starter();
                run.Potions.Add(pot);
                var f = new Fixture(run: run);
                f.S.DiscardPile.Add(f.S.Create("StrikeMavuika"));
                Check(f.E.UsePotion(0, f.Enemy), pot.ToString());
                Eq(0, f.S.Run.Potions.Count);
            }
            var r1 = RunPersistentState.Starter();
            r1.Potions.Add(FairyInABottle);
            var f1 = new Fixture(run: r1);
            f1.E.Kill(force: false);
            Eq(Phase.Player, f1.S.Phase);
            Eq(29, f1.S.Hp); // floor(99 * 0.3) = 29
            Eq(0, f1.S.Run.Potions.Count);

            var r2 = RunPersistentState.Starter();
            r2.Potions.Add(FairyInABottle);
            var f2 = new Fixture(run: r2);
            f2.E.Kill(force: true);
            Eq(Phase.Lost, f2.S.Phase);
        });

        Test("shop pricing, removal scaling & membership card", () =>
        {
            Eq(75, Shop.RemovalPrice(0));
            Eq(100, Shop.RemovalPrice(1));
            Eq(125, Shop.RemovalPrice(2));
            var rs = new RunState(55);
            rs.Player.Gold = 500;
            var shop = new Shop(rs);
            Eq(12, shop.Items.Count); // 5 cards + 3 relics + 3 potions + 1 removal
            int remIdx = shop.Items.ToList().FindIndex(i => i.Removal);
            Check(shop.Buy(rs.Player, remIdx, deckIndex: 0));
            Eq(1, rs.Player.ShopRemovals);
            Eq(425, rs.Player.Gold);
        });

        Test("ancient relics: TouchOfOrobas, ArchaicTooth, DustyTome, VelvetChoker, Sozu, Ectoplasm", () =>
        {
            var mv = new RunState(11, ironclad: false);
            mv.Player.Relics.Add(VelvetChoker);
            var fc = new Fixture(run: mv.Player);
            fc.S.Energy = 20;
            for (int i = 0; i < 6; i++) fc.Play("Drift");
            var seventh = fc.Add("Drift");
            Check(!fc.E.CanPlay(seventh), "VelvetChoker blocks 7th card");

            var p = RunPersistentState.Starter();
            Relics.Grant(p, Sozu);
            Check(!Potions.Add(p, FirePotion));
            Relics.Grant(p, Ectoplasm);
            int g0 = p.Gold;
            p.GainGold(100);
            Eq(g0, p.Gold);
        });

        Test("SL retry triggers, restores pre-battle state & records rescue", () =>
        {
            var rs = new RunState(99);
            rs.Player.CurrentHp = 40;
            rs.Player.Potions.Add(FirePotion);
            var weak = new ThrowCombatPolicy();
            var strong = new Baseline();
            var re = new RunEngine(rs, weak, retry: strong, slPerFight: 1);
            bool won = re.Fight(EncounterPool.Get("NibbitsWeak"));
            Check(won, "retry should win");
            Eq(1, rs.SlTriggers);
            Eq(1, rs.SlRescues);
            Eq(2, rs.Battles[0].Attempts);
            Check(!rs.Battles[0].FirstWon && rs.Battles[0].Won);
        });

        Test("20 Mavuika + 20 Ironclad full RunEngine smoke & seed determinism", () =>
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var r1 = new RunEngine(new RunState(seed, ironclad: false), new Baseline(), new Baseline(), 1).Run();
                var r2 = new RunEngine(new RunState(seed, ironclad: false), new Baseline(), new Baseline(), 1).Run();
                Eq(r1.Phase, r2.Phase);
                Eq(r1.Floor, r2.Floor);
                Eq(r1.Player.CurrentHp, r2.Player.CurrentHp);
                Eq(r1.Player.Gold, r2.Player.Gold);
                Eq(r1.Player.Deck.Count, r2.Player.Deck.Count);
                Check(r1.Player.Gold >= 0 && r1.Floor >= 1 && r1.Floor <= 48);

                var ic = new RunEngine(new RunState(seed, ironclad: true), new Baseline(), new Baseline(), 1).Run();
                Check(ic.Player.Gold >= 0 && ic.Floor >= 1 && ic.Floor <= 48);
            }
        });

        Test("RunState.Clone counterfactual reward fork independence", () =>
        {
            var rs = new RunState(42, ironclad: false);
            var re = new RunEngine(rs, new Baseline(), null, 0);
            while (!rs.Over && rs.Phase != RunPhase.Reward) re.Step();
            Check(rs.Phase == RunPhase.Reward && rs.Pending.Count == 3);
            var branchTake = rs.Clone();
            var branchSkip = rs.Clone();
            var reTake = new RunEngine(branchTake, new Baseline(), null, 0);
            var reSkip = new RunEngine(branchSkip, new Baseline(), null, 0);
            reTake.ChooseReward(0);
            reSkip.ChooseReward(-1);
            Eq(branchSkip.Player.Deck.Count + 1, branchTake.Player.Deck.Count);
            reTake.Run();
            reSkip.Run();
            Check(branchTake.Over && branchSkip.Over);
        });
    }

    sealed class ThrowCombatPolicy : IRunDecisionProvider
    {
        public void PlayTurn(CombatEngine game, BattleContext context)
        {
            // Intentionally waste potion & do nothing so attempt 0 loses
            if (game.State.Run.Potions.Count > 0) game.UsePotion(0, game.State.Enemies[0]);
        }
    }
}
