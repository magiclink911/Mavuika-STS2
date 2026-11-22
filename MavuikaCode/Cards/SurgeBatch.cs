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
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>落日：伤害等于本场战斗累计获得的夜魂值（通过 CombatTracker 官方次级资源监听记账）。</summary>
public class SunsFall() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const decimal BlessedRatio = 0.2m;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return 0m;
                }

                var total = CombatTracker.TotalNightsoulGained(ctx.Player, ctx.CombatState);
                return Nightsoul.IsBlessed(ctx.Player)
                    ? Math.Floor(total * (1m + BlessedRatio))
                    : total;
            },
            baseValue: 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var total = CombatTracker.TotalNightsoulGained(Owner, CombatState);
        var amount = Nightsoul.IsBlessed(Owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>燃素洪流：3 费抽牌给 3 能量，迸发 20 点夜魂整段再来一次。</summary>
public class PhlogistonSurge() : MavuikaCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    public const int BurstCost = 20;

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await RunOnce(choiceContext);

        if (!Burst.CanPay(Owner, BurstCost))
        {
            return;
        }

        await Burst.Pay(Owner, BurstCost, this);
        await RunOnce(choiceContext);
    }

    private async Task RunOnce(PlayerChoiceContext choiceContext)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PlayerCmd.GainEnergy(3, Owner);
    }
}

/// <summary>狂飙：对所有敌人造成伤害；本回合每打出过 1 张驰轮车牌，再造成 1 次伤害（查官方 CombatHistory）。</summary>
public class FullThrottle() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14m, ValueProp.Move),
        ModCardVars.Computed(
            "FlamestriderPlayed",
            static ctx => ctx.IsCardInCombat
                ? CombatTracker.FlamestriderPlayedThisTurn(ctx.Player, ctx.CombatState)
                : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasPlayedFlamestriderThisTurn(Owner, CombatState);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = CombatTracker.FlamestriderPlayedThisTurn(Owner, CombatState);
        var hits = 1 + played;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>谁要阻拦！：消耗抽牌堆和手中所有燃素，每张对所有敌人造成伤害。</summary>
public class WhoDaresStop() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public const int BlessedBonus = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    private static int CountPhlogistons(Player player) =>
        PileType.Draw.GetPile(player).Cards.Count(c => c is Phlogiston)
        + PileType.Hand.GetPile(player).Cards.Count(c => c is Phlogiston);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11m, ValueProp.Move),
        ModCardVars.Computed("PhlogistonCount", static ctx =>
            ctx.IsCardInCombat && ctx.Player is not null ? CountPhlogistons(ctx.Player) : 0m),
        ModCardVars.Computed(
            "PerDamage",
            static ctx => ctx.GetCardBaseValueOrDefault("Damage") + BlessedBonus,
            baseValue: 14m),
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return 0m;
                }

                var count = CountPhlogistons(ctx.Player);
                if (count <= 0)
                {
                    return 0m;
                }

                var per = ctx.GetCardBaseValueOrDefault("Damage")
                          + (Nightsoul.IsBlessed(ctx.Player) ? BlessedBonus : 0m);
                return per * count;
            },
            baseValue: 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["PerDamage"].UpgradeValueBy(4m);
    }

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var phlogistons = PileType.Draw.GetPile(Owner).Cards
            .Concat(PileType.Hand.GetPile(Owner).Cards)
            .Where(c => c is Phlogiston)
            .ToList();

        var per = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);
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

/// <summary>沟通地脉：每累计获得 30 夜魂，给能量并抽牌。</summary>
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

/// <summary>沟通地脉的本体：累计获得的夜魂每满 30 触发。</summary>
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
