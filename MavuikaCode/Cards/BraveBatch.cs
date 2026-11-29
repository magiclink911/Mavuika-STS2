using System.Linq;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>强硬奋战：手上有状态牌就打得特别疼。</summary>
public class StubbornStruggle() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int BlessedPain = 4;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    private static bool HasStatusInHand(Player? player) =>
        player is not null && PileType.Hand.GetPile(player).Cards.Any(c => c.Type == CardType.Status);

    protected override bool ShouldGlowGoldInternal =>
        HasStatusInHand(Owner) || Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new DamageVar("Smash", 36m, ValueProp.Move),
        new ExtraDamageVar(BlessedPain),
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                var baseDmg = ctx.GetCardBaseValueOrDefault("Damage");
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return baseDmg;
                }

                var raw = HasStatusInHand(ctx.Player) ? ctx.GetCardBaseValueOrDefault("Smash") : baseDmg;
                return raw + (Nightsoul.IsBlessed(ctx.Player) ? BlessedPain : 0m);
            },
            baseValue: 9m),
        ModCardVars.Computed("HasStatus", static ctx =>
            ctx.IsCardInCombat && HasStatusInHand(ctx.Player) ? 1m : 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["Smash"].UpgradeValueBy(4m);
        DynamicVars["LiveDamage"].UpgradeValueBy(3m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = (HasStatusInHand(Owner) ? DynamicVars["Smash"].BaseValue : DynamicVars.Damage.BaseValue)
                     + (Nightsoul.IsBlessed(Owner) ? BlessedPain : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>不稳定燃烧：0 费失去 2 点生命，回复 1 点生命，抽 2(3) 张牌。</summary>
public class UnstableBurning() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public const int HpLossAmount = 2;
    public const int HealAmount = 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(HpLossAmount),
        new HealVar(HealAmount),
        new CardsVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>夜神之赐：获得大量夜魂，消耗。</summary>
public class NightLordsGift() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Gain", 30m)];

    protected override void OnUpgrade() => DynamicVars["Gain"].UpgradeValueBy(10m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gain = DynamicVars["Gain"].IntValue;
        await Nightsoul.Gain(Owner, gain, this);
    }
}

/// <summary>英杰之焰：伤害等于当前夜魂的一半，不消耗夜魂。</summary>
public class HeroicFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx => ctx.IsCardInCombat && ctx.Player is not null
                ? Math.Floor(Nightsoul.Get(ctx.Player) / 2m)
                : 0m,
            baseValue: 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = Math.Floor(Nightsoul.Get(Owner) / 2m);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>血焰：失血换伤害与抽牌。</summary>
public class ScorchingSoul() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedDraw = 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(20m, ValueProp.Move),
        new HpLossVar(6m),
        new CardsVar(2),
        ModCardVars.Computed("BlessedCards", static ctx => ctx.GetCardBaseValueOrDefault("Cards") + BlessedDraw, baseValue: 3m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        var draw = DynamicVars.Cards.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedDraw : 0);
        await CardPileCmd.Draw(choiceContext, draw, Owner);
    }
}

/// <summary>最强之名：1 费固有稀有能力，在战斗开始 2(3) 回合内获胜则本局永久获得 2 点力量。</summary>
public class StrongestName() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if (Owner is null || CombatState is null)
            {
                return false;
            }

            var turnLimit = DynamicVars["TurnLimit"].IntValue;
            var currentTurn = StrongestNameHandler.GetCurrentTurn(Owner, CombatState);
            return currentTurn <= turnLimit
                && !StrongestNameHandler.HasActiveChallenge(CombatState, Owner, turnLimit);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("TurnLimit", 2m),
        new DynamicVar("StrengthGain", 2m),
        ModCardVars.Computed("EarnedStrength", static ctx => StrongestNameHandler.GetPermanentStrength(ctx.Player)),
        ModCardVars.Computed("HasEarned", static ctx => StrongestNameHandler.GetPermanentStrength(ctx.Player) > 0 ? 1m : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars["TurnLimit"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var turnLimit = DynamicVars["TurnLimit"].IntValue;
        var strengthGain = DynamicVars["StrengthGain"].IntValue;
        var currentTurn = StrongestNameHandler.GetCurrentTurn(Owner, CombatState);
        if (currentTurn > turnLimit)
        {
            return;
        }

        StrongestNameHandler.RegisterChallenge(CombatState, Owner, turnLimit, strengthGain);
        var power = await PowerCmd.Apply<StrongestNamePower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.RegisterChallenge(turnLimit, strengthGain);
    }
}

/// <summary>最强之名状态栏展示：超过限定回合时自动移除。</summary>
public class StrongestNamePower : Powers.MavuikaPower
{
    private bool _configured;
    private int _turnLimit = 2;
    private int _strengthGain = 2;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _configured = false;
        _turnLimit = 2;
        _strengthGain = 2;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("TurnLimit", 2m),
        new DynamicVar("StrengthGain", 2m)
    ];

    public void RegisterChallenge(int turnLimit, int strengthGain)
    {
        if (!_configured)
        {
            _configured = true;
            _turnLimit = turnLimit;
            _strengthGain = strengthGain;
        }
        else
        {
            _turnLimit = Math.Max(_turnLimit, turnLimit);
            _strengthGain = Math.Max(_strengthGain, strengthGain);
        }

        DynamicVars["TurnLimit"].BaseValue = _turnLimit;
        DynamicVars["StrengthGain"].BaseValue = _strengthGain;
        InvokeDisplayAmountChanged();
    }

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player
            && participants.Contains(Owner)
            && StrongestNameHandler.GetCurrentTurn(Owner.Player, combatState) > _turnLimit)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>最强之名持久力量控制器：挂在 Player 上跨战斗、跨读档保存，在战后判定胜负并在第 1 回合赋予力量。</summary>
public class StrongestNameHandler() : CustomSingletonModel(HookType.Combat)
{
    private sealed class ChallengeState
    {
        public int TurnLimit;
        public int StrengthGain;
        public int? FinalTurn;
        public bool Granted;
    }

    private static readonly SavedSpireField<Player, int> PermanentStrengthField =
        new(() => 0, "MavuikaPermanentStrength");

    private static readonly ConditionalWeakTable<ICombatState, HashSet<ulong>> AppliedInCombat = new();
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<ulong, ChallengeState>> ActiveChallenges = new();

    public static void Initialize() => _ = PermanentStrengthField;

    public static int GetCurrentTurn(Player? player, ICombatState? combatState) =>
        player?.PlayerCombatState?.TurnNumber ?? combatState?.RoundNumber ?? 1;

    public static int GetPermanentStrength(Player? player) =>
        player is null ? 0 : Math.Max(0, PermanentStrengthField.Get(player));

    public static void AddPermanentStrength(Player player, int delta)
    {
        if (delta <= 0)
        {
            return;
        }

        PermanentStrengthField.Set(player, GetPermanentStrength(player) + delta);
    }

    public static bool HasActiveChallenge(ICombatState? combatState, Player player, int minTurnLimit) =>
        combatState is not null
        && ActiveChallenges.TryGetValue(combatState, out var map)
        && map.TryGetValue(player.NetId, out var state)
        && state.TurnLimit >= minTurnLimit;

    public static void RegisterChallenge(ICombatState? combatState, Player player, int turnLimit, int strengthGain)
    {
        if (combatState is null)
        {
            return;
        }

        var map = ActiveChallenges.GetOrCreateValue(combatState);
        if (!map.TryGetValue(player.NetId, out var state))
        {
            state = new ChallengeState
            {
                TurnLimit = turnLimit,
                StrengthGain = strengthGain
            };
            map[player.NetId] = state;
        }
        else
        {
            state.TurnLimit = Math.Max(state.TurnLimit, turnLimit);
            state.StrengthGain = Math.Max(state.StrengthGain, strengthGain);
        }
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (ActiveChallenges.TryGetValue(room.CombatState, out var map))
        {
            foreach (var player in room.CombatState.Players)
            {
                if (map.TryGetValue(player.NetId, out var state))
                {
                    state.FinalTurn = GetCurrentTurn(player, room.CombatState);
                }
            }
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatVictory(CombatRoom room)
    {
        if (ActiveChallenges.TryGetValue(room.CombatState, out var map))
        {
            foreach (var player in room.CombatState.Players)
            {
                if (map.TryGetValue(player.NetId, out var state) && !state.Granted)
                {
                    var finalTurn = state.FinalTurn ?? room.CombatState.RoundNumber;
                    if (finalTurn <= state.TurnLimit)
                    {
                        state.Granted = true;
                        AddPermanentStrength(player, state.StrengthGain);
                    }
                }
            }
        }

        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || combatState.RoundNumber != 1)
        {
            return;
        }

        var applied = AppliedInCombat.GetOrCreateValue(combatState);
        foreach (var creature in participants)
        {
            if (creature.Player is not { } player || !applied.Add(player.NetId))
            {
                continue;
            }

            var bonus = GetPermanentStrength(player);
            if (bonus > 0)
            {
                await PowerCmd.Apply<StrengthPower>(choiceContext, creature, bonus, creature, null);
            }
        }
    }
}

/// <summary>焚心：每当你失去生命，对所有敌人造成伤害。</summary>
public class BurningHeart() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurningHeartPower>(
            choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }
}

/// <summary>焚心的能力本体。</summary>
public class BurningHeartPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0)
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        Flash();

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            combatState.Enemies,
            Amount,
            ValueProp.Move,
            Owner);
    }
}
