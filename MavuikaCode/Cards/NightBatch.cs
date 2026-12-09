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
using MegaCrit.Sts2.Core.Models.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>破夜的焰光：1(0) 费稀有技能（消耗），给予所有敌人 3 层易伤。</summary>
public class NightbreakFlame() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<VulnerablePower>(3m)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = DynamicVars.Vulnerable.BaseValue;
        foreach (var enemy in CombatState!.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, amount, Owner.Creature, this);
        }
    }
}

/// <summary>基扬戈兹：回合开始抽一张，再从任意牌堆烧掉一张状态牌换能量。</summary>
public class Kiongozi() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<KiongoziPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>基扬戈兹的本体。</summary>
public class KiongoziPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        var count = Math.Max(1, (int)Amount);
        await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), count, player);

        var flashed = false;
        for (var i = 0; i < count; i++)
        {
            var statuses = PileType.Hand.GetPile(player).Cards
                .Concat(PileType.Draw.GetPile(player).Cards)
                .Concat(PileType.Discard.GetPile(player).Cards)
                .Where(c => c.Type == CardType.Status)
                .ToList();

            if (statuses.Count == 0)
            {
                break;
            }

            var target = player.RunState.Rng.CombatCardSelection.NextItem(statuses);
            if (target is null)
            {
                break;
            }
            if (!flashed)
            {
                Flash();
                flashed = true;
            }

            await CardCmd.Exhaust(new ThrowingPlayerChoiceContext(), target);
            await PlayerCmd.GainEnergy(1, player);
        }
    }
}

/// <summary>龙族之心：每回合前几张驰轮车牌会被 0 费复制（自身不带驰轮车词条，避免自我复制）。</summary>
public class Dragonheart() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Times", 1m)];

    protected override void OnUpgrade() => DynamicVars["Times"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DragonheartPower>(
            choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>龙族之心的本体。</summary>
public class DragonheartPower : Powers.MavuikaPower
{
    private int _usedThisTurn;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _usedThisTurn = 0;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            _usedThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is Dragonheart || _usedThisTurn >= (int)Amount)
        {
            return;
        }

        if (!cardPlay.Card.Keywords.Contains(MavuikaKeywords.Flamestrider))
        {
            return;
        }

        var combat = Owner.CombatState;
        if (combat is null || Owner.Player is not { } player || cardPlay.Card.Owner != player)
        {
            return;
        }

        _usedThisTurn++;
        Flash();

        var copy = combat.CreateCard(ModelDb.GetById<CardModel>(cardPlay.Card.Id), player);
        if (cardPlay.Card.IsUpgraded)
        {
            copy.UpgradeInternal();
        }

        copy.EnergyCost.SetThisTurnOrUntilPlayed(0);
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
    }
}
