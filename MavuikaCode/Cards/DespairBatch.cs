using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>还魂诗：本场第一次致死时改为回复三分之一生命。</summary>
public class ResurrectionPoem() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ResurrectionPoemPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>还魂诗的本体：拦下一次致死。</summary>
public class ResurrectionPoemPower : Powers.MavuikaPower
{
    private bool _used;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldDie(Creature creature)
    {
        if (_used || creature != Owner)
        {
            return false;
        }

        _used = true;
        var heal = Math.Ceiling(Owner.MaxHp / 3m);
        _ = CreatureCmd.Heal(Owner, heal);
        Flash();
        return true;
    }
}

/// <summary>击碎绝望：换一个额外回合，代价是下回合结束时的死亡。</summary>
public class ShatterDespair() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    /// <summary>不让随机效果把它打出来。</summary>
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.IsAutoPlay)
        {
            return;
        }

        await PowerCmd.Apply<ShatterDespairPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>击碎绝望的本体：给一个额外回合，额外回合开始时抽牌至手牌上限，结束时若敌人还活着就把玩家处死。</summary>
public class ShatterDespairPower : Powers.MavuikaPower
{
    private bool _granted;
    private bool _needFillHand;
    private bool _doomed;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldTakeExtraTurn(Player player)
    {
        if (_granted || player != Owner.Player)
        {
            return false;
        }

        _granted = true;
        _needFillHand = true;
        _doomed = true;
        Flash();
        return true;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!_needFillHand || player != Owner.Player)
        {
            return;
        }

        _needFillHand = false;
        var hand = PileType.Hand.GetPile(player).Cards.Count;
        var missing = Math.Max(0, CardPile.MaxCardsInHand - hand);
        if (missing > 0)
        {
            Flash();
            await CardPileCmd.Draw(choiceContext, missing, player);
        }
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!_doomed || side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        // 额外回合里把敌人打光了，就不死了。
        if (!combatState.Enemies.Any(e => !e.IsDead))
        {
            _doomed = false;
            await PowerCmd.Remove(this);
            return;
        }

        _doomed = false;
        await PowerCmd.Remove(this);
        await CreatureCmd.Kill(Owner, force: true);
    }
}
