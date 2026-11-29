using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>炽热清算：2 费稀有攻击（消耗），造成等同于本局游戏累计失去生命值一半的伤害（向下取整）；升级费用 -1。</summary>
public class BlazingReckoning() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    public static int TotalHpLostInRun(Player? player)
    {
        var history = player?.RunState?.MapPointHistory;
        if (history is null)
        {
            return 0;
        }

        var netId = player!.NetId;
        var total = 0;
        foreach (var act in history)
        {
            foreach (var mapPoint in act)
            {
                foreach (var stat in mapPoint.PlayerStats)
                {
                    if (stat.PlayerId == netId)
                    {
                        total += stat.DamageTaken;
                    }
                }
            }
        }

        return total;
    }

    public static decimal BaseDamageFor(Player? player) =>
        Math.Floor(TotalHpLostInRun(player) / 2m);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx => BaseDamageFor(ctx.Player),
            baseValue: 0m),
        ModCardVars.Computed(
            "HasRun",
            static ctx => ctx.Player?.RunState is not null ? 1m : 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = BaseDamageFor(Owner);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
