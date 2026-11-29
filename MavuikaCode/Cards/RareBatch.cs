using System.Linq;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>圣火相传：从抽牌堆里挑牌，本回合降费。</summary>
public class SacredFlameLegacy() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var picked = cardPlay.IsAutoPlay
            ? PileType.Draw.GetPile(Owner).Cards
                .Where(c => c != this)
                .Take(DynamicVars.Cards.IntValue)
                .ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Draw.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue),
                c => c != this)).ToList();

        foreach (var card in picked.ToList())
        {
            await CardPileCmd.Add(card, PileType.Hand);
            card.EnergyCost.AddThisTurnOrUntilPlayed(-1, reduceOnly: true);
            card.InvokeEnergyCostChanged();
        }

        NightsoulDamageHandler.RefreshHandPreviews(Owner);
    }
}

/// <summary>毫无破绽：格挡，本回合打过攻击牌或处于夜魂加持时获得额外格挡（走官方 ModifyBlockAdditive 与 CombatHistory）。</summary>
public class FlawlessGuard() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BlessedBonus = 3;

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8m, ValueProp.Move),
        new DynamicVar("Extra", 4m),
        CombatTracker.BlessedFlagVar(),
        ModCardVars.Computed("Attacked", static ctx =>
            ctx.IsCardInCombat && CombatTracker.HasPlayedAttackThisTurn(ctx.Player, ctx.CombatState) ? 1m : 0m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Extra"].UpgradeValueBy(1m);
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal =>
        Nightsoul.IsBlessed(Owner) || CombatTracker.HasPlayedAttackThisTurn(Owner, CombatState);

    public override decimal ModifyBlockAdditive(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != this || Owner is null || target != Owner.Creature)
        {
            return 0m;
        }

        var bonus = 0m;
        if (CombatTracker.HasPlayedAttackThisTurn(Owner, CombatState))
        {
            bonus += DynamicVars["Extra"].BaseValue;
        }

        if (Nightsoul.IsBlessed(Owner))
        {
            bonus += BlessedBonus;
        }

        return bonus;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }
}

/// <summary>燃素汲取：抽牌，迸发 10 点夜魂获得能量；否则获得 10 点夜魂。</summary>
public class FuelDraw() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        EnergyHoverTip
    ];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new DynamicVar("Nightsoul", 10m),
        new EnergyVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        }
        else
        {
            await Nightsoul.Gain(Owner, DynamicVars["Nightsoul"].IntValue, this);
        }
    }
}

/// <summary>决斗架势：未处于夜魂加持时点亮夜魂并抽牌；夜魂加持时直接获得大量格挡。</summary>
public class DuelStance() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(14m, ValueProp.Move),
        new CardsVar(2),
        new DynamicVar("NightsoulGain", 5m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Nightsoul.IsBlessed(Owner))
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
        else
        {
            await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }
}

/// <summary>焰舞：1 费罕见技能，获得 10(14) 点格挡；迸发 10 点夜魂，下回合开始时获得等量格挡。</summary>
public class FlameDance() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BurstCost = 10;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gained = await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
            if (gained > 0m)
            {
                await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.BlockNextTurnPower>(
                    choiceContext, Owner.Creature, gained, Owner.Creature, this);
            }
        }
    }
}

/// <summary>灰烬的代价：将弃牌堆和手牌洗回抽牌堆，回血抽牌。</summary>
public class AshenPrice() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(5m),
        new CardsVar(5)
    ];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var handCards = PileType.Hand.GetPile(Owner).Cards
            .Where(c => c != this)
            .ToList();
        if (handCards.Count > 0)
        {
            await CardPileCmd.Add(handCards, PileType.Draw, CardPilePosition.Random);
        }

        if (PileType.Discard.GetPile(Owner).Cards.Count > 0)
        {
            await CardPileCmd.Shuffle(choiceContext, Owner);
        }

        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>纳塔之誓：回合开始时迸发 5 点夜魂，获得力量。</summary>
public class NatlanOath() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("StrengthGain", 1m)
    ];

    protected override void OnUpgrade() => DynamicVars["StrengthGain"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NatlanOathPower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>纳塔之誓的能力本体：回合开始时迸发 5 点夜魂，获得力量。</summary>
public class NatlanOathPower : Powers.MavuikaPower
{
    public const int BurstCost = 5;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        if (!Burst.CanPay(player, BurstCost))
        {
            return;
        }

        Flash();
        await Burst.Pay(player, BurstCost, this);
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(
            new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null);
    }
}

/// <summary>不熄火种：打完回到手里。</summary>
public class UnquenchedEmber() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(7m),
        new ExtraDamageVar(BlessedBonus),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => Nightsoul.IsBlessed(card.Owner) ? 1m : 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Add(this, PileType.Hand);
    }
}

/// <summary>燧石突刺：两段伤害（吃力量与易伤），对格挡造成双倍伤害；若本回合退出过夜魂加持额外打一次。</summary>
public class FlintStrike() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)];

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasExitedBlessedThisTurn(Owner, CombatState);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var hits = CombatTracker.HasExitedBlessedThisTurn(Owner, CombatState) ? 3 : 2;
        var amount = DynamicVars.Damage.BaseValue;

        for (var i = 0; i < hits; i++)
        {
            var target = cardPlay.Target;
            if (target.IsDead)
            {
                break;
            }

            var command = await DamageCmd.Attack(amount)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);

            var blocked = command.Results.SelectMany(r => r).Sum(r => r.BlockedDamage);
            if (blocked > 0 && !target.IsDead)
            {
                var extraBlock = Math.Min(target.Block, blocked);
                if (extraBlock > 0)
                {
                    await CreatureCmd.LoseBlock(choiceContext, target, extraBlock, Owner.Creature);
                }

                var overflowHp = Math.Floor((blocked - extraBlock) / 2m);
                if (overflowHp > 0 && !target.IsDead)
                {
                    await CreatureCmd.Damage(
                        choiceContext, target, overflowHp,
                        ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
                }
            }
        }
    }
}

/// <summary>黑曜秘典：每当你退出夜魂加持时，将 1 张「燃素」洗入抽牌堆（升级固有）。</summary>
public class ObsidianTome() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish), HoverTipFactory.FromCard<Phlogiston>(false)];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ObsidianTomePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>黑曜秘典的本体：每次退出夜魂加持时把燃素洗入抽牌堆。</summary>
public class ObsidianTomePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task OnExitedBlessed(Player player)
    {
        if (player.Creature.GetPower<ObsidianTomePower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await PhlogistonFactory.Push(
            new ThrowingPlayerChoiceContext(), player, (int)power.Amount, upgraded: false, topOfDeck: false);
    }
}
