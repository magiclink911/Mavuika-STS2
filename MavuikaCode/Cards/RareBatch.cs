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

namespace Mavuika.MavuikaCode.Cards;

/// <summary>圣火相传：从抽牌堆里挑牌，本回合降费。</summary>
public class SacredFlameLegacy() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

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
            card.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }
    }
}

/// <summary>毫无破绽：格挡，本回合打过攻击牌就更多。</summary>
public class FlawlessGuard() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BlessedBonus = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8m, ValueProp.Move),
        new DynamicVar("Extra", 4m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Extra"].UpgradeValueBy(1m);
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var attacks = Owner.Creature.GetPower<AttackTrackerPower>()?.Count ?? 0;
        var block = DynamicVars.Block.BaseValue
                    + (attacks > 0 ? DynamicVars["Extra"].BaseValue : 0m)
                    + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, cardPlay);
    }
}

/// <summary>燃素汲取：攒夜魂并抽牌。</summary>
public class FuelDraw() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightsoul", 15m)];

    protected override void OnUpgrade() => DynamicVars["Nightsoul"].UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Nightsoul.Gain(Owner, DynamicVars["Nightsoul"].IntValue, this);
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
    }
}

/// <summary>决斗架势：一大块格挡，加持再厚一点。</summary>
public class DuelStance() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int BlessedBonus = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(11m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var block = DynamicVars.Block.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);
        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, cardPlay);
    }
}

/// <summary>焰舞：手里每打出一张攻击牌就降 1 费，打出时给格挡和夜魂。</summary>
public class FlameDance() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(10m, ValueProp.Move),
        new DynamicVar("Nightsoul", 5m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Nightsoul"].UpgradeValueBy(2m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Move, cardPlay);
        await Nightsoul.Gain(Owner, DynamicVars["Nightsoul"].IntValue, this);
    }
}

/// <summary>灰烬的代价：洗回弃牌堆，回血抽牌。</summary>
public class AshenPrice() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(5m)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var discard = PileType.Discard.GetPile(Owner).Cards.ToList();
        foreach (var card in discard)
        {
            var result = await CardPileCmd.Add(card, PileType.Draw);
            CardCmd.PreviewCardPileAdd(result, 0.6f);
        }

        var heal = DynamicVars.Heal.BaseValue + (Nightsoul.IsBlessed(Owner) ? 1m : 0m);
        await CreatureCmd.Heal(Owner.Creature, heal);
        await CardPileCmd.Draw(choiceContext, 5m, Owner);
    }
}

/// <summary>纳塔之誓：迸发大额夜魂换能量与力量。</summary>
public class NatlanOath() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BurstCost", 30m),
        new DynamicVar("Chunk", 10m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["BurstCost"].UpgradeValueBy(-6m);
        DynamicVars["Chunk"].UpgradeValueBy(-2m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var per = DynamicVars["Chunk"].IntValue;
        var total = DynamicVars["BurstCost"].IntValue;

        if (!Burst.CanPay(Owner, total))
        {
            return;
        }

        await Burst.Pay(Owner, total, this);

        var chunks = total / per;
        for (var i = 0; i < chunks; i++)
        {
            await PlayerCmd.GainEnergy(1, Owner);
            await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(
                choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        }
    }
}

/// <summary>不熄火种：打完回到手里。</summary>
public class UnquenchedEmber() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Add(this, PileType.Hand);
    }
}



/// <summary>燧石突刺：两段伤害，打在有格挡的目标身上更疼（对护甲双倍）。</summary>
public class FlintStrike() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue;

        for (var i = 0; i < 2; i++)
        {
            var target = cardPlay.Target;
            if (target.IsDead)
            {
                break;
            }

            // 对护甲的部分双倍：1 点格挡只吃 0.5 点伤害，溢出的部分照常打生命。
            var blockLoss = Math.Min(target.Block, amount * 2m);
            if (blockLoss > 0)
            {
                await CreatureCmd.LoseBlock(choiceContext, target, blockLoss, Owner.Creature);
            }

            var toHp = amount - blockLoss / 2m;
            if (toHp > 0)
            {
                await CreatureCmd.Damage(
                    choiceContext, target, toHp,
                    ValueProp.Unpowered | ValueProp.Move, Owner.Creature);
            }
        }
    }
}

/// <summary>黑曜秘典：每打出技能牌就往牌库塞一张随机攻击牌。</summary>
public class ObsidianTome() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ObsidianTomePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>黑曜秘典的本体。</summary>
public class ObsidianTomePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Skill || Owner.Player is not { } player)
        {
            return;
        }

        var combat = player.Creature.CombatState;
        var pool = player.Character.CardPool
            .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(c => c.Type == CardType.Attack)
            .ToList();

        if (combat is null || pool.Count == 0)
        {
            return;
        }

        Flash();
        var model = pool[Random.Shared.Next(pool.Count)];
        var card = combat.CreateCard(model, player);
        var added = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player);
        CardCmd.PreviewCardPileAdd(added, 0.9f);
    }
}

/// <summary>本回合打出过几张攻击牌。</summary>
public class AttackTrackerPower : Powers.MavuikaPower
{
    public int Count { get; set; }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
