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
/// <summary>落日：2 费稀有单体攻击，造成 7(8) 点伤害，当前每有 10 点夜魂额外造成 1 次伤害。</summary>
public class SunsFall() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int NightsoulPerExtraHit = 10;

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= NightsoulPerExtraHit;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7m, ValueProp.Move),
        ModCardVars.Computed(
            "ExtraHits",
            static ctx => ctx.IsCardInCombat && ctx.Player is not null
                ? Nightsoul.Get(ctx.Player) / NightsoulPerExtraHit
                : 0m,
            baseValue: 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var extra = Nightsoul.Get(Owner) / NightsoulPerExtraHit;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(1 + extra)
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
        NightsoulHoverTip,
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

/// <summary>无尽赛道：2 费稀有驰轮车能力，每打出 1 张驰轮车牌获得 3(4) 点格挡，每打出 1 张燃素获得 1(2) 点格挡。</summary>
public class EndlessTrack() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("VehicleBlock", 3m),
        new DynamicVar("PhlogistonBlock", 1m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["VehicleBlock"].UpgradeValueBy(1m);
        DynamicVars["PhlogistonBlock"].UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.GetPower<EndlessTrackPower>() is { } existing && existing.Amount > 0)
        {
            await existing.GrantForVehicleAsync();
        }

        var vBlock = DynamicVars["VehicleBlock"].BaseValue;
        var pBlock = DynamicVars["PhlogistonBlock"].BaseValue;
        var power = await PowerCmd.Apply<EndlessTrackPower>(
            choiceContext, Owner.Creature, vBlock, Owner.Creature, this);
        power?.AddRates(vBlock, pBlock);
        power?.IgnoreSelfOnce(this);
    }
}

/// <summary>无尽赛道的本体：每打出驰轮车牌或燃素时获得对应格挡（支持多张不同升级叠加）。</summary>
public class EndlessTrackPower : Powers.MavuikaPower
{
    private decimal _vehicleBlock;
    private decimal _phlogistonBlock;
    private HashSet<CardModel> _ignoredCards = new();

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _vehicleBlock = 0m;
        _phlogistonBlock = 0m;
        _ignoredCards = new HashSet<CardModel>();
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("VehicleBlock", 3m),
        new DynamicVar("PhlogistonBlock", 1m)
    ];

    private decimal VehicleBlockRate => _vehicleBlock > 0m ? _vehicleBlock : Amount;
    private decimal PhlogistonBlockRate => _phlogistonBlock > 0m ? _phlogistonBlock : Math.Max(1m, Math.Floor(Amount / 3m));

    public void AddRates(decimal vehicleBlock, decimal phlogistonBlock)
    {
        _vehicleBlock += vehicleBlock;
        _phlogistonBlock += phlogistonBlock;
        DynamicVars["VehicleBlock"].BaseValue = _vehicleBlock;
        DynamicVars["PhlogistonBlock"].BaseValue = _phlogistonBlock;
        InvokeDisplayAmountChanged();
    }

    public void IgnoreSelfOnce(CardModel card) => _ignoredCards.Add(card);

    public async Task GrantForVehicleAsync()
    {
        if (Owner.IsDead || VehicleBlockRate <= 0m)
        {
            return;
        }

        Flash();
        await CreatureCmd.GainBlock(Owner, VehicleBlockRate, ValueProp.Unpowered, null);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.IsDead || cardPlay.Card.Owner?.Creature != Owner)
        {
            return;
        }

        if (_ignoredCards.Remove(cardPlay.Card))
        {
            return;
        }

        var block = 0m;
        if (cardPlay.Card.Keywords.Contains(MavuikaKeywords.Flamestrider))
        {
            block += VehicleBlockRate;
        }

        if (cardPlay.Card is Phlogiston)
        {
            block += PhlogistonBlockRate;
        }

        if (block <= 0m)
        {
            return;
        }

        Flash();
        await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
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

/// <summary>沟通地脉的本体：每张独立实例化，各自从 0/30 累计获得的夜魂，每满 30 独立触发。</summary>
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

    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    /// <summary>图标上显示本张沟通地脉独立累计获得的夜魂。</summary>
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
        DynamicVars["Accumulated"].BaseValue = _accumulated;
        DynamicVars["EnergyGain"].BaseValue = 2m;
        DynamicVars["CardsGain"].BaseValue = 2m;
        InvokeDisplayAmountChanged();
    }

    public static async Task OnGained(Player player, decimal amount)
    {
        if (amount <= 0)
        {
            return;
        }

        var powers = player.Creature.Powers.OfType<LeyLineCommunionPower>().ToList();
        if (powers.Count == 0)
        {
            return;
        }

        foreach (var power in powers)
        {
            if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            {
                break;
            }

            power._accumulated += (int)amount;
            power.SyncAccumulatedDisplay();

            while (power._accumulated >= LeyLineCommunion.Threshold)
            {
                if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
                {
                    break;
                }

                power._accumulated -= LeyLineCommunion.Threshold;
                power.SyncAccumulatedDisplay();
                power.Flash();
                await PlayerCmd.GainEnergy(2, player);
                await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 2m, player);
            }
        }
    }
}
