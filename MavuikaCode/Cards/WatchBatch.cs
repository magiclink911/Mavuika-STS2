using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>夜巡者：每次获得或消耗夜魂时获得格挡。</summary>
public class NightWarden() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("BlockGain", 2m)];

    protected override void OnUpgrade() => DynamicVars["BlockGain"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NightWardenPower>(
            choiceContext, Owner.Creature, DynamicVars["BlockGain"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>夜巡者的能力本体：由 Nightsoul.Gain 与 Burst.Pay 统一回调。</summary>
public class NightWardenPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>夜魂一有进出就给的格挡。</summary>
    public static async Task OnNightsoulTouched(Player player)
    {
        if (player.Creature.GetPower<NightWardenPower>() is not { } power)
        {
            return;
        }

        if (power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await CreatureCmd.GainBlock(player.Creature, power.Amount, ValueProp.Move, null);
    }
}

/// <summary>熔火：每消耗 10 点夜魂获得力量。</summary>
public class MoltenFlame() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthGain", 1m)];

    protected override void OnUpgrade() => DynamicVars["StrengthGain"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.GetPower<MoltenFlamePower>() is not null)
        {
            return;
        }

        await PowerCmd.Apply<MoltenFlamePower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>熔火的能力本体：累计消耗，每满 10 点给一次力量。</summary>
public class MoltenFlamePower : Powers.MavuikaPower
{
    public const int Threshold = 10;

    private int _accumulated;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>图标上显示累计的夜魂消耗进度。</summary>
    public override int DisplayAmount => _accumulated;

    public static async Task OnNightsoulSpent(Player player, int spent)
    {
        if (spent <= 0 || player.Creature.GetPower<MoltenFlamePower>() is not { } power)
        {
            return;
        }

        power._accumulated += spent;

        while (power._accumulated >= Threshold)
        {
            power._accumulated -= Threshold;
            power.Flash();
            await PowerCmd.Apply<StrengthPower>(
                new ThrowingPlayerChoiceContext(), player.Creature, power.Amount, player.Creature, null);
        }
    }
}

/// <summary>火墙：获得格挡，下回合开始抽牌。</summary>
public class FireWall() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedBonus = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7m, ValueProp.Move),
        new CardsVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var block = DynamicVars.Block.BaseValue
                    + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, cardPlay);

        await PowerCmd.Apply<FireWallDrawPower>(
            choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }
}

/// <summary>火墙的延时抽牌：下个己方回合开始抽牌然后消失。</summary>
public class FireWallDrawPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        Flash();
        await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), Amount, player);
        await PowerCmd.Remove(this);
    }
}
