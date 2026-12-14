using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Ai;

/// <summary>
/// Unified HP-equivalent state evaluator for both Mavuika and Ironclad.
/// Runs an exact sandboxed EndTurn() so all 35 enemy intents, Thorns, Sandpit,
/// ShatterDespair, ScorchedEarth, Burn/Wither, UndyingEmbers, and SacredFlameArena are evaluated faithfully.
/// </summary>
public static class CombatEvaluator
{
    public readonly record struct EvalResult(double Score, bool Won, bool Died, int PostHp, int EndDamageDealt);

    public static EvalResult EvaluateEndOfTurn(
        CombatState root,
        CombatState candidate,
        int stepsTaken,
        int potionsUsed,
        int wastedStrongest,
        int wastedFeed,
        int wastedDeathThreshold,
        ulong evalSeed,
        bool isEliteOrBoss)
    {
        if (candidate.Phase == Phase.Won)
        {
            double winScore = 100_000.0
                + 4.5 * candidate.Hp
                + 32.0 * (candidate.Run.MavuikaPermanentStrength - root.Run.MavuikaPermanentStrength)
                + 18.0 * (candidate.Run.MaxHp - root.Run.MaxHp)
                - 14.0 * potionsUsed
                - 0.08 * stepsTaken;
            return new(winScore, true, false, candidate.Hp, candidate.History.DamageDealt - root.History.DamageDealt);
        }

        if (candidate.Phase == Phase.Lost || candidate.Hp <= 0)
            return new(-100_000.0 + candidate.History.DamageDealt, false, true, 0, candidate.History.DamageDealt - root.History.DamageDealt);

        // Snapshot key stats right before ending the player turn
        int preEndHp = candidate.Hp;
        int preEndRevives = candidate.Powers[ResurrectionPoem] +
            candidate.Run.Potions.Count(p => p == Potion.FairyInABottle);
        int retainedDriftPlus = candidate.Hand.Count(c => c.Id == "Drift" && c.Upgraded);
        int retainedCards = candidate.Hand.Count(c => c.Has(Keyword.Retain) || c.TempRetain);

        // Simulate EndTurn on an isolated sandbox clone (never mutates candidate or live RNG)
        var sim = PublicSandbox.Sanitize(candidate, evalSeed ^ 0x9E3779B97F4A7C15UL);
        var simEngine = new CombatEngine(sim, FastEvalChoice.Instance);
        bool takingExtraTurn = sim.Powers[ShatterDespair] > 0 && !sim.ExtraTurn;
        simEngine.EndTurn();

        // If ShatterDespair triggered an extra turn, play a fast greedy approximation of that extra turn
        // and end it so the AI actually sees whether the 2-turn combo kills or dies!
        if (takingExtraTurn && !sim.Over && sim.ExtraTurn)
        {
            PlayGreedyExtraTurn(simEngine);
            if (!sim.Over) simEngine.EndTurn();
        }

        if (sim.Phase == Phase.Won)
        {
            double winScore = 99_500.0
                + 4.5 * sim.Hp
                + 32.0 * (sim.Run.MavuikaPermanentStrength - root.Run.MavuikaPermanentStrength)
                + 18.0 * (sim.Run.MaxHp - root.Run.MaxHp)
                - 14.0 * potionsUsed
                - 0.08 * stepsTaken;
            return new(winScore, true, false, sim.Hp, sim.History.DamageDealt - root.History.DamageDealt);
        }

        if (sim.Phase == Phase.Lost || sim.Hp <= 0)
            return new(-95_000.0 + sim.History.DamageDealt, false, true, 0, sim.History.DamageDealt - root.History.DamageDealt);

        int postHp = sim.Hp;
        int postRevives = sim.Powers[ResurrectionPoem] +
            sim.Run.Potions.Count(p => p == Potion.FairyInABottle);
        bool triggeredRevive = postRevives < preEndRevives;

        // Compute enemy totals and estimated remaining fight horizon
        int liveEnemies = 0;
        int totalEnemyHp = 0;
        int rootLiveEnemies = 0;
        int rootEnemyHp = 0;
        foreach (var e in root.Enemies)
            if (e.Alive) { rootLiveEnemies++; rootEnemyHp += e.Hp; }
        foreach (var e in sim.Enemies)
            if (e.Alive) { liveEnemies++; totalEnemyHp += e.Hp; }

        int dmgDealt = Math.Max(0, rootEnemyHp - totalEnemyHp);
        int kills = Math.Max(0, rootLiveEnemies - liveEnemies);
        double expectedDpt = Math.Max(14.0, 18.0 + 3.0 * Math.Max(0, sim.Powers[Strength]) + sim.Nightsoul * 0.25);
        double horizon = Math.Clamp(totalEnemyHp / expectedDpt, 1.0, 9.0);

        // 1. HP conservation (nonlinear danger curve when low HP)
        int hpDelta = postHp - root.Hp; // positive = healed, negative = lost HP
        double lowHpMult = postHp < root.MaxHp * 0.35 ? 5.2 : postHp < root.MaxHp * 0.60 ? 4.0 : 3.2;
        double score = hpDelta >= 0 ? hpDelta * 2.6 : hpDelta * lowHpMult;
        if (postHp <= 12) score -= (13 - postHp) * 4.5;
        if (triggeredRevive) score -= 55.0; // don't casually burn ResurrectionPoem/Fairy if avoidable

        // 2. Enemy damage & kill rewards
        double dmgWeight = horizon <= 2.2 ? 1.55 : 1.15;
        score += dmgDealt * dmgWeight;
        score += kills * 18.0;
        // Bonus for removing enemy block on armored threats & priority minions
        foreach (var e in root.Enemies)
            if (e.Alive && !sim.Enemies.Exists(x => x.Id == e.Id && x.Alive))
                if (e.Id is "EyeWithTeeth" or "KinFollower" or "Noisebot" or "Zapbot" or "Stabbot" or "Wriggler" or "MagiKnight" or "SpectralKnight")
                    score += 9.0;

        // 3. Enemy debuffs & danger flags (Sandpit!)
        foreach (var e in sim.Enemies)
        {
            if (!e.Alive) continue;
            if (e.Powers[Vulnerable] > 0) score += Math.Min(e.Powers[Vulnerable], 3) * (horizon > 1.5 ? 4.5 : 2.5);
            if (e.Powers[Weak] > 0) score += Math.Min(e.Powers[Weak], 3) * 3.2;
            if (e.Powers[Sandpit] > 0)
            {
                if (e.Powers[Sandpit] <= 1) score -= 120.0;
                else if (e.Powers[Sandpit] == 2) score -= 35.0;
                else if (e.Powers[Sandpit] == 3) score -= 12.0;
            }
        }

        // 4. Persistent combat scaling (horizon-weighted!)
        score += EvaluatePowers(sim, root, horizon, isEliteOrBoss);

        // 5. Permanent cross-combat rewards (StrongestName / Feed)
        score += 34.0 * (sim.Run.MavuikaPermanentStrength - root.Run.MavuikaPermanentStrength);
        score += 20.0 * (sim.Run.MaxHp - root.Run.MaxHp);

        // 6. Nightsoul & retained resources
        if (!sim.Run.Ironclad)
        {
            int ns = sim.Nightsoul;
            // Value Nightsoul proportionally to deck's high-NS payoffs
            bool hasHighNs = HasDeckCard(sim, "SunsFall", "SunfallSlash", "BurningSky");
            score += ns * (hasHighNs ? 0.24 : 0.12);
            if (ns > 0) score += 2.2; // entering next turn blessed
            if (retainedDriftPlus > 0)
            {
                double vehDensity = VehicleRatio(sim);
                score += Math.Min(retainedDriftPlus, 2) * (1.2 + 4.5 * vehDensity);
            }
        }
        else
        {
            if (sim.Powers[Barricade] > 0)
                score += Math.Min(sim.Block, 60) * 0.95;
        }
        score += Math.Min(retainedCards, 3) * 0.8;

        // 7. Next-turn carry-over buffers
        score += sim.Powers[DrawNextTurn] * 2.8;
        score += sim.Powers[BlockNextTurn] * 0.9;
        if (sim.Run.Has(Relic.IceCream)) score += Math.Min(candidate.Energy, 4) * 3.5;

        // 8. Potion opportunity cost
        double potionCost = sim.Boss ? (sim.Enemies.Any(e => e.Id == "Aeonglass" || e.Id == "Queen" || e.Id == "TestSubject") ? 2.0 : 9.0)
            : isEliteOrBoss ? 11.0 : 20.0;
        if (root.Run.Potions.Count >= root.Run.PotionSlots) potionCost *= 0.65;
        score -= potionsUsed * potionCost;

        // 9. Strict card discipline penalties (never waste StrongestName / Feed / DeathsThreshold!)
        score -= wastedStrongest * 28.0;
        score -= wastedFeed * 24.0;
        score -= wastedDeathThreshold * 20.0;
        score -= stepsTaken * 0.05;

        // Slight tiebreak toward spending available energy usefully when safe
        if (preEndHp == postHp) score += 0.2;

        return new(score, false, false, postHp, dmgDealt);
    }

    static double EvaluatePowers(CombatState sim, CombatState root, double h, bool isEliteOrBoss)
    {
        var p = sim.Powers;
        var rp = root.Powers;
        double v = 0;

        // Strength & Dexterity
        v += p[Strength] * (1.8 + 1.15 * h);
        v += p[Dexterity] * (1.5 + 1.05 * h);

        // Mavuika powers (scaled by remaining fight horizon h!)
        double hLate = Math.Max(0, h - 1.0);
        v += p[PyroArchonForm] * (4.5 * hLate + 4.0);
        v += p[UndyingEmbers] * (0.95 * hLate + 1.5);
        v += p[MoltenFlame] * (3.2 * hLate + 2.0);
        v += p[NightWarden] * (1.6 * hLate + 2.0);
        v += p[SacredFlameArena] * (2.2 * hLate + 1.0);
        v += p[NameOfHumanity] * (3.5 * hLate + 2.5);
        v += p[LeyLineCommunion] * (4.0 * hLate + 2.0);
        v += p[BlazeAmbition] * (2.6 * hLate + 1.5);
        v += p[NatlanOath] * (2.4 * hLate + 1.5);
        v += p[ObsidianTome] * (1.8 * hLate + 1.0);
        v += p[UpgradedObsidianTome] * (2.4 * hLate + 1.2);
        v += p[NightLordsEdict] * (4.5 * hLate + 4.0);
        v += p[SpeedUp] * (3.2 * hLate + 2.0);
        v += p[Dragonheart] * (4.2 * hLate + 2.5);
        v += p[EndlessTrack] * (0.95 * hLate + 1.0);
        v += p[NingningXiuxiu] * (3.8 * hLate + 2.5);
        v += p[Kiongozi] * (3.5 * hLate + 2.0);
        v += p[BurningHeart] * (1.3 * hLate + 2.0);
        v += p[NightLordPact] * (0.45 * hLate + 1.0);
        v += p[ScorchedEarth] * (1.6 * hLate + 3.0);
        v += p[CrucibleOfLife] * (sim.Hp > sim.MaxHp * 0.45 ? 4.2 * hLate : 1.0);
        v += p[ResurrectionPoem] * (isEliteOrBoss ? 14.0 : 5.0);
        if (p[SelfImmolation] > 0)
        {
            double netEnergyVal = 4.2 - (sim.ImmolationLoss > 0 ? sim.ImmolationLoss / (double)p[SelfImmolation] : 2.0) * 1.4;
            v += p[SelfImmolation] * (netEnergyVal * hLate + 2.0);
        }
        if (p[HeroesPilgrimage] > 0)
        {
            int seen = System.Numerics.BitOperations.PopCount((uint)sim.SeenTribes);
            v += (h >= 4.0 ? 4.5 * hLate : 1.2 * hLate) + seen * 4.0;
        }

        // Ironclad powers (equal care & strength so Gate-3 Ironclad plays cleanly!)
        v += p[DemonForm] * (2.8 * hLate * 1.4);
        v += p[Corruption] * (h >= 2.0 ? 18.0 + 3.0 * hLate : 6.0);
        v += p[FeelNoPain] * (1.8 * hLate + 2.5);
        v += p[DarkEmbrace] * (4.0 * hLate + 3.0);
        v += p[Barricade] * (h >= 3.0 ? 12.0 + 2.5 * hLate : 3.0);
        v += p[Juggernaut] * (1.1 * hLate + 1.0);
        v += p[Rupture] * (2.4 * hLate + 1.5);
        v += p[CrimsonMantle] * (1.4 * hLate + 2.0);
        v += p[Cruelty] * (0.14 * hLate + 1.5);
        v += p[Aggression] * (2.5 * hLate + 2.0);
        v += p[Vicious] * (2.2 * hLate + 1.5);
        v += p[Inferno] * (1.2 * hLate + 1.5);
        v += p[Hellraiser] * (2.5 * hLate + 2.0);
        v += p[Unmovable] * (3.5 * hLate + 2.5);
        v += p[Pyre] * (3.5 * hLate + 2.5);
        v += p[Juggling] * (2.5 * hLate + 2.0);
        v += p[Stampede] * (3.0 * hLate + 2.0);
        v += p[FlameBarrier] * 4.5;
        v += p[Rage] * 2.0;
        v += p[OneTwoPunch] * 4.0;
        v += p[FreeAttack] * 4.0;
        v += p[Regen] * 2.4;
        v += p[Plating] * (1.2 * hLate + 1.0);
        v += p[Thorns] * (1.1 * hLate + 1.0);
        v += p[Colossus] * 4.0;

        // Avoid double-counting pre-existing root powers only when comparing relative gains (kept absolute for stability)
        _ = rp;
        return v;
    }

    static void PlayGreedyExtraTurn(CombatEngine engine)
    {
        var s = engine.State;
        for (int step = 0; step < 30 && !s.Over && s.Phase == Phase.Player; step++)
        {
            var playable = s.Hand.Where(c => engine.CanPlay(c) && c.Id != "ShatterDespair").ToList();
            if (playable.Count == 0) break;
            // Prioritize lethal / attacks in extra turn
            var best = playable.MaxBy(c =>
            {
                if (c.Def.Type == CardType.Attack)
                {
                    var t = s.Enemies.Where(e => e.Hittable).MinBy(e => e.Hp);
                    int est = t != null ? engine.PreviewDamage(t, 10) : 10;
                    return 50 + est - engine.Cost(c) * 3;
                }
                if (c.Def.Type == CardType.Skill && engine.Cost(c) == 0) return 40;
                return 10 - engine.Cost(c);
            });
            if (best == null) break;
            var target = s.Enemies.Where(e => e.Hittable).MinBy(e => e.Hp);
            if (!engine.Play(best, target)) break;
        }
    }

    static bool HasDeckCard(CombatState s, params string[] ids)
    {
        foreach (var c in s.DrawPile) if (ids.Contains(c.Id)) return true;
        foreach (var c in s.DiscardPile) if (ids.Contains(c.Id)) return true;
        foreach (var c in s.Hand) if (ids.Contains(c.Id)) return true;
        return false;
    }

    static double VehicleRatio(CombatState s)
    {
        int total = s.DrawPile.Count + s.DiscardPile.Count + s.Hand.Count;
        if (total == 0) return 0;
        int veh = s.DrawPile.Count(c => c.Def.IsVehicle) + s.DiscardPile.Count(c => c.Def.IsVehicle) + s.Hand.Count(c => c.Def.IsVehicle);
        return (double)veh / total;
    }

    sealed class FastEvalChoice : ICombatChoiceProvider
    {
        public static readonly FastEvalChoice Instance = new();
    }
}
