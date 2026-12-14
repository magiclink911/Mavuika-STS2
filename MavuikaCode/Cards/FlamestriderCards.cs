using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>鎶婅嫢骞插紶鐕冪礌濉炶繘鎶界墝鍫嗐€?/summary>
public static class PhlogistonFactory
{
    public static async Task Push(
        PlayerChoiceContext ctx,
        Player owner,
        int count,
        bool upgraded,
        bool topOfDeck,
        Player? creator = null)
    {
        if (ctx is null || count <= 0)
        {
            return;
        }

        var combat = owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var position = topOfDeck ? CardPilePosition.Top : CardPilePosition.Random;
        var cards = new List<CardModel>(count);

        for (var i = 0; i < count; i++)
        {
            var card = combat.CreateCard(ModelDb.Card<Phlogiston>(), owner);
            if (upgraded)
            {
                card.UpgradeInternal();
            }

            cards.Add(card);
        }

        var results = await CardPileCmd.AddGeneratedCardsToCombat(
            cards, PileType.Draw, creator ?? owner, position);

        if (results.Count > 0 && LocalContext.IsMe(owner))
        {
            var style = results.Count <= 5
                ? CardPreviewStyle.HorizontalLayout
                : CardPreviewStyle.MessyLayout;
            CardCmd.PreviewCardPileAdd(results, 1.2f, style);
        }
    }

    /// <summary>造若干张燃素直接放进手牌。</summary>
    public static async Task PushToHand(PlayerChoiceContext ctx, Player owner, int count, bool upgraded)
    {
        var combat = owner.Creature.CombatState;
        if (combat is null || count <= 0)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var card = combat.CreateCard(ModelDb.Card<Phlogiston>(), owner);
            if (upgraded)
            {
                card.UpgradeInternal();
            }

            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
        }
    }

    /// <summary>造若干张燃素放进弃牌堆，并播放官方卡牌飞入弃牌堆的预览动画。</summary>
    public static async Task PushToDiscard(
        PlayerChoiceContext ctx,
        Player owner,
        int count,
        bool upgraded,
        Player? creator = null)
    {
        if (ctx is null || count <= 0)
        {
            return;
        }

        var combat = owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var cards = new List<CardModel>(count);
        for (var i = 0; i < count; i++)
        {
            var card = combat.CreateCard(ModelDb.Card<Phlogiston>(), owner);
            if (upgraded)
            {
                card.UpgradeInternal();
            }

            cards.Add(card);
        }

        var results = await CardPileCmd.AddGeneratedCardsToCombat(
            cards, PileType.Discard, creator ?? owner, CardPilePosition.Bottom);

        if (results.Count > 0 && LocalContext.IsMe(owner))
        {
            var style = results.Count <= 5
                ? CardPreviewStyle.HorizontalLayout
                : CardPreviewStyle.MessyLayout;
            CardCmd.PreviewCardPileAdd(results, 1.2f, style);
            await Cmd.Wait(0.5f);
        }
    }
}

/// <summary>寮曟搸杞伴福锛氬線鎶界墝鍫嗗鐕冪礌銆?/summary>
public class EngineRoar() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];
    public const int Count = 2;


    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PhlogistonFactory.Push(choiceContext, Owner, Count, IsUpgraded, topOfDeck: false);
    }
}

/// <summary>椹拌疆锛氭墦浜哄苟鎶婁竴寮犵噧绱犳斁鍒版娊鐗屽爢椤躲€?/summary>
public class FlamestriderRush() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await PhlogistonFactory.Push(choiceContext, Owner, 1, IsUpgraded, topOfDeck: true);
    }
}

/// <summary>宁宁，修修：2 费稀有驰轮车能力，回合开始将 1 张燃素（升级后燃素+）加入手牌。</summary>
public class NingningXiuxiu() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<NingningXiuxiuPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.AddBatch(1, IsUpgraded);
    }
}

/// <summary>宁宁，修修的能力本体：回合开始将对应数量的普通/升级燃素加入手牌。</summary>
public class NingningXiuxiuPower : Powers.MavuikaPower
{
    private int _normalCount;
    private int _upgradedCount;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _normalCount = 0;
        _upgradedCount = 0;
    }

    public override MegaCrit.Sts2.Core.Entities.Powers.PowerType Type =>
        MegaCrit.Sts2.Core.Entities.Powers.PowerType.Buff;

    public override MegaCrit.Sts2.Core.Entities.Powers.PowerStackType StackType =>
        MegaCrit.Sts2.Core.Entities.Powers.PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NormalCount", 0m),
        new DynamicVar("UpgradedCount", 0m),
        new DynamicVar("ShowNormalOnly", 1m),
        new DynamicVar("ShowUpgradedOnly", 0m),
        new DynamicVar("ShowMixed", 0m)
    ];

    public void AddBatch(int count, bool upgraded)
    {
        if (upgraded)
        {
            _upgradedCount += count;
        }
        else
        {
            _normalCount += count;
        }

        DynamicVars["NormalCount"].BaseValue = _normalCount;
        DynamicVars["UpgradedCount"].BaseValue = _upgradedCount;
        DynamicVars["ShowNormalOnly"].BaseValue = _upgradedCount == 0 ? 1m : 0m;
        DynamicVars["ShowUpgradedOnly"].BaseValue = _upgradedCount > 0 && _normalCount == 0 ? 1m : 0m;
        DynamicVars["ShowMixed"].BaseValue = _upgradedCount > 0 && _normalCount > 0 ? 1m : 0m;
    }

    public override async Task AfterSideTurnStart(
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IReadOnlyList<MegaCrit.Sts2.Core.Entities.Creatures.Creature> participants,
        MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (side != MegaCrit.Sts2.Core.Combat.CombatSide.Player
            || !participants.Contains(Owner)
            || Owner.Player is not { } player)
        {
            return;
        }

        Flash();
        if (_normalCount == 0 && _upgradedCount == 0)
        {
            await PhlogistonFactory.PushToHand(
                new ThrowingPlayerChoiceContext(), player, (int)Amount, upgraded: false);
            return;
        }

        if (_normalCount > 0)
        {
            await PhlogistonFactory.PushToHand(
                new ThrowingPlayerChoiceContext(), player, _normalCount, upgraded: false);
        }

        if (_upgradedCount > 0)
        {
            await PhlogistonFactory.PushToHand(
                new ThrowingPlayerChoiceContext(), player, _upgradedCount, upgraded: true);
        }
    }
}

/// <summary>鐕冪礌鍑濈粌涓庣噧绱犵殑姹犲寲杈呭姪鐣欏湪杩欓噷锛岄伩鍏嶅惊鐜紩鐢ㄣ€?/summary>
public static class PhlogistonIds
{
    public const string ConsoleId = "PHLOGISTON";
}
