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

/// <summary>燔天：每迸发 5 点夜魂就多打一次（最多迸发 3 次），不足 5 点不烧。</summary>
public class BurningSky() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    public const int ChunkSize = 5;
    public const int MaxBursts = 3;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Move),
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

/// <summary>燃尽：迸发所有夜魂，每点加伤（不设迸发上限）。</summary>
public class BurnOut() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(20m, ValueProp.Move),
        new DynamicVar("PerNightsoul", 1m),
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                var baseDmg = ctx.GetCardBaseValueOrDefault("Damage");
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return baseDmg;
                }

                return baseDmg + Nightsoul.Get(ctx.Player) * ctx.GetCardBaseValueOrDefault("PerNightsoul");
            },
            baseValue: 20m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8m);
        DynamicVars["LiveDamage"].UpgradeValueBy(8m);
    }

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var spent = await Burst.PayAll(Owner, this);
        var amount = DynamicVars.Damage.BaseValue + spent * DynamicVars["PerNightsoul"].BaseValue;

        var command = await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        var killed = command.Results
            .SelectMany(results => results)
            .Any(result => result.WasTargetKilled);

        if (killed && spent > 0)
        {
            await Nightsoul.Gain(Owner, spent, this);
        }
    }
}

/// <summary>驰轮车冲刺：每消耗过一张燃素就加伤（走官方 ModifyDamageAdditive，实时同步附魔/力量/易伤/拖拽目标）。</summary>
public class FlamestriderCharge() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    public const int PerCardBase = 4;
    public const int PerCardUpgraded = 6;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(24m, ValueProp.Move),
        new DynamicVar("PerCard", PerCardBase)
    ];

    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);

    private static int CountPhlogiston(Player player) =>
        PileType.Exhaust.GetPile(player).Cards.Count(card => card is Phlogiston);

    public override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != this || !props.IsPoweredAttack() || Owner is null)
        {
            return 0m;
        }

        return CountPhlogiston(Owner) * DynamicVars["PerCard"].BaseValue;
    }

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

/// <summary>过载：把抽牌堆里的燃素全部打出去。</summary>
public class Overload() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.RandomEnemy)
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

        var target = CombatState!.HittableEnemies.FirstOrDefault() ?? CombatState.Enemies.FirstOrDefault();
        if (target is null)
        {
            return;
        }

        foreach (var card in phlogistons)
        {
            await CardCmd.AutoPlay(choiceContext, card, target, AutoPlayType.Default, skipXCapture: false);
        }

        await PhlogistonFactory.Push(choiceContext, Owner, 1, IsUpgraded, topOfDeck: false);
    }
}

/// <summary>加速：本回合打出燃素时额外给能量。</summary>
public class Accelerate() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new DynamicVar("NightsoulBonus", 3m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
        DynamicVars["NightsoulBonus"].UpgradeValueBy(2m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PowerCmd.Apply<AcceleratePower>(
            choiceContext, Owner.Creature, DynamicVars["NightsoulBonus"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>加速的临时能力：本回合打出燃素时给 1 能量，回合结束消失。</summary>
public class AcceleratePower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not Phlogiston || Owner.Player is not { } player || cardPlay.Card.Owner != player)
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(1, player);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
