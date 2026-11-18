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

/// <summary>强硬奋战：手上有状态牌就打得特别疼。</summary>
public class StubbornStruggle() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int BlessedPain = 4;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    private static bool HasStatusInHand(Player? player) =>
        player is not null && PileType.Hand.GetPile(player).Cards.Any(c => c.Type == CardType.Status);

    protected override bool ShouldGlowGoldInternal =>
        HasStatusInHand(Owner) || Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new DynamicVar("Smash", 36m),
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                var baseDmg = ctx.GetCardBaseValueOrDefault("Damage");
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return baseDmg;
                }

                var raw = HasStatusInHand(ctx.Player) ? ctx.GetCardBaseValueOrDefault("Smash") : baseDmg;
                return raw + (Nightsoul.IsBlessed(ctx.Player) ? BlessedPain : 0m);
            },
            baseValue: 9m),
        ModCardVars.Computed("HasStatus", static ctx =>
            ctx.IsCardInCombat && HasStatusInHand(ctx.Player) ? 1m : 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["Smash"].UpgradeValueBy(4m);
        DynamicVars["LiveDamage"].UpgradeValueBy(3m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = (HasStatusInHand(Owner) ? DynamicVars["Smash"].BaseValue : DynamicVars.Damage.BaseValue)
                     + (Nightsoul.IsBlessed(Owner) ? BlessedPain : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>不稳定燃烧：先失血再回血，抽一张；升级多给一点能量。</summary>
public class UnstableBurning() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public const int Hp = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, Hp,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await CreatureCmd.Heal(Owner.Creature, Hp);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>夜神之赐：获得夜魂，夜魂够高时再来一次。</summary>
public class NightLordsGift() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int Threshold = 30;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Gain", 15m)];

    protected override void OnUpgrade() => DynamicVars["Gain"].UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gain = DynamicVars["Gain"].IntValue;

        await Nightsoul.Gain(Owner, gain, this);

        if (Nightsoul.Get(Owner) > Threshold)
        {
            await Nightsoul.Gain(Owner, gain, this);
        }
    }
}

/// <summary>英杰之焰：伤害等于当前夜魂的一半，不消耗夜魂。</summary>
public class HeroicFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx => ctx.IsCardInCombat && ctx.Player is not null
                ? Math.Floor(Nightsoul.Get(ctx.Player) / 2m)
                : 0m,
            baseValue: 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = Math.Floor(Nightsoul.Get(Owner) / 2m);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}



/// <summary>血焰：失血换伤害与抽牌。</summary>
public class ScorchingSoul() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedDraw = 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(20m, ValueProp.Move),
        new HpLossVar(6m),
        new CardsVar(2),
        ModCardVars.Computed("BlessedCards", static ctx => ctx.GetCardBaseValueOrDefault("Cards") + BlessedDraw, baseValue: 3m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        var draw = DynamicVars.Cards.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedDraw : 0);
        await CardPileCmd.Draw(choiceContext, draw, Owner);
    }
}

/// <summary>温暖之炎：把手里所有非技能牌烧掉，每张换成力量。</summary>
public class WarmEmbers() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthPerCard", 1m)];

    protected override void OnUpgrade() => DynamicVars["StrengthPerCard"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var targets = PileType.Hand.GetPile(Owner).Cards
            .Where(c => c.Type != CardType.Skill && c != this)
            .ToList();

        if (targets.Count == 0)
        {
            return;
        }

        var per = DynamicVars["StrengthPerCard"].BaseValue;

        foreach (var card in targets)
        {
            await CardCmd.Exhaust(choiceContext, card);
        }

        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(
            choiceContext, Owner.Creature, per * targets.Count, Owner.Creature, this);
    }
}

/// <summary>焚心：每当你失去生命，对所有敌人造成伤害。</summary>
public class BurningHeart() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurningHeartPower>(
            choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }
}

/// <summary>焚心的能力本体。</summary>
public class BurningHeartPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0)
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        Flash();

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            combatState.Enemies,
            Amount,
            ValueProp.Move,
            Owner);
    }
}
