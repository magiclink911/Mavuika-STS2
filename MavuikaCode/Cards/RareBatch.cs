using System.Linq;
using Mavuika.MavuikaCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>圣火相传：从 3 张随机玛薇卡卡牌中选择 1 张加入手牌，本回合耗能变为 0（消耗；升级后候选牌均已升级）。</summary>
public class SacredFlameLegacy() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var pool = ModelDb.CardPool<MavuikaCardPool>()
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
                && c.CanBeGeneratedInCombat
                && c.Id != Id
                && c is not UnstableBurning)
            .GroupBy(c => c.Id)
            .Select(g => g.First())
            .ToList();

        if (pool.Count == 0)
        {
            return;
        }

        var options = CardFactory.GetDistinctForCombat(
                Owner, pool, Math.Min(3, pool.Count), Owner.RunState.Rng.CombatCardGeneration)
            .ToList();

        if (options.Count == 0)
        {
            return;
        }

        if (IsUpgraded)
        {
            foreach (var opt in options)
            {
                if (!opt.IsUpgraded && opt.IsUpgradable)
                {
                    opt.UpgradeInternal();
                    opt.FinalizeUpgradeInternal();
                }
            }
        }

        CardModel? chosen;
        if (options.Count == 1 || cardPlay.IsAutoPlay)
        {
            chosen = options[0];
        }
        else
        {
            var selected = await CardSelectCmd.FromSimpleGrid(
                choiceContext,
                options,
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1));
            chosen = selected.FirstOrDefault();
        }

        if (chosen is null)
        {
            return;
        }

        chosen.EnergyCost.SetThisTurnOrUntilPlayed(0);
        await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
        NightsoulDamageHandler.RefreshHandPreviews(Owner);
    }
}

/// <summary>燃素汲取：迸发 10 抽 1(2) 张牌并获得 2 点能量；若未触发，获得 10 点夜魂。</summary>
public class FuelDraw() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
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
        if (!Burst.CanPay(Owner, BurstCost))
        {
            await Nightsoul.Gain(Owner, DynamicVars["Nightsoul"].IntValue, this);
            return;
        }

        await Burst.Pay(Owner, BurstCost, this);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }
}

/// <summary>决斗架势：未处于夜魂加持时点亮夜魂并抽牌；夜魂加持时直接获得格挡。</summary>
public class DuelStance() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(11m, ValueProp.Move),
        new CardsVar(2),
        new DynamicVar("NightsoulGain", 5m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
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
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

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

/// <summary>灰烬的代价：1 费罕见技能（消耗），将弃牌堆和手牌洗回抽牌堆，回 5 血抽 3(5) 张牌。</summary>
public class AshenPrice() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(5m),
        new CardsVar(3)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2m);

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

/// <summary>纳塔之誓：回合开始时迸发 5 获得力量。</summary>
public class NatlanOath() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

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

    /// <summary>放在 AfterSideTurnStartLate 结算，确保晚于「余烬不熄 / 火神形态」的回夜魂。</summary>
    public override async Task AfterSideTurnStartLate(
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

/// <summary>不熄火种：虚无；打完回到手里并在本回合内失去虚无。</summary>
public class UnquenchedEmber() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), ITurnEtherealCard
{
    public const int BlessedBonus = 1;
    private bool _etherealSuppressedThisTurn;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed), HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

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

    public void RestoreEtherealIfSuppressed()
    {
        if (!_etherealSuppressedThisTurn)
        {
            return;
        }

        _etherealSuppressedThisTurn = false;
        if (!Keywords.Contains(CardKeyword.Ethereal))
        {
            AddKeyword(CardKeyword.Ethereal);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await CardPileCmd.Add(this, PileType.Hand);
            if (Keywords.Contains(CardKeyword.Ethereal))
            {
                CardCmd.RemoveKeyword(this, CardKeyword.Ethereal);
                _etherealSuppressedThisTurn = true;
            }
        }
    }
}

/// <summary>黑曜秘典：每当你退出夜魂加持时，将 1 张「燃素」洗入抽牌堆（升级固有）。</summary>
public class ObsidianTome() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsUpgraded)
        {
            await PowerCmd.Apply<UpgradedObsidianTomePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
            return;
        }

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
        var context = new ThrowingPlayerChoiceContext();
        if (player.Creature.GetPower<ObsidianTomePower>() is { Amount: > 0 } normal)
        {
            normal.Flash();
            await PhlogistonFactory.Push(context, player, normal.Amount, upgraded: false, topOfDeck: false);
        }

        if (player.Creature.GetPower<UpgradedObsidianTomePower>() is { Amount: > 0 } upgraded)
        {
            await upgraded.Generate(context, player);
        }
    }
}

public class UpgradedObsidianTomePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public Task Generate(PlayerChoiceContext context, Player player)
    {
        Flash();
        return PhlogistonFactory.Push(context, player, Amount, upgraded: true, topOfDeck: false);
    }
}
