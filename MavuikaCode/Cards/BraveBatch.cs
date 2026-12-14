using System.Linq;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>不稳定燃烧：0 费失去 2 点生命，回复 1 点生命，抽 2(3) 张牌。</summary>
public class UnstableBurning() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public const int HpLossAmount = 2;
    public const int HealAmount = 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(HpLossAmount),
        new HealVar(HealAmount),
        new CardsVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>夜神之赐：获得大量夜魂，消耗。</summary>
public class NightLordsGift() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Gain", 30m)];

    protected override void OnUpgrade() => DynamicVars["Gain"].UpgradeValueBy(10m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gain = DynamicVars["Gain"].IntValue;
        await Nightsoul.Gain(Owner, gain, this);
    }
}

/// <summary>英杰之焰：0 费稀有技能（消耗），从抽牌堆选择 1(2) 张牌加入手牌，获得 5 点夜魂。</summary>
public class HeroicFlame() : MavuikaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new DynamicVar("NightsoulGain", 5m)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var maxSelect = DynamicVars.Cards.IntValue;
        var drawPile = PileType.Draw.GetPile(Owner);
        if (drawPile.Cards.Count > 0 && maxSelect > 0)
        {
            var picked = cardPlay.IsAutoPlay || choiceContext is ThrowingPlayerChoiceContext
                ? drawPile.Cards.Take(maxSelect).ToList()
                : (await CardSelectCmd.FromCombatPile(
                    choiceContext,
                    drawPile,
                    Owner,
                    new CardSelectorPrefs(SelectionScreenPrompt, 0, maxSelect),
                    _ => true)).ToList();

            foreach (var card in picked)
            {
                if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                {
                    break;
                }

                if (card.Pile?.Type != PileType.Draw)
                {
                    continue;
                }

                await CardPileCmd.Add(card, PileType.Hand);
            }
        }

        if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
        {
            await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);
        }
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

/// <summary>最强之名：1 费稀有攻击牌（消耗），造成 6(8) 点伤害；斩杀非随从敌人时，本局游戏永久获得 1 点力量。</summary>
public class StrongestName() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Fatal),
        HoverTipFactory.FromPower<StrengthPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new DynamicVar("StrengthGain", 1m),
        ModCardVars.Computed("EarnedStrength", static ctx => StrongestNameHandler.GetPermanentStrength(ctx.Player)),
        ModCardVars.Computed("HasEarned", static ctx => StrongestNameHandler.GetPermanentStrength(ctx.Player) > 0 ? 1m : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var shouldTriggerFatal = cardPlay.Target.Powers.All(p => p.ShouldOwnerDeathTriggerFatal());
        var attackCommand = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (shouldTriggerFatal
            && attackCommand.Results.SelectMany(r => r).Any(r => r.WasTargetKilled))
        {
            var gain = DynamicVars["StrengthGain"].IntValue;
            StrongestNameHandler.AddPermanentStrength(Owner, gain);
            if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead)
            {
                await PowerCmd.Apply<StrengthPower>(
                    choiceContext, Owner.Creature, gain, Owner.Creature, this);
            }

            NightsoulDamageHandler.RefreshHandPreviews(Owner);
        }
    }
}

/// <summary>最强之名持久力量控制器：挂在 Player 上跨战斗、跨读档保存，并在每场战斗第 1 回合赋予已获得的永久力量。</summary>
public class StrongestNameHandler() : CustomSingletonModel(HookType.Combat)
{
    private static readonly SavedSpireField<Player, int> PermanentStrengthField =
        new(() => 0, "MavuikaPermanentStrength");

    private static readonly ConditionalWeakTable<ICombatState, HashSet<ulong>> AppliedInCombat = new();

    public static void Initialize() => _ = PermanentStrengthField;

    public static int GetPermanentStrength(Player? player) =>
        player is null ? 0 : Math.Max(0, PermanentStrengthField.Get(player));

    public static void AddPermanentStrength(Player player, int delta)
    {
        if (delta <= 0)
        {
            return;
        }

        PermanentStrengthField.Set(player, GetPermanentStrength(player) + delta);
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || combatState.RoundNumber != 1)
        {
            return;
        }

        var applied = AppliedInCombat.GetOrCreateValue(combatState);
        foreach (var creature in participants)
        {
            if (creature.Player is not { } player || !applied.Add(player.NetId))
            {
                continue;
            }

            var bonus = GetPermanentStrength(player);
            if (bonus > 0)
            {
                await PowerCmd.Apply<StrengthPower>(choiceContext, creature, bonus, creature, null);
            }
        }
    }
}

/// <summary>焚心：每当你失去生命，对所有敌人造成伤害（受力量影响，不触发荆棘等受击反伤）。</summary>
public class BurningHeart() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Unpowered)];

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
    private bool _resolving;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _resolving = false;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_resolving || creature != Owner || delta >= 0 || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        var targets = combatState.Enemies.Where(e => e.IsAlive).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        var strength = Owner.GetPower<StrengthPower>()?.Amount ?? 0m;
        var damage = Math.Max(0m, Amount + strength);
        if (damage <= 0m)
        {
            return;
        }

        _resolving = true;
        try
        {
            Flash();
            await CreatureCmd.Damage(
                new ThrowingPlayerChoiceContext(),
                targets,
                damage,
                ValueProp.Unpowered,
                Owner);
        }
        finally
        {
            _resolving = false;
        }
    }
}
