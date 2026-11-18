using System.Linq;
using MegaCrit.Sts2.Core.CardSelection;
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

namespace Mavuika.MavuikaCode.Cards;

/// <summary>破夜的焰光：烧掉手里的非技能牌换燃素，夜魂加持时连技能牌也能烧。</summary>
public class NightbreakFlame() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Count", 3m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var blessed = Nightsoul.IsBlessed(Owner);
        var limit = DynamicVars["Count"].IntValue;

        var cards = cardPlay.IsAutoPlay
            ? PileType.Hand.GetPile(Owner).Cards
                .Where(c => blessed ? c != this : c.Type != CardType.Skill && c != this)
                .Take(limit)
                .ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Hand.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, limit),
                c => blessed ? c != this : c.Type != CardType.Skill && c != this)).ToList();
        if (cards.Count == 0)
        {
            return;
        }

        foreach (var card in cards)
        {
            await CardCmd.Exhaust(choiceContext, card);
        }

        await PhlogistonFactory.PushToHand(choiceContext, Owner, cards.Count, IsUpgraded);
    }
}

/// <summary>基扬戈兹：回合开始抽一张，再从任意牌堆烧掉一张状态牌换能量。</summary>
public class Kiongozi() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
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

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 1m, player);

        var statuses = PileType.Hand.GetPile(player).Cards
            .Concat(PileType.Draw.GetPile(player).Cards)
            .Concat(PileType.Discard.GetPile(player).Cards)
            .Where(c => c.Type == CardType.Status)
            .ToList();

        if (statuses.Count == 0)
        {
            return;
        }

        var target = statuses[Random.Shared.Next(statuses.Count)];
        Flash();
        await CardCmd.Exhaust(new ThrowingPlayerChoiceContext(), target);
        await PlayerCmd.GainEnergy(1, player);
    }
}

/// <summary>龙族之心：每回合前几张驰轮车牌会被 0 费复制。</summary>
public class Dragonheart() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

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

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            _usedThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_usedThisTurn >= (int)Amount)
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

        copy.EnergyCost.SetThisTurn(0);
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
    }
}

/// <summary>化灰成焰：回合开始可以免费打出弃牌堆里的一张攻击牌。</summary>
public class AshesToFlame() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<AshesToFlamePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>化灰成焰的本体。</summary>
public class AshesToFlamePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        var attacks = PileType.Discard.GetPile(player).Cards
            .Where(c => c.Type == CardType.Attack)
            .ToList();

        if (attacks.Count == 0)
        {
            return;
        }

        // 回合开始时不能弹选牌框（会抛 NotImplementedException 把整条钩子链打断），随机挑一张。
        var card = attacks[Random.Shared.Next(attacks.Count)];

        var target = card.TargetType == TargetType.AnyEnemy
            ? combatState.Enemies.FirstOrDefault(e => !e.IsDead)
            : Owner;

        await CardCmd.AutoPlay(new ThrowingPlayerChoiceContext(), card, target);
    }
}
