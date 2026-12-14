using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>夜主的授记：夜魂上限 +40，获取量翻倍，拥有夜魂时不足也可迸发到 0。</summary>
public class NightLordsEdict() : MavuikaCard(1, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    public const int BonusMax = 40;
    public const decimal GainMultiplier = 2m;
    public const int ImmediateGain = 5;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NightLordsEdictPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        await Nightsoul.Gain(Owner, ImmediateGain, this);
    }
}

/// <summary>夜主的授记的能力本体：改夜魂上限与获取量。</summary>
public class NightLordsEdictPower : Powers.MavuikaPower, ISecondaryResourceHookListener
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public decimal ModifyMaxSecondaryResource(SecondaryResourceMaxContext context, decimal amount)
    {
        if (context.Definition.Id != MainFile.Nightsoul.Id)
        {
            return amount;
        }

        return amount + NightLordsEdict.BonusMax;
    }

    public decimal ModifySecondaryResourceGain(SecondaryResourceContext context, decimal amount)
    {
        if (context.Definition.Id != MainFile.Nightsoul.Id)
        {
            return amount;
        }

        return Math.Floor(amount * NightLordsEdict.GainMultiplier);
    }
}
