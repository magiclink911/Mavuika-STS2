using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>神名解放：这张牌本身不立刻生效，回合结束时对所有敌人结算一次伤害（吃力量）。</summary>
public class GodNameRelease() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedBonus = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11m, ValueProp.Move),
        ModCardVars.ComputedDamage(
            "BlessedDamage",
            static ctx => ctx.GetCardBaseValueOrDefault("Damage") + BlessedBonus,
            baseValue: 14m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["BlessedDamage"].UpgradeValueBy(4m);
    }

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = DynamicVars.Damage.BaseValue
                     + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        var power = await PowerCmd.Apply<GodNameReleasePower>(
            choiceContext, Owner.Creature, amount, Owner.Creature, this);

        if (power is not null)
        {
            power.SourceCard = this;
        }
    }
}

/// <summary>神名解放的延时报文本体：己方回合结束时引爆一次，然后自己消失。</summary>
public class GodNameReleasePower : Powers.MavuikaPower
{
    public CardModel? SourceCard;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        Flash();

        if (SourceCard is not null)
        {
            await DamageCmd.Attack(Amount)
                .FromCard(SourceCard, null)
                .TargetingAllOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
        else
        {
            await DamageCmd.Attack(Amount)
                .FromMonster(Owner.Monster!)
                .TargetingAllOpponents(combatState)
                .Execute(choiceContext);
        }

        await PowerCmd.Remove(this);
    }
}
