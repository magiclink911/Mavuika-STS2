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
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>落日：伤害等于本场战斗累计获得的夜魂值（通过 CombatTracker 官方次级资源监听记账）。</summary>
public class SunsFall() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx => !ctx.IsCardInCombat || ctx.Player is null
                ? 0m
                : CombatTracker.TotalNightsoulGained(ctx.Player, ctx.CombatState),
            baseValue: 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = (decimal)CombatTracker.TotalNightsoulGained(Owner, CombatState);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>燃素洪流：3 费抽牌给 3 能量，迸发 20 点夜魂整段再来一次。</summary>
public class PhlogistonSurge() : MavuikaCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        EnergyHoverTip
    ];

    public const int BurstCost = 20;

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(3),
        new EnergyVar(3)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await RunOnce(choiceContext);

        if (!Burst.CanPay(Owner, BurstCost))
        {
            return;
        }

        await Burst.Pay(Owner, BurstCost, this);
        await RunOnce(choiceContext);
    }

    private async Task RunOnce(PlayerChoiceContext choiceContext)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }
}

/// <summary>狂飙：对所有敌人造成伤害；本回合每打出过 1 张驰轮车牌，再造成 1 次伤害（查官方 CombatHistory）。</summary>
public class FullThrottle() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14m, ValueProp.Move),
        ModCardVars.Computed(
            "FlamestriderPlayed",
            static ctx => ctx.IsCardInCombat
                ? CombatTracker.FlamestriderPlayedThisTurn(ctx.Player, ctx.CombatState)
                : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasPlayedFlamestriderThisTurn(Owner, CombatState);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = CombatTracker.FlamestriderPlayedThisTurn(Owner, CombatState);
        var hits = 1 + played;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>谁要阻拦！：打出抽牌堆和弃牌堆中所有驰轮车牌（消耗；升级后费用减 1，保留消耗）。</summary>
public class WhoDaresStop() : MavuikaCard(4, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [MavuikaKeywords.Flamestrider, CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var cards = PileType.Draw.GetPile(Owner).Cards
            .Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(c => c != this && c is not WhoDaresStop && c.Keywords.Contains(MavuikaKeywords.Flamestrider))
            .ToList();

        foreach (var card in cards)
        {
            if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
            {
                break;
            }

            if (card.Pile?.Type is not (PileType.Draw or PileType.Discard))
            {
                continue;
            }

            await CardCmd.AutoPlay(choiceContext, card, target: null);
        }
    }
}

/// <summary>无尽赛道：每次洗牌往抽牌堆塞燃素。</summary>
public class EndlessTrack() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Count", 3m)];

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EndlessTrackPower>(
            choiceContext, Owner.Creature, DynamicVars["Count"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>无尽赛道的本体。</summary>
public class EndlessTrackPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterShuffle(PlayerChoiceContext choiceContext, Player player)
    {
        if (Owner.Player is not { } owner || player != owner)
        {
            return;
        }

        Flash();
        await PhlogistonFactory.Push(
            choiceContext, owner, (int)Amount, false, topOfDeck: false);
    }
}

/// <summary>沟通地脉：每累计获得 30 夜魂，给能量并抽牌。</summary>
public class LeyLineCommunion() : MavuikaCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int Threshold = 30;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<LeyLineCommunionPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.SyncAccumulatedDisplay();
    }
}

/// <summary>沟通地脉的本体：累计获得的夜魂每满 30 触发。</summary>
public class LeyLineCommunionPower : Powers.MavuikaPower
{
    private int _accumulated;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _accumulated = 0;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>图标上显示累计获得的夜魂。</summary>
    public override int DisplayAmount => _accumulated;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Accumulated", 0m),
        new EnergyVar("EnergyGain", 2),
        new DynamicVar("CardsGain", 2m)
    ];

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SyncAccumulatedDisplay();
        return Task.CompletedTask;
    }

    public void SyncAccumulatedDisplay()
    {
        var stacks = Math.Max(1, (int)Amount);
        DynamicVars["Accumulated"].BaseValue = _accumulated;
        DynamicVars["EnergyGain"].BaseValue = 2m * stacks;
        DynamicVars["CardsGain"].BaseValue = 2m * stacks;
        InvokeDisplayAmountChanged();
    }

    public static async Task OnGained(Player player, decimal amount)
    {
        if (amount <= 0 || player.Creature.GetPower<LeyLineCommunionPower>() is not { } power)
        {
            return;
        }

        power._accumulated += (int)amount;
        power.SyncAccumulatedDisplay();

        var stacks = Math.Max(1, (int)power.Amount);
        while (power._accumulated >= LeyLineCommunion.Threshold)
        {
            power._accumulated -= LeyLineCommunion.Threshold;
            power.SyncAccumulatedDisplay();
            power.Flash();
            await PlayerCmd.GainEnergy(2 * stacks, player);
            await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 2m * stacks, player);
        }
    }
}
