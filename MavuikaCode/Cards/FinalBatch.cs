using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>古名解放：放一张燃素入手，本回合每打一张驰轮车牌获得临时力量。</summary>
public class AncientNameRelease() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded), HoverTipFactory.FromPower<StrengthPower>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthPerCard", 2m)];

    protected override void OnUpgrade() => DynamicVars["StrengthPerCard"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PhlogistonFactory.PushToHand(choiceContext, Owner, 1, IsUpgraded);

        if (Owner.Creature.GetPower<AncientNameReleasePower>() is { } existing && existing.Amount > 0)
        {
            await existing.GrantForFlamestriderAsync(choiceContext, Owner.Creature, this);
        }

        var power = await PowerCmd.Apply<AncientNameReleasePower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthPerCard"].BaseValue, Owner.Creature, this);

        power?.IgnoreSelfOnce(this);
    }
}

/// <summary>古名解放的临时能力：每次打驰轮车牌给临时力量，回合结束消失。</summary>
public class AncientNameReleasePower : Powers.MavuikaPower
{
    private HashSet<CardModel> _ignoredCards = new();

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _ignoredCards = new HashSet<CardModel>();
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>避免古名解放打出当次在 AfterCardPlayed 中重复触发自己刚刚挂上的层数。</summary>
    public void IgnoreSelfOnce(CardModel card) => _ignoredCards.Add(card);

    /// <summary>授予与当前层数等量的临时力量并闪烁能力图标。</summary>
    public async Task GrantForFlamestriderAsync(
        PlayerChoiceContext choiceContext, Creature target, CardModel? cardSource = null)
    {
        Flash();
        await ObsidianMightPower.Grant(choiceContext, target, Amount, target, cardSource);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_ignoredCards.Remove(cardPlay.Card))
        {
            return;
        }

        if (!cardPlay.Card.Keywords.Contains(MavuikaKeywords.Flamestrider))
        {
            return;
        }

        if (Owner.Player is not { } player || cardPlay.Card.Owner != player)
        {
            return;
        }

        await GrantForFlamestriderAsync(choiceContext, player.Creature);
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

/// <summary>争斗之焰：本回合既进入又退出过夜魂加持时使目标晕厥，消耗。</summary>
public class StrifeFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite),
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasEnteredAndExitedBlessedThisTurn(Owner, CombatState);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (CombatTracker.HasEnteredAndExitedBlessedThisTurn(Owner, CombatState)
            && cardPlay.Target.Monster is not null
            && !cardPlay.Target.IsDead)
        {
            await CreatureCmd.Stun(cardPlay.Target);
        }
    }
}

/// <summary>余烬求生：虚无；自伤换格挡，打完回到手中并在本回合内失去虚无。</summary>
public class EmberSurvival() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self), ITurnEtherealCard
{
    private bool _etherealSuppressedThisTurn;

    public override bool GainsBlock => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6m, ValueProp.Move),
        new HpLossVar(3m)
    ];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);

    public void RestoreEtherealIfSuppressed()
    {
        if (!_etherealSuppressedThisTurn)
        {
            return;
        }

        _etherealSuppressedThisTurn = false;
        if (!Keywords.Contains(CardKeyword.Ethereal))
        {
            AddKeyword(CardKeyword.Ethereal);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await CardPileCmd.Add(this, PileType.Hand);
            if (Keywords.Contains(CardKeyword.Ethereal))
            {
                CardCmd.RemoveKeyword(this, CardKeyword.Ethereal);
                _etherealSuppressedThisTurn = true;
            }
        }
    }
}

/// <summary>黑曜鼓动：本回合失去过生命才能生效。</summary>
public class ObsidianPulse() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new BlockVar(12m, ValueProp.Move)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars.Block.UpgradeValueBy(3m);
    }

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasLostHpThisTurn(Owner, CombatState);

    protected override bool IsPlayable =>
        CombatTracker.HasLostHpThisTurn(Owner, CombatState);

    public override bool ShouldPlay(CardModel card, AutoPlayType _) =>
        card != this || IsPlayable;

    public override LocString? GetCustomUnplayableDialogue() =>
        IsPlayable ? null : new LocString("cards", "MAVUIKA-OBSIDIAN_PULSE.unplayableDialogue");

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!CombatTracker.HasLostHpThisTurn(Owner, CombatState))
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }
}
