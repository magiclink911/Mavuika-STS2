using MavuikaSim.Core.Ai;
using MavuikaSim.Core.Encounters;
using MavuikaSim.Core.World;
using static MavuikaSim.Core.Model.Potion;

public static partial class Suites
{
    public static void J()
    {
        Test("Gate2: SunsFall before SunfallSlash at 50 NS (147 vs 99 dmg)", () =>
        {
            var run = RunPersistentState.Starter();
            run.MaxEnergy = 5;
            var f = new Fixture(ns: 50, run: run, enemies: [new EnemyState("Dummy", 200)]);
            f.S.Hand.Clear();
            f.S.Energy = 5;
            f.Add("SunsFall");
            f.Add("SunfallSlash");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("Dummy", 10, 777, 0));
            // 50 NS: SunsFall 6 hits * floor(6*1.5)=9 = 54; then SunfallSlash (12+50)*1.5 = 93 -> total 147!
            Eq(147, f.Damage, "must play SunsFall before SunfallSlash");
        });

        Test("Gate2: StrongestName does NOT burn when cannot lethal", () =>
        {
            var f = new Fixture(enemies: [new EnemyState("Dummy", 100)]);
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("StrongestName");
            f.Add("StrikeMavuika");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("Dummy", 5, 101, 0));
            Check(!f.S.ExhaustPile.Any(c => c.Id == "StrongestName"), "must not waste StrongestName");
        });

        Test("Gate2: StrongestName chips then lethal snipes for permanent +1 Str", () =>
        {
            var f = new Fixture(enemies: [new EnemyState("Dummy", 11)]);
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("StrikeMavuika"); // 5 dmg -> 6 HP
            f.Add("StrongestName"); // 6 dmg -> lethal!
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("Dummy", 5, 102, 0));
            Eq(Phase.Won, f.S.Phase);
            Eq(1, f.S.Run.MavuikaPermanentStrength, "must chip with Strike then snipe with StrongestName");
        });

        Test("Gate2: DeathsThreshold NOT wasted at full HP, USED at half HP with block", () =>
        {
            var fFull = new Fixture(ns: 10, enemies: [new EnemyState("Dummy", 50)]);
            fFull.S.Hand.Clear();
            fFull.S.Energy = 3;
            fFull.Add("DeathsThreshold");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(fFull.E, new("Dummy", 5, 103, 0));
            Check(!fFull.S.ExhaustPile.Any(c => c.Id == "DeathsThreshold"), "no waste at full HP");

            var runLow = RunPersistentState.Starter();
            runLow.CurrentHp = 40;
            var fLow = new Fixture(ns: 10, run: runLow, enemies: [new EnemyState("Mawler", 72) { Move = 1 }]); // 14 incoming
            fLow.S.Hand.Clear();
            fLow.S.Energy = 3;
            fLow.Add("DeathsThreshold");
            planner.PlayTurn(fLow.E, new("MawlerNormal", 5, 104, 0));
            Check(fLow.S.ExhaustPile.Any(c => c.Id == "DeathsThreshold"), "should use DeathsThreshold at <=50% HP");
            Eq(50, fLow.S.Hp);
            Eq(10, fLow.S.Block);
        });

        Test("Gate2: ScorchedEarth + Scarred shuts down Entomancer 3x7", () =>
        {
            var run = RunPersistentState.Starter();
            run.CurrentHp = 61;
            var f = new Fixture(ns: 10, run: run, enemies: Entomancer());
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("ScorchedEarth");
            f.Add("Scarred");
            f.Add("TwinFlame");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("EntomancerElite", 22, 105, 0));
            f.Turn();
            // ScorchedEarth (-4 Str on Entomancer 3x7 -> 0x7!) + Scarred (-3 HP) => 58 HP!
            Eq(58, f.S.Hp, "ScorchedEarth + Scarred should reduce 21 incoming to 0");
        });

        Test("Gate2: ShatterDespair NOT suicide when cannot kill and no revive", () =>
        {
            var f = new Fixture(enemies: [new EnemyState("Dummy", 500)]);
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("ShatterDespair");
            f.Add("StrikeMavuika");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("Dummy", 10, 106, 0));
            Eq(0, f.P[ShatterDespair], "must not commit suicide with ShatterDespair");
        });

        Test("Gate2: Survival potion saves player from lethal incoming", () =>
        {
            var run = RunPersistentState.Starter();
            run.CurrentHp = 10;
            run.Potions.Add(BlockPotion);
            var f = new Fixture(run: run, enemies: [new EnemyState("Mawler", 72) { Move = 1 }]); // 14 dmg
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("DefendMavuika"); // 6 block (blessed) -> 8 dmg -> survives at 2 HP WITHOUT potion? Make incoming lethal:
            f.S.Nightsoul = 0; // Defend = 4 block, incoming 14 -> 10 dmg = LETHAL without BlockPotion!
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("MawlerNormal", 6, 107, 0));
            f.Turn();
            Check(f.S.Phase != Phase.Lost && f.S.Hp > 0, "must drink BlockPotion to survive lethal");
            Eq(0, f.S.Run.Potions.Count);
        });

        Test("Gate2: Zero hidden-draw-pile peeking invariant", () =>
        {
            var f1 = new Fixture(seed: 500, enemies: [new EnemyState("Mawler", 72) { Move = 1 }]);
            var f2 = new Fixture(seed: 500, enemies: [new EnemyState("Mawler", 72) { Move = 1 }]);
            // Identical hands, completely reversed draw piles!
            f2.S.DrawPile.Reverse();
            var p1 = new CombatPlanner(PlayerProfile.DeepOptimal);
            var p2 = new CombatPlanner(PlayerProfile.DeepOptimal);
            // Check initial chosen first card before any draw resolves: run with identical hand containing no-draw cards
            f1.S.Hand.Clear(); f2.S.Hand.Clear();
            f1.Add("StrikeMavuika"); f1.Add("DefendMavuika"); f1.Add("CrouchGuard");
            f2.Add("StrikeMavuika"); f2.Add("DefendMavuika"); f2.Add("CrouchGuard");
            p1.PlayTurn(f1.E, new("MawlerNormal", 4, 888, 0));
            p2.PlayTurn(f2.E, new("MawlerNormal", 4, 888, 0));
            Eq(f1.S.Block, f2.S.Block);
            Eq(f1.Damage, f2.Damage);
        });

        Test("Gate2: Ironclad Feed fatal snipe & no-waste", () =>
        {
            var run = RunPersistentState.IroncladStarter();
            var f = new Fixture(run: run, enemies: [new EnemyState("Dummy", 16)]);
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("StrikeIronclad"); // 6 dmg -> 10 HP
            f.Add("Feed");           // 10 dmg -> fatal +3 MaxHP!
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("Dummy", 5, 109, 0));
            Eq(Phase.Won, f.S.Phase);
            Eq(83, f.S.MaxHp, "Ironclad must snipe Feed for +3 MaxHP");
        });

        Test("Gate2: FranticEscape played to avoid Sandpit death", () =>
        {
            var f = new Fixture(enemies: TheInsatiable());
            f.Enemy.Powers[Sandpit] = 1; // dies next enemy turn if not escaped!
            f.Enemy.Move = 1;
            f.S.Hand.Clear();
            f.S.Energy = 3;
            f.Add("FranticEscape");
            f.Add("StrikeMavuika");
            var planner = new CombatPlanner(PlayerProfile.DeepOptimal);
            planner.PlayTurn(f.E, new("TheInsatiableBoss", 33, 110, 0));
            f.Turn();
            Check(f.S.Phase != Phase.Lost, "must play FranticEscape to survive Sandpit=1");
        });
    }
}
