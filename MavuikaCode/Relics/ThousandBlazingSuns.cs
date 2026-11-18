using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Mavuika.MavuikaCode.Cards;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 焚耀千阳：战斗开始时将 1 张燃素洗入抽牌堆；每回合可使用燃素的上限改为 18 张。
/// </summary>
public class ThousandBlazingSuns : MavuikaRelic
{
    public const int PhlogistonTurnLimit = 18;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new IntVar("Limit", PhlogistonTurnLimit)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        HoverTipFactory.FromCardWithCardHoverTips<Phlogiston>();

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || Owner.PlayerCombatState is null || Owner.PlayerCombatState.TurnNumber != 1)
        {
            return;
        }

        Flash();
        for (var i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            var card = combatState.CreateCard(ModelDb.Card<Phlogiston>(), Owner);
            CardCmd.PreviewCardPileAdd(
                await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, Owner, CardPilePosition.Random));
        }
    }
}
