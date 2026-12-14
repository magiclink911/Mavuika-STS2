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

/// <summary>燔天：迸发最多 20 点夜魂，每消耗 5 点多打一次（最多额外攻击 4 次）。</summary>
public class BurningSky() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    public const int ChunkSize = 5;
    public const int MaxBursts = 4;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        ModCardVars.Computed(
            "CalculatedHits",
            static ctx =>
            {
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return 1m;
                }

                return 1 + Math.Min(Nightsoul.Get(ctx.Player) / ChunkSize, MaxBursts);
            },
            baseValue: 1m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= ChunkSize;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var chunks = Math.Min(Nightsoul.Get(Owner) / ChunkSize, MaxBursts);

        if (chunks > 0)
        {
            await Burst.Pay(Owner, chunks * ChunkSize, this);
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(1 + chunks)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>燃尽：3 费罕见攻击，造成 20(26) 点伤害；本场战斗中每失去一次生命，这张牌的费用 -1。</summary>
public class BurnOut() : MavuikaCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(20m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>驰轮车冲刺：本回合每打出一张燃素就加伤 6(8)（使用原生 CalculatedDamageVar，保证腐化等附魔对基础与加成同步生效）。</summary>
public class FlamestriderCharge() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    public const int PerCardBase = 6;
    public const int PerCardUpgraded = 8;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(16m),
        new ExtraDamageVar(PerCardBase),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => card.Owner is null ? 0m : CombatTracker.PhlogistonPlayedThisTurn(card.Owner, card.CombatState))
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(4m);
        DynamicVars.ExtraDamage.UpgradeValueBy(PerCardUpgraded - PerCardBase);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>过载：把抽牌堆里的燃素全部打出去。</summary>
public class Overload() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var phlogistons = PileType.Draw.GetPile(Owner).Cards
            .Where(card => card is Phlogiston)
            .ToList();

        foreach (var card in phlogistons)
        {
            await CardCmd.AutoPlay(choiceContext, card, target: null, AutoPlayType.Default, skipXCapture: false);
        }

        await PhlogistonFactory.Push(choiceContext, Owner, 1, IsUpgraded, topOfDeck: false);
    }
}

/// <summary>加速：抽牌（自身带驰轮车词条）。</summary>
public class Accelerate() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(3)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}
