using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>炎花献礼（多人专用）：罕见，给所有玩家的抽牌堆洗入燃素。</summary>
public class BlossomOffering() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(false)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Count", 3m)];

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var count = DynamicVars["Count"].IntValue;

        foreach (var player in combat.Players.Where(p => p.Creature.IsAlive))
        {
            await PhlogistonFactory.Push(
                choiceContext, player, count, upgraded: false, topOfDeck: false, creator: Owner);
        }
    }
}

/// <summary>焚曜之环（多人专用）：指定一名队友，本回合该队友每打出一张攻击牌，对所有敌人造成伤害并获得 5 点夜魂。</summary>
public class RingOfSearingRadiance() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NightsoulHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("RingDamage", 8m)];

    protected override void OnUpgrade() => DynamicVars["RingDamage"].UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target
            ?? CombatState?.Players.FirstOrDefault(p => p != Owner && p.Creature.IsAlive)?.Creature;
        if (target is null || target.IsDead)
        {
            return;
        }

        await PowerCmd.Apply<RingOfSearingRadiancePower>(
            choiceContext, target, DynamicVars["RingDamage"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>焚曜之环的协同印记（挂在队友身上，每张独立实例化，避免双玛薇卡互吞归属或一回合贴两张漏给夜魂）。</summary>
public class RingOfSearingRadiancePower : Powers.MavuikaPower
{
    public const int NightsoulPerAttack = 5;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        if (cardPlay.Card.Type != CardType.Attack || Owner.Player is not { } ally || cardPlay.Card.Owner != ally)
        {
            return;
        }

        if (Applier is not { IsAlive: true, Player: { } mavuika } || Owner.CombatState is not { } combat)
        {
            return;
        }

        var targets = combat.HittableEnemies;
        Flash();
        if (targets.Count > 0)
        {
            await CreatureCmd.Damage(
                choiceContext, targets, Amount, ValueProp.Unpowered | ValueProp.Move, mavuika.Creature);
        }

        if (!CombatManager.Instance.IsOverOrEnding && mavuika.Creature.IsAlive)
        {
            await Nightsoul.Gain(mavuika, NightsoulPerAttack, this);
        }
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

/// <summary>夜魂传递（多人专用）：给予一名队友格挡，迸发 10 点夜魂使其获得 1 点能量并抽 2 张牌。</summary>
public class NightsoulTransmission() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    public const int BurstCost = 10;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
        EnergyHoverTip
    ];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(10m, ValueProp.Move),
        new EnergyVar(1),
        new CardsVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target
            ?? CombatState?.Players.FirstOrDefault(p => p != Owner && p.Creature.IsAlive)?.Creature;
        if (target is null || target.IsDead)
        {
            return;
        }

        await CreatureCmd.GainBlock(target, DynamicVars.Block, cardPlay);

        if (target.IsDead || !Burst.CanPay(Owner, BurstCost))
        {
            return;
        }

        await Burst.Pay(Owner, BurstCost, this);

        if (target.IsAlive && target.Player is { } ally)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, ally);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, ally);
        }
    }
}

/// <summary>燃火同征（多人专用）：迸发全部夜魂，每 5 点给所有其他队友临时力量与格挡；消耗至少 20 点再各给 1 点能量。</summary>
public class BlazingMarch() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllAllies)
{
    public const int EnergyThreshold = 20;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
        HoverTipFactory.FromPower<StrengthPower>(),
        EnergyHoverTip
    ];

    protected override bool IsPlayable =>
        CombatState is null || CombatState.Players.Any(p => p != Owner && p.Creature.IsAlive);

    public override bool ShouldPlay(CardModel card, AutoPlayType _) =>
        card != this || IsPlayable;

    public override LocString? GetCustomUnplayableDialogue() =>
        IsPlayable ? null : new LocString("combat_messages", "NO_LIVING_ALLIES");

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= 5;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("StrengthPer", 2m),
        new DynamicVar("BlockPer", 3m),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["StrengthPer"].UpgradeValueBy(1m);
        DynamicVars["BlockPer"].UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var livingMates = combat.Players.Where(p => p != Owner && p.Creature.IsAlive).ToList();
        if (livingMates.Count == 0)
        {
            return;
        }

        var spent = await Burst.PayAll(Owner, this);
        var chunks = spent / 5;
        if (chunks <= 0)
        {
            return;
        }

        var strengthGain = chunks * DynamicVars["StrengthPer"].BaseValue;
        var blockGain = chunks * DynamicVars["BlockPer"].BaseValue;
        var giveEnergy = spent >= EnergyThreshold;

        foreach (var mate in livingMates)
        {
            if (mate.Creature.IsDead)
            {
                continue;
            }

            await ObsidianMightPower.Grant(
                choiceContext, mate.Creature, strengthGain, Owner.Creature, this);
            await CreatureCmd.GainBlock(
                mate.Creature, blockGain, ValueProp.Unpowered | ValueProp.Move, null);

            if (giveEnergy)
            {
                await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, mate);
            }
        }
    }
}

/// <summary>领袖的觉悟（多人专用）：3 费稀有能力（升级后 2 费），处于夜魂加持时其他队友攻击伤害提高 30%（可叠加），其他队友打攻击牌时往玛薇卡牌库洗入 1 张燃素。</summary>
public class LeaderAwakening() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed),
        HoverTipFactory.FromCard<Phlogiston>(false)
    ];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<LeaderAwakeningPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>领袖的觉悟的能力本体。</summary>
public class LeaderAwakeningPower : Powers.MavuikaPower
{
    public const decimal DamageBonusPerStack = 0.3m;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer is null || dealer == Owner || !dealer.IsPlayer || !props.IsPoweredAttack())
        {
            return 1m;
        }

        if (Owner.Player is not { } me || !Nightsoul.IsBlessed(me))
        {
            return 1m;
        }

        return 1m + DamageBonusPerStack * Amount;
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        RefreshLocalAllyHandPreview(Owner.CombatState, Owner.Player);
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power == this)
        {
            RefreshLocalAllyHandPreview(Owner.CombatState, Owner.Player);
        }

        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        RefreshLocalAllyHandPreview(oldOwner.CombatState, oldOwner.Player);
        return Task.CompletedTask;
    }

    private static void RefreshLocalAllyHandPreview(ICombatState? combatState, Player? powerOwner)
    {
        if (combatState is null)
        {
            return;
        }

        if (LocalContext.GetMe(combatState) is { } localPlayer && localPlayer != powerOwner)
        {
            NightsoulDamageHandler.RefreshHandPreviews(localPlayer);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding || Owner.IsDead)
        {
            return;
        }

        if (cardPlay.Card.Type != CardType.Attack || Owner.Player is not { } me)
        {
            return;
        }

        if (cardPlay.Card.Owner is not { } actor || actor == me)
        {
            return;
        }

        Flash();
        await PhlogistonFactory.Push(
            choiceContext, me, (int)Amount, upgraded: false, topOfDeck: false, creator: me);
    }
}
