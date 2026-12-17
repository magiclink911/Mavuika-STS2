using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Mavuika.MavuikaCode.Powers;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>燃烧猛击：失去 2 点生命，造成 14(18) 点伤害，获得 10 点夜魂。</summary>
public class BurningStrike() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NightsoulHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(2m),
        new DamageVar(14m, ValueProp.Move),
        new DynamicVar("NightsoulGain", 10m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);
        }
    }
}

/// <summary>完全燃烧：零费过牌，代价是血。</summary>
public class CompleteCombustion() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new HpLossVar(3m),
        ModCardVars.Computed("BlessedCards", static ctx => ctx.GetCardBaseValueOrDefault("Cards") + 1m, baseValue: 3m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        var draw = DynamicVars.Cards.BaseValue + (Nightsoul.IsBlessed(Owner) ? 1m : 0m);
        await CardPileCmd.Draw(choiceContext, draw, Owner);
    }
}

/// <summary>留下伤口：失去生命换格挡。</summary>
public class Scarred() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(17m, ValueProp.Move),
        new HpLossVar(3m)
    ];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }
}

/// <summary>濒死燃烧：2 费稀有全敌攻击，失去 4 点生命，对所有敌人造成 3(4) 次 7 点伤害。</summary>
public class DeathbedBlaze() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(4m),
        new DamageVar(7m, ValueProp.Move),
        new DynamicVar("Hits", 3m)
    ];

    protected override void OnUpgrade() => DynamicVars["Hits"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars["Hits"].IntValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>焚身：0 费回合开始掉血换能量。</summary>
public class SelfImmolation() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(2m),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars.HpLoss.UpgradeValueBy(-1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<SelfImmolationPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.AddHpLoss(DynamicVars.HpLoss.IntValue);
    }
}

/// <summary>夜神契约：每当你失去生命，获得 10 点夜魂。</summary>
public class NightLordPact() : MavuikaCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NightLordPactPower>(
            choiceContext, Owner.Creature, 10m, Owner.Creature, this);
    }
}

/// <summary>焚身的能力本体。</summary>
public class SelfImmolationPower : MavuikaPower
{
    private int _totalHpLoss;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _totalHpLoss = 0;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLossTotal", 2m)];

    public void AddHpLoss(int hpLoss)
    {
        _totalHpLoss += hpLoss;
        DynamicVars["HpLossTotal"].BaseValue = _totalHpLoss;
    }

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        var stacks = Math.Max(1, (int)Amount);
        var hpLoss = _totalHpLoss > 0 ? _totalHpLoss : 2 * stacks;

        Flash();

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(), Owner, hpLoss,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, Owner);

        await PlayerCmd.GainEnergy(stacks, player);
    }
}

/// <summary>夜神契约的能力本体：每次失去生命，获得 Amount 点夜魂（默认 5 点）。</summary>
public class NightLordPactPower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0)
        {
            return;
        }

        if (Owner.Player is not { } player)
        {
            return;
        }

        Flash();
        await Nightsoul.Gain(player, (int)Amount, this);
    }
}
