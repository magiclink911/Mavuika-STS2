using System.Linq;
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
using MegaCrit.Sts2.Core.ValueProps;
using Mavuika.MavuikaCode.Powers;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>火种收集：0 费普通技能，获得 5 夜魂并抽 1 张牌，若以此法燃火再抽 1 张牌（升级获得保留）。</summary>
public class EmberGathering() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite), NightsoulHoverTip];

    protected override bool ShouldGlowGoldInternal => !Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NightsoulGain", 5m),
        new CardsVar(1),
        new DynamicVar("IgniteDraw", 1m)
    ];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var wasBlessed = Nightsoul.IsBlessed(Owner);
        await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);

        var drawCount = DynamicVars.Cards.BaseValue
            + (!wasBlessed && Nightsoul.IsBlessed(Owner) ? DynamicVars["IgniteDraw"].BaseValue : 0m);
        await CardPileCmd.Draw(choiceContext, drawCount, Owner);
    }
}

/// <summary>燃素凝练：1(0) 费普通技能（消耗），将你的夜魂值翻倍。</summary>
public class PhlogistonCondense() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var current = Nightsoul.Get(Owner);
        if (current <= 0)
        {
            return;
        }

        await Nightsoul.Gain(Owner, current, this);
    }
}

/// <summary>焚天之志：回合开始，若处于夜魂加持则迸发 5 获 1 能量；否则获得 5(10) 点夜魂。</summary>
public class BlazeAmbition() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
        HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed),
        EnergyHoverTip
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NightsoulGain", 5m),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars["NightsoulGain"].UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<BlazeAmbitionPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        power?.AddFallback(DynamicVars["NightsoulGain"].IntValue);
    }
}

/// <summary>余烬不熄：每当你熄火时对所有敌人造成伤害；回合开始未处于夜魂加持时获得 5 点夜魂。</summary>
public class UndyingEmbers() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish),
        HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Unpowered),
        new DynamicVar("NightsoulGain", 5m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<UndyingEmbersPower>(
            choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }
}

/// <summary>焚天之志的能力本体。</summary>
public class BlazeAmbitionPower : MavuikaPower
{
    public const int BurstCost = 5;

    /// <summary>每次打出焚天之志记录的保底夜魂值（5 或 10），避免低级版覆盖高级版。</summary>
    private List<int> _fallbacks = new();

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _fallbacks = new List<int>();
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("FallbackTotal", 5m),
        new DynamicVar("MultiStack", 0m)
    ];

    public void AddFallback(int value)
    {
        _fallbacks.Add(value);
        DynamicVars["FallbackTotal"].BaseValue = _fallbacks.Sum();
        DynamicVars["MultiStack"].BaseValue = _fallbacks.Count > 1 ? 1m : 0m;
    }

    /// <summary>
    /// 放在 AfterSideTurnStartLate 阶段结算：确保永远晚于「余烬不熄 / 火神形态」的 AfterSideTurnStart 回夜魂，
    /// 无论玩家先打哪张能力，0 夜魂开局回合都会先由余烬不熄补 5 夜魂，再由焚天之志迸发 5 获 1 能量并触发熄火 AOE。
    /// </summary>
    public override async Task AfterSideTurnStartLate(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        var list = _fallbacks.Count > 0
            ? _fallbacks
            : Enumerable.Repeat(5, Math.Max(1, (int)Amount)).ToList();

        Flash();
        foreach (var fb in list)
        {
            if (Nightsoul.IsBlessed(player))
            {
                if (Burst.CanPay(player, BurstCost))
                {
                    await Burst.Pay(player, BurstCost, this);
                    await PlayerCmd.GainEnergy(1, player);
                }
            }
            else
            {
                await Nightsoul.Gain(player, fb, this);
            }
        }
    }
}

/// <summary>余烬不熄的能力本体。</summary>
public class UndyingEmbersPower : MavuikaPower
{
    public const int StartNightsoul = 5;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task OnExitedBlessed(Player player)
    {
        if (player.Creature.GetPower<UndyingEmbersPower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        power.Flash();
        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            combatState.Enemies,
            power.Amount,
            ValueProp.Unpowered,
            player.Creature);
    }

    /// <summary>保留在 AfterSideTurnStart（先于焚天之志/纳塔之誓的 AfterSideTurnStartLate），确保永远先回夜魂。</summary>
    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        if (Nightsoul.IsBlessed(player))
        {
            return;
        }

        Flash();
        await Nightsoul.Gain(player, StartNightsoul, this);
    }
}

/// <summary>复燃：进入夜魂加持时自动从抽牌堆或弃牌堆加入手牌且本回合 0 费。</summary>
public class RekindledFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    public static async Task OnEnteredBlessed(Player player)
    {
        var targets = PileType.Draw.GetPile(player).Cards
            .Concat(PileType.Discard.GetPile(player).Cards)
            .OfType<RekindledFlame>()
            .ToList();

        foreach (var card in targets)
        {
            if (PileType.Hand.GetPile(player).Cards.Count >= CardPile.MaxCardsInHand)
            {
                break;
            }

            await CardPileCmd.Add(card, PileType.Hand);
            card.EnergyCost.SetThisTurnOrUntilPlayed(0);
            card.InvokeEnergyCostChanged();
        }

        if (targets.Count > 0)
        {
            NightsoulDamageHandler.RefreshHandPreviews(player);
        }
    }
}

/// <summary>灵魂迸发：本场战斗每进入过一次夜魂加持，就额外造成一次伤害。</summary>
public class SoulBurst() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8m, ValueProp.Move),
        ModCardVars.Computed(
            "ExtraHits",
            static ctx => ctx.IsCardInCombat && ctx.Player is not null
                ? CombatTracker.EnteredBlessedInCombat(ctx.Player, ctx.CombatState)
                : 0m,
            baseValue: 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var extra = CombatTracker.EnteredBlessedInCombat(Owner, CombatState);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(1 + extra)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
