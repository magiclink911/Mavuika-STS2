using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 鍦ｇ伀绔炴妧锛氭墦绌挎牸鎸＄殑瑙掕壊鍦ㄥ洖鍚堢粨鏉熸椂鑾峰緱鍔涢噺锛堟晫浜轰篃绠楋級銆?/// </summary>
public class SacredFlameArena() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int StrengthGain = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        IsUpgraded ? [CardKeyword.Innate] : [];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SacredFlameArenaPower>(
            choiceContext,
            Owner.Creature,
            StrengthGain,
            Owner.Creature,
            this);
    }
}
