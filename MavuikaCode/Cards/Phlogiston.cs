using System.Linq;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 燃素：被塞进牌库的衍生物，是驰轮车流的燃料。
/// 每回合默认最多完整触发 9 次（持有遗物「焚耀千阳」时为 18 次）；
/// 达到上限后角色会说出耗竭台词，本回合后续再使用时仅获得夜魂值，不再抽牌与回复生命。
/// </summary>
[Pool(typeof(TokenCardPool))]
public class Phlogiston() : MavuikaCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public const int DefaultTurnLimit = 9;

    public static int GetTurnLimit(Player? player) =>
        player?.Relics.OfType<Relics.ThousandBlazingSuns>().Any() == true
            ? Relics.ThousandBlazingSuns.PhlogistonTurnLimit
            : DefaultTurnLimit;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NightsoulGain", 3m),
        new CardsVar(1),
        new HealVar(1m),
        ModCardVars.Computed("UsedThisTurn", static ctx =>
            ctx.IsCardInCombat ? CombatTracker.PhlogistonPlayedThisTurn(ctx.Player, ctx.CombatState) : 0m),
        ModCardVars.Computed("UseLimit", static ctx => GetTurnLimit(ctx.Player)),
        ModCardVars.Computed("IsExhausted", static ctx =>
            ctx.IsCardInCombat
            && CombatTracker.PhlogistonPlayedThisTurn(ctx.Player, ctx.CombatState) >= GetTurnLimit(ctx.Player)
                ? 1m
                : 0m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["NightsoulGain"].UpgradeValueBy(1m);
        DynamicVars.Heal.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var limit = GetTurnLimit(Owner);
        var usedBefore = CombatTracker.PhlogistonPlayedThisTurn(Owner, CombatState);

        await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);

        if (usedBefore < limit)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
            await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);

            if (usedBefore + 1 == limit)
            {
                TalkCmd.Play(
                    new LocString("cards", "MAVUIKA-PHLOGISTON.exhaustedDialogue"),
                    Owner.Creature,
                    VfxColor.Gold);
            }
        }
    }
}
