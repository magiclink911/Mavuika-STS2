using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>澶滀富鐨勬巿璁帮細澶滈瓊涓婇檺鎻愰珮鍒?120锛岃幏鍙栨晥鐜?+25%銆傚浐瀹氬崌绾у舰鎬侊紝娌℃湁鏈崌绾х増銆?/summary>
public class NightLordsEdict() : MavuikaCard(1, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    public const int BonusMax = 40;
    public const decimal GainMultiplier = 1.25m;
    public const int ImmediateGain = 5;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NightLordsEdictPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        await Nightsoul.Gain(Owner, ImmediateGain, this);
    }
}

/// <summary>澶滀富鐨勬巿璁扮殑鑳藉姏鏈綋锛氭敼澶滈瓊涓婇檺涓庤幏鍙栭噺銆?/summary>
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
