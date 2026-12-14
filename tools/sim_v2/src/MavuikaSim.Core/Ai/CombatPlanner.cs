using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;
using MavuikaSim.Core.World;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Ai;

public enum ActionKind { PlayCard, UsePotion }

public readonly record struct PlannedAction(ActionKind Kind, int IndexOrId, int TargetIndex, string Label);

public sealed record ReplayStep(
    int Floor, string Encounter, int Attempt, int Turn,
    int HpBefore, int MaxHp, int EnergyBefore, int NsBefore,
    string EnemiesSummary, string ActionsSummary, int HpAfter, double ChosenScore, double RunnerUpScore, bool PickedRunnerUp);

public sealed class ReplayBuffer
{
    public List<ReplayStep> Steps { get; } = [];
    public void Clear() => Steps.Clear();
}

public sealed record PlayerProfile(
    string Name,
    int NormalBeamWidth,
    int EliteBossBeamWidth,
    int MaxDepth,
    double MistakeRate,
    double MistakeMargin,
    bool IsDeepSl)
{
    public static readonly PlayerProfile NormalSkilled = new(
        "NormalSkilled", NormalBeamWidth: 10, EliteBossBeamWidth: 16, MaxDepth: 9,
        MistakeRate: 0.14, MistakeMargin: 5.5, IsDeepSl: false);

    public static readonly PlayerProfile DeepOptimal = new(
        "DeepOptimal", NormalBeamWidth: 18, EliteBossBeamWidth: 28, MaxDepth: 12,
        MistakeRate: 0.0, MistakeMargin: 0.0, IsDeepSl: true);
}

public sealed class CombatPlanner : ICombatChoiceProvider
{
    readonly PlayerProfile profile;
    readonly ReplayBuffer? replay;
    ulong evalCounter;

    public CombatPlanner(PlayerProfile profile, ReplayBuffer? replay = null)
    {
        this.profile = profile;
        this.replay = replay;
    }

    public void PlayTurn(CombatEngine game, BattleContext context)
    {
        var live = game.State;
        int hpBefore = live.Hp, eBefore = live.Energy, nsBefore = live.Nightsoul;
        string enemiesBefore = replay != null ? FormatEnemies(live) : "";
        List<string>? actionsLog = replay != null ? [] : null;

        bool isHeavy = live.Boss || context.Encounter.EndsWith("Elite", StringComparison.Ordinal);
        int width = isHeavy ? profile.EliteBossBeamWidth : profile.NormalBeamWidth;
        var decisionRng = new Xoshiro256StarStar(
            Xoshiro256StarStar.Derive(context.Seed, $"plan_{context.Attempt}_{live.PlayerTurnNumber}"));

        double firstChosenScore = 0, firstRunnerScore = 0;
        bool pickedRunner = false;
        bool recordedHeader = false;

        for (int replan = 0; replan < 14 && !live.Over && live.Phase == Phase.Player; replan++)
        {
            var (bestPlan, secondPlan) = SearchBestPlan(live, width, profile.MaxDepth, isHeavy,
                context.Seed ^ ((ulong)live.PlayerTurnNumber * 0x9E3779B97F4A7C15UL) ^ ((ulong)replan << 16));

            var chosen = bestPlan;
            if (!recordedHeader)
            {
                firstChosenScore = bestPlan.Eval.Score;
                firstRunnerScore = secondPlan?.Eval.Score ?? bestPlan.Eval.Score;
                recordedHeader = true;
            }

            // Human-realistic slight imperfection on non-lethal, safe, close alternatives
            if (profile.MistakeRate > 0 && secondPlan != null
                && !bestPlan.Eval.Won && !secondPlan.Eval.Died
                && bestPlan.Eval.Score - secondPlan.Eval.Score <= profile.MistakeMargin
                && decisionRng.NextDouble() < profile.MistakeRate)
            {
                chosen = secondPlan;
                pickedRunner = true;
            }

            if (chosen.Actions.Count == 0) break;

            bool anyExecuted = false;
            foreach (var act in chosen.Actions)
            {
                if (live.Over || live.Phase != Phase.Player) break;
                int drawnBefore = live.Turn.Drawn;
                int genBefore = live.Hand.Count(c => c.GeneratedInCombat);
                int shufflesBefore = live.Turn.Shuffles;
                int handCountBefore = live.Hand.Count;

                if (act.Kind == ActionKind.UsePotion)
                {
                    if ((uint)act.IndexOrId >= live.Run.Potions.Count) break;
                    EnemyState? target = (uint)act.TargetIndex < live.Enemies.Count ? live.Enemies[act.TargetIndex] : null;
                    string potName = live.Run.Potions[act.IndexOrId].ToString();
                    if (!game.UsePotion(act.IndexOrId, target)) break;
                    actionsLog?.Add($"喝药:{potName}");
                    anyExecuted = true;
                    break; // potion may draw/discover/shift slots -> replan cleanly
                }
                else
                {
                    var card = live.Hand.Find(c => c.InstanceId == act.IndexOrId);
                    if (card == null || !game.CanPlay(card)) break;
                    EnemyState? target = (uint)act.TargetIndex < live.Enemies.Count ? live.Enemies[act.TargetIndex] : null;
                    if (!game.Play(card, target)) break;
                    actionsLog?.Add(card.Upgraded ? $"{card.Def.Name}+" : card.Def.Name);
                    anyExecuted = true;

                    // Re-plan whenever new hidden information appeared (draw, discover, shuffle, vehicle discount, auto-play)
                    bool newInfo = live.Turn.Drawn != drawnBefore
                        || live.Turn.Shuffles != shufflesBefore
                        || live.Hand.Count(c => c.GeneratedInCombat) != genBefore
                        || card.Def.IsVehicle
                        || card.Id is "SacredFlameLegacy" or "LordOfSmoke" or "Overload" or "WhoDaresStop" or "ShatterDespair" or "InfernalBlade" or "Cascade" or "Havoc";
                    if (newInfo || live.Hand.Count >= handCountBefore) break;
                }
            }
            if (!anyExecuted) break;
        }

        if (replay != null)
        {
            replay.Steps.Add(new ReplayStep(
                context.Floor, context.Encounter, context.Attempt, live.PlayerTurnNumber,
                hpBefore, live.MaxHp, eBefore, nsBefore,
                enemiesBefore, actionsLog!.Count == 0 ? "(跳过回合)" : string.Join(" → ", actionsLog),
                live.Hp, Math.Round(firstChosenScore, 1), Math.Round(firstRunnerScore, 1), pickedRunner));
        }
    }

    sealed class SearchNode(
        CombatState state,
        List<PlannedAction> actions,
        int potionsUsed,
        int wastedStrongest,
        int wastedFeed,
        int wastedDeath,
        CombatEvaluator.EvalResult eval)
    {
        public CombatState State { get; } = state;
        public List<PlannedAction> Actions { get; } = actions;
        public int PotionsUsed { get; } = potionsUsed;
        public int WastedStrongest { get; } = wastedStrongest;
        public int WastedFeed { get; } = wastedFeed;
        public int WastedDeath { get; } = wastedDeath;
        public CombatEvaluator.EvalResult Eval { get; } = eval;
    }

    (SearchNode Best, SearchNode? Second) SearchBestPlan(
        CombatState live, int beamWidth, int maxDepth, bool isHeavy, ulong seedBase)
    {
        ulong seed = seedBase ^ (++evalCounter * 0x517CC1B727220A95UL);
        var rootState = PublicSandbox.Sanitize(live, seed);
        var rootEval = CombatEvaluator.EvaluateEndOfTurn(rootState, rootState, 0, 0, 0, 0, 0, seed, isHeavy);
        var rootNode = new SearchNode(rootState, [], 0, 0, 0, 0, rootEval);

        SearchNode best = rootNode;
        SearchNode? second = null;
        var frontier = new List<SearchNode> { rootNode };
        var visited = new HashSet<ulong> { PublicSandbox.Signature(rootState) };

        void Consider(SearchNode n)
        {
            if (n.Eval.Score > best.Eval.Score)
            {
                if (!SamePrefix(n.Actions, best.Actions)) second = best;
                best = n;
            }
            else if (!SamePrefix(n.Actions, best.Actions) && (second == null || n.Eval.Score > second.Eval.Score))
            {
                second = n;
            }
        }

        for (int depth = 0; depth < maxDepth && frontier.Count > 0; depth++)
        {
            var nextFrontier = new List<SearchNode>(beamWidth * 4);
            foreach (var node in frontier)
            {
                if (node.State.Over || node.State.Phase != Phase.Player) continue;
                ExpandNode(rootState, node, isHeavy, seed ^ ((ulong)(depth + 1) * 1315423911UL),
                    visited, nextFrontier, Consider);
            }
            if (nextFrontier.Count == 0) break;
            // If we already found a clear non-potion lethal with max permanent rewards, stop early
            if (best.Eval.Won && best.PotionsUsed == 0 && !HasFatalCardInHand(rootState)) break;

            nextFrontier.Sort((a, b) => b.Eval.Score.CompareTo(a.Eval.Score));
            if (nextFrontier.Count > beamWidth)
                nextFrontier.RemoveRange(beamWidth, nextFrontier.Count - beamWidth);
            frontier = nextFrontier;
        }

        return (best, second);
    }

    void ExpandNode(
        CombatState rootState,
        SearchNode node,
        bool isHeavy,
        ulong evalSeed,
        HashSet<ulong> visited,
        List<SearchNode> output,
        Action<SearchNode> consider)
    {
        var s = node.State;
        var probeEngine = new CombatEngine(s, this);
        var seenCardActions = new HashSet<(int CardKey, int Target)>();

        // 1. Card play actions
        for (int i = 0; i < s.Hand.Count; i++)
        {
            var card = s.Hand[i];
            if (!probeEngine.CanPlay(card)) continue;

            // Don't waste search budget on obviously redundant card copies
            int cardKey = PublicSandbox.ActionCardKey(probeEngine, card);
            if (card.Def.Target == TargetType.SingleEnemy)
            {
                // Try distinct hittable enemies (cap at 3 best targets: lowest HP, highest HP, highest threat)
                var targets = SelectCandidateTargets(s);
                foreach (int tIdx in targets)
                {
                    if (!seenCardActions.Add((cardKey, tIdx))) continue;
                    TryCardStep(rootState, node, card.InstanceId, tIdx, isHeavy, evalSeed, visited, output, consider);
                }
            }
            else
            {
                if (!seenCardActions.Add((cardKey, -1))) continue;
                TryCardStep(rootState, node, card.InstanceId, -1, isHeavy, evalSeed, visited, output, consider);
            }
        }

        // 2. Potion actions (allow up to 2 potions in a turn; only explore at shallow depth or danger)
        if (node.PotionsUsed < 2 && s.Run.Potions.Count > 0 && (node.Actions.Count <= 2 || node.Eval.Died || node.Eval.PostHp < s.MaxHp * 0.55 || isHeavy))
        {
            var seenPotions = new HashSet<(Potion, int)>();
            for (int slot = 0; slot < s.Run.Potions.Count; slot++)
            {
                var pot = s.Run.Potions[slot];
                if (pot == Potion.FairyInABottle) continue;
                bool targeted = pot is Potion.FirePotion or Potion.WeakPotion or Potion.VulnerablePotion;
                if (targeted)
                {
                    foreach (int tIdx in SelectCandidateTargets(s))
                    {
                        if (!seenPotions.Add((pot, tIdx))) continue;
                        TryPotionStep(rootState, node, slot, tIdx, isHeavy, evalSeed, visited, output, consider);
                    }
                }
                else
                {
                    if (!seenPotions.Add((pot, -1))) continue;
                    TryPotionStep(rootState, node, slot, -1, isHeavy, evalSeed, visited, output, consider);
                }
            }
        }
    }

    void TryCardStep(
        CombatState rootState, SearchNode node, int cardInstanceId, int targetIdx,
        bool isHeavy, ulong evalSeed, HashSet<ulong> visited, List<SearchNode> output, Action<SearchNode> consider)
    {
        var child = node.State.Clone();
        child.Observer = null;
        var engine = new CombatEngine(child, this);
        var card = child.Hand.Find(c => c.InstanceId == cardInstanceId);
        if (card == null) return;
        EnemyState? target = targetIdx >= 0 && targetIdx < child.Enemies.Count ? child.Enemies[targetIdx] : null;

        int permStrBefore = child.Run.MavuikaPermanentStrength;
        int maxHpBefore = child.Run.MaxHp;
        int hpBefore = child.Hp;
        string cardId = card.Id;

        if (!engine.Play(card, target)) return;

        int wastedStrongest = node.WastedStrongest +
            (cardId == "StrongestName" && child.Run.MavuikaPermanentStrength == permStrBefore ? 1 : 0);
        int wastedFeed = node.WastedFeed +
            (cardId == "Feed" && child.Run.MaxHp == maxHpBefore ? 1 : 0);
        int wastedDeath = node.WastedDeath +
            (cardId == "DeathsThreshold" && child.Hp - hpBefore <= 2 ? 1 : 0);

        ulong sig = PublicSandbox.Signature(child);
        if (!visited.Add(sig)) return;

        var actions = new List<PlannedAction>(node.Actions.Count + 1);
        actions.AddRange(node.Actions);
        actions.Add(new(ActionKind.PlayCard, cardInstanceId, targetIdx, cardId));

        var eval = CombatEvaluator.EvaluateEndOfTurn(
            rootState, child, actions.Count, node.PotionsUsed,
            wastedStrongest, wastedFeed, wastedDeath, evalSeed ^ sig, isHeavy);
        var childNode = new SearchNode(child, actions, node.PotionsUsed, wastedStrongest, wastedFeed, wastedDeath, eval);
        consider(childNode);
        if (!child.Over && child.Phase == Phase.Player)
            output.Add(childNode);
    }

    void TryPotionStep(
        CombatState rootState, SearchNode node, int slot, int targetIdx,
        bool isHeavy, ulong evalSeed, HashSet<ulong> visited, List<SearchNode> output, Action<SearchNode> consider)
    {
        var child = node.State.Clone();
        child.Observer = null;
        var engine = new CombatEngine(child, this);
        EnemyState? target = targetIdx >= 0 && targetIdx < child.Enemies.Count ? child.Enemies[targetIdx] : null;
        string label = child.Run.Potions[slot].ToString();

        if (!engine.UsePotion(slot, target)) return;

        ulong sig = PublicSandbox.Signature(child);
        if (!visited.Add(sig)) return;

        var actions = new List<PlannedAction>(node.Actions.Count + 1);
        actions.AddRange(node.Actions);
        actions.Add(new(ActionKind.UsePotion, slot, targetIdx, label));

        var eval = CombatEvaluator.EvaluateEndOfTurn(
            rootState, child, actions.Count, node.PotionsUsed + 1,
            node.WastedStrongest, node.WastedFeed, node.WastedDeath, evalSeed ^ sig, isHeavy);
        var childNode = new SearchNode(child, actions, node.PotionsUsed + 1,
            node.WastedStrongest, node.WastedFeed, node.WastedDeath, eval);
        consider(childNode);
        if (!child.Over && child.Phase == Phase.Player)
            output.Add(childNode);
    }

    static List<int> SelectCandidateTargets(CombatState s)
    {
        var list = new List<int>(3);
        for (int i = 0; i < s.Enemies.Count; i++)
            if (s.Enemies[i].Hittable) list.Add(i);
        if (list.Count <= 3) return list;
        int minHp = list.MinBy(i => s.Enemies[i].Hp);
        int maxHp = list.MaxBy(i => s.Enemies[i].Hp);
        int nonMinion = list.FirstOrDefault(i => i != minHp && i != maxHp && s.Enemies[i].ShouldOwnerDeathTriggerFatal, list[0]);
        var res = new List<int>(3) { minHp };
        if (!res.Contains(maxHp)) res.Add(maxHp);
        if (!res.Contains(nonMinion)) res.Add(nonMinion);
        return res;
    }

    static bool HasFatalCardInHand(CombatState s) =>
        s.Hand.Exists(c => c.Id is "StrongestName" or "Feed");

    static bool SamePrefix(List<PlannedAction> a, List<PlannedAction> b)
    {
        if (a.Count == 0 && b.Count == 0) return true;
        if (a.Count == 0 || b.Count == 0) return false;
        return a[0] == b[0];
    }

    // --- Context-aware ICombatChoiceProvider (for SacredFlameLegacy, LordOfSmoke, Ironclad selections, Potions) ---

    public EnemyState? ChooseTarget(CombatState state, CardInstance card) =>
        state.Enemies.Where(e => e.Hittable).MinBy(e => e.Hp);

    public int ChooseLegacy(CombatState state, IReadOnlyList<CardInstance> options)
    {
        if (options.Count <= 1) return 0;
        int bestIdx = 0;
        double bestScore = double.NegativeInfinity;
        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            double s = ScoreImmediateFreeCard(state, opt);
            if (s > bestScore) { bestScore = s; bestIdx = i; }
        }
        return bestIdx;
    }

    public IReadOnlyList<CardInstance> ChooseSmoke(CombatState state, CardInstance source,
        IReadOnlyList<CardInstance> discard, int max)
    {
        int space = Math.Max(0, 10 - state.Hand.Count);
        int take = Math.Min(max, space);
        if (take <= 0 || discard.Count == 0) return [];
        return discard
            .Where(c => !c.Has(Keyword.Unplayable))
            .OrderByDescending(c => ScoreImmediateFreeCard(state, c))
            .Take(take)
            .ToArray();
    }

    public int ChoosePotionCard(CombatState state, Potion potion, IReadOnlyList<CardInstance> options) =>
        ChooseLegacy(state, options);

    public IReadOnlyList<CardInstance> ChooseCards(CombatState state, CardInstance source,
        IReadOnlyList<CardInstance> options, int min, int max)
    {
        if (options.Count == 0 || max <= 0) return [];
        int count = Math.Clamp(max, min, options.Count);

        // Exhaust sinks: dump Curses -> Statuses -> Strikes -> Defends -> weakest cards
        if (source.Id is "TrueGrit" or "BurningPact" or "Brand" or "Purity" or "Thrash")
        {
            return options.OrderBy(c =>
                c.Def.Type == CardType.Curse ? 0 :
                c.Def.Type == CardType.Status ? 1 :
                c.Def.Rarity == Rarity.Basic && c.Def.Type == CardType.Attack ? 2 :
                c.Def.Rarity == Rarity.Basic ? 3 :
                c.Def.Type == CardType.Power ? 9 : 5)
                .Take(count).ToArray();
        }
        // Upgrade selection (Armaments)
        if (source.Id == "Armaments")
        {
            return options.OrderByDescending(c =>
                (c.Def.BaseCost > c.Def.UpgradedCost ? 20 : 0)
                + (int)c.Def.Rarity * 4
                + (c.Def.Type == CardType.Power ? 8 : c.Def.Type == CardType.Attack ? 5 : 4))
                .Take(count).ToArray();
        }
        // Draw-pile tutor (HeroicFlame): pick highest-impact playable cards up to hand space
        if (source.Id == "HeroicFlame")
        {
            int space = Math.Max(0, 10 - state.Hand.Count);
            int take = Math.Min(count, space);
            if (take <= 0) return [];
            return options
                .Where(c => !c.Has(Keyword.Unplayable) && c.Def.Type is not (CardType.Status or CardType.Curse))
                .OrderByDescending(c =>
                    ScoreImmediateFreeCard(state, c)
                    + (c.LocalCost <= state.Energy ? 14.0 : -8.0)
                    - c.LocalCost * 2.5)
                .Take(take).ToArray();
        }
        // Recovery / top-of-deck / copy (Headbutt, Exhume, DualWield, LiquidMemories)
        return options.OrderByDescending(c => ScoreImmediateFreeCard(state, c))
            .Take(count).ToArray();
    }

    static double ScoreImmediateFreeCard(CombatState state, CardInstance card)
    {
        if (card.Has(Keyword.Unplayable)) return -100;
        double v = card.Def.BaseCost * 6.0 + (card.Upgraded ? 5.0 : 0.0);
        int totalEnemyHp = state.Enemies.Where(e => e.Alive).Sum(e => e.Hp);
        bool longFight = totalEnemyHp > 90;
        if (card.Def.Type == CardType.Power) v += longFight ? 14.0 : 2.0;
        if (card.Def.Type == CardType.Attack) v += 9.0 + (card.Def.Target == TargetType.AllEnemies && state.Enemies.Count(e => e.Alive) > 1 ? 8.0 : 0.0);
        if (card.Def.Type == CardType.Skill) v += 7.0;
        if (card.Def.CostsX) v -= 6.0; // X-cost does not benefit from FreeOnce!
        if (card.Id is "PyroArchonForm" or "SunfallSlash" or "SunsFall" or "FullThrottle" or "Impervious" or "Offering" or "Bludgeon" or "FiendFire" or "DemonForm" or "Corruption")
            v += 12.0;
        if (card.Id is "EmergencyBrake" or "FlameDance" or "NightsoulWard" or "Scarred" or "ShrugItOff" or "FlameBarrier")
            v += state.Hp < state.MaxHp * 0.65 ? 10.0 : 4.0;
        return v;
    }

    static string FormatEnemies(CombatState s) =>
        string.Join(", ", s.Enemies.Where(e => e.Alive).Select(e => $"{e.Id}({e.Hp}/{e.MaxHp},B{e.Block})"));
}
