using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>落日：伤害等于本场战斗累计获得的夜魂值。</summary>
public class SunsFall() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const decimal BlessedRatio = 0.2m;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var total = NightsoulLedgerPower.TotalOf(Owner.Creature);
        var amount = Nightsoul.IsBlessed(Owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>记录本场战斗累计获得的夜魂值。</summary>
public class NightsoulLedgerPower : Powers.MavuikaPower
{
    public int Total { get; private set; }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public static int TotalOf(Creature creature)
    {
        var power = creature.GetPower<NightsoulLedgerPower>();
        return power?.Total ?? 0;
    }

    public static void Record(Player player, decimal amount)
    {
        if (amount <= 0)
        {
            return;
        }

        if (player.Creature.GetPower<NightsoulLedgerPower>() is { } power)
        {
            power.Total += (int)amount;
        }
    }
}

/// <summary>燃素洪流：抽牌给能量，迸发够就整段再来一次。</summary>
public class PhlogistonSurge() : MavuikaCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    public const int BurstCost = 20;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await RunOnce(choiceContext);

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
        }
        else
        {
            return;
        }
        {
            await RunOnce(choiceContext);
        }
    }

    private async Task RunOnce(PlayerChoiceContext choiceContext)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PlayerCmd.GainEnergy(2, Owner);
    }
}

/// <summary>狂飙：本回合每打过一张驰轮车牌，就多打一次。</summary>
public class FullThrottle() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override bool ShouldGlowGoldInternal =>
        Owner.Creature.GetPower<FlamestriderRidingPower>() is { Count: > 0 };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = Owner.Creature.GetPower<FlamestriderRidingPower>()?.Count ?? 0;
        var hits = 1 + played;

        for (var i = 0; i < hits; i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }
}

/// <summary>谁要阻拦！：引爆抽牌堆和手里所有燃素，每张打一次全体。</summary>
public class WhoDaresStop() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public const int BlessedBonus = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var phlogistons = PileType.Draw.GetPile(Owner).Cards
            .Concat(PileType.Hand.GetPile(Owner).Cards)
            .Where(c => c is Phlogiston)
            .ToList();

        var per = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0);
        var total = per * phlogistons.Count;

        foreach (var card in phlogistons)
        {
            await CardCmd.Exhaust(choiceContext, card);
        }

        if (total <= 0)
        {
            return;
        }

        await DamageCmd.Attack(total)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>无尽赛道：每次洗牌往抽牌堆塞燃素。</summary>
public class EndlessTrack() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Count", 3m)];

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EndlessTrackPower>(
            choiceContext, Owner.Creature, DynamicVars["Count"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>无尽赛道的本体。</summary>
public class EndlessTrackPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterShuffle(PlayerChoiceContext choiceContext, Player player)
    {
        if (Owner.Player is not { } owner || player != owner)
        {
            return;
        }

        Flash();
        await PhlogistonFactory.Push(
            choiceContext, owner, (int)Amount, false, topOfDeck: false);
    }
}

/// <summary>沟通地脉：每累计获得 40 夜魂，给能量并抽牌。</summary>
public class LeyLineCommunion() : MavuikaCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int Threshold = 30;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.GetPower<LeyLineCommunionPower>() is not null)
        {
            return;
        }

        await PowerCmd.Apply<LeyLineCommunionPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>沟通地脉的本体：自己记账，满 40 触发。</summary>
public class LeyLineCommunionPower : Powers.MavuikaPower
{
    private int _accumulated;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>图标上显示累计获得的夜魂。</summary>
    public override int DisplayAmount => _accumulated;

    public static async Task OnGained(Player player, decimal amount)
    {
        if (amount <= 0 || player.Creature.GetPower<LeyLineCommunionPower>() is not { } power)
        {
            return;
        }

        power._accumulated += (int)amount;

        while (power._accumulated >= LeyLineCommunion.Threshold)
        {
            power._accumulated -= LeyLineCommunion.Threshold;
            power.Flash();
            await PlayerCmd.GainEnergy(2, player);
            await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 2m, player);
        }
    }
}
