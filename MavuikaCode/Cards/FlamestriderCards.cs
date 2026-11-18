using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>鎶婅嫢骞插紶鐕冪礌濉炶繘鎶界墝鍫嗐€?/summary>
public static class PhlogistonFactory
{
    public static async Task Push(PlayerChoiceContext ctx, Player owner, int count, bool upgraded, bool topOfDeck)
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

        for (var i = 0; i < count; i++)
        {
            var card = combat.CreateCard(ModelDb.Card<Phlogiston>(), owner);
            if (upgraded)
            {
                card.UpgradeInternal();
            }

            var result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, owner, position);
            CardCmd.PreviewCardPileAdd(result, 0.9f);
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

        await PhlogistonFactory.Push(choiceContext, Owner, 1, IsUpgraded, topOfDeck: true);
    }
}

/// <summary>瀹佸畞锛屼慨淇細姣忓洖鍚堝紑濮嬪線鎶界墝鍫嗗鐕冪礌銆?/summary>
public class NingningXiuxiu() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NingningXiuxiuPower>(
            choiceContext, Owner.Creature, 2m, Owner.Creature, this);
    }
}

/// <summary>瀹佸畞锛屼慨淇殑鑳藉姏鏈綋锛氬洖鍚堝紑濮嬪 Amount 寮犵噧绱犮€?/summary>
public class NingningXiuxiuPower : Powers.MavuikaPower
{
    public override MegaCrit.Sts2.Core.Entities.Powers.PowerType Type =>
        MegaCrit.Sts2.Core.Entities.Powers.PowerType.Buff;

    public override MegaCrit.Sts2.Core.Entities.Powers.PowerStackType StackType =>
        MegaCrit.Sts2.Core.Entities.Powers.PowerStackType.Single;

    public override async Task AfterSideTurnStart(
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IReadOnlyList<MegaCrit.Sts2.Core.Entities.Creatures.Creature> participants,
        MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        Flash();
        await PhlogistonFactory.Push(
            new ThrowingPlayerChoiceContext(), player, (int)Amount, upgraded: false, topOfDeck: false);
    }
}

/// <summary>鐕冪礌鍑濈粌涓庣噧绱犵殑姹犲寲杈呭姪鐣欏湪杩欓噷锛岄伩鍏嶅惊鐜紩鐢ㄣ€?/summary>
public static class PhlogistonIds
{
    public const string ConsoleId = "PHLOGISTON";
}
