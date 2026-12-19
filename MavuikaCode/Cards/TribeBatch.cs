using System.Linq;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BaseLib.Utils;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>归火圣夜巡礼：每回合开始时送一张本场战斗尚未发放且未见证过的部族牌。</summary>
public class HeroesPilgrimage() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PilgrimPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (Owner.Creature.GetPower<PilgrimPower>() is not { } power)
        {
            return;
        }

        power.Auto = true;
    }
}

/// <summary>记录已发放与已见证的部族；集齐六张送众志成城。</summary>
public class PilgrimPower : Powers.MavuikaPower
{
    private HashSet<ModelId> _seen = new();
    private HashSet<ModelId> _granted = new();

    public bool Auto { get; set; }

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _seen = new HashSet<ModelId>();
        _granted = new HashSet<ModelId>();
        Auto = false;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public int SeenCount => _seen.Count;

    public bool HasSeen(ModelId id) => _seen.Contains(id);

    public void Mark(ModelId id) => _seen.Add(id);

    public bool AllSeen => _seen.Count >= TribeCards.Length;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (Auto && side == CombatSide.Player && participants.Contains(Owner))
        {
            await GrantNext(new ThrowingPlayerChoiceContext());
        }
    }

    public async Task GrantNext(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player is not { } player)
        {
            return;
        }

        if (AllSeen)
        {
            return;
        }

        var remaining = TribeCards
            .Select(m => ModelDb.GetById<CardModel>(m))
            .Where(c => !_granted.Contains(c.Id) && !_seen.Contains(c.Id))
            .ToList();

        if (remaining.Count == 0)
        {
            return;
        }

        var pick = player.RunState.Rng.CombatCardGeneration.NextItem(remaining);
        var combat = Owner.CombatState;
        if (pick is null || combat is null)
        {
            return;
        }

        _granted.Add(pick.Id);
        Flash();
        var card = combat.CreateCard(pick, player);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }

    public static readonly ModelId[] TribeCards =
    [
        ModelDb.Card<TribeOfSprings>().Id,
        ModelDb.Card<ChildrenOfEcho>().Id,
        ModelDb.Card<LordOfSmoke>().Id,
        ModelDb.Card<HangingWoods>().Id,
        ModelDb.Card<NationOfWolu>().Id,
        ModelDb.Card<FeatherFlowerGuild>().Id,
    ];

    /// <summary>打出部族牌时记账，集齐后让玩家选择众志成城并直接打出。</summary>
    public static async Task Witness(Player player, ModelId id, PlayerChoiceContext choiceContext)
    {
        if (player.Creature.GetPower<PilgrimPower>() is not { } power)
        {
            return;
        }

        var wasAllSeen = power.AllSeen;
        power.Mark(id);

        if (wasAllSeen || !power.AllSeen)
        {
            return;
        }

        var combat = player.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var reward = combat.CreateCard(ModelDb.Card<UnitedFront>(), player);
        var chosen = choiceContext is ThrowingPlayerChoiceContext
            ? reward
            : (await CardSelectCmd.FromChooseACardScreen(choiceContext, [reward], player, canSkip: false)) ?? reward;

        await CardCmd.AutoPlay(choiceContext, chosen, player.Creature);
    }
}

/// <summary>流泉之众：回生命并抽牌。</summary>
[Pool(typeof(TokenCardPool))]
public class TribeOfSprings() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(10m),
        new CardsVar(2)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(3m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }
}

/// <summary>回声之子：本场战斗升级你所有卡牌。</summary>
[Pool(typeof(TokenCardPool))]
public class ChildrenOfEcho() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var piles = new[] { PileType.Hand, PileType.Draw, PileType.Discard }
            .SelectMany(t => t.GetPile(Owner).Cards)
            .Distinct()
            .ToList();

        foreach (var card in piles)
        {
            if (!card.IsUpgraded)
            {
                CardCmd.Upgrade(card);
            }
        }

        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }
}

/// <summary>烟谜主：从弃牌堆中选择最多 3(4) 张牌放入手牌，本回合耗能变为 0。</summary>
[Pool(typeof(TokenCardPool))]
public class LordOfSmoke() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var maxSelect = DynamicVars.Cards.IntValue;
        var picked = cardPlay.IsAutoPlay
            ? PileType.Discard.GetPile(Owner).Cards
                .Take(maxSelect)
                .ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Discard.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, maxSelect),
                _ => true)).ToList();

        foreach (var card in picked)
        {
            if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
            {
                break;
            }

            if (card.Pile?.Type != PileType.Discard)
            {
                continue;
            }

            await CardPileCmd.Add(card, PileType.Hand);
            card.EnergyCost.SetThisTurnOrUntilPlayed(0);
            card.InvokeEnergyCostChanged();
        }

        NightsoulDamageHandler.RefreshHandPreviews(Owner);
        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }
}

/// <summary>悬木人：拿敏捷，再白给三张技能。</summary>
[Pool(typeof(TokenCardPool))]
public class HangingWoods() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    public const int Dexterity = 5;
    public const int Cards = 3;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DexterityPower>(
            choiceContext, Owner.Creature, Dexterity, Owner.Creature, this);

        await GiveRandom(choiceContext, CardType.Skill, Cards);
        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }

    private async Task GiveRandom(PlayerChoiceContext choiceContext, CardType type, int count)
    {
        var combat = Owner.Creature.CombatState;
        var candidates = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Type == type && c.Rarity != CardRarity.Token);

        if (combat is null)
        {
            return;
        }

        var generated = CardFactory.GetForCombat(
            Owner, candidates, count, Owner.RunState.Rng.CombatCardGeneration).ToList();

        foreach (var card in generated)
        {
            if (IsUpgraded)
            {
                card.UpgradeInternal();
            }

            card.EnergyCost.SetThisTurnOrUntilPlayed(0);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
        }
    }
}

/// <summary>沃陆之邦：拿力量，再白给三张攻击牌。</summary>
[Pool(typeof(TokenCardPool))]
public class NationOfWolu() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    public const int Strength = 5;
    public const int Cards = 3;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<StrengthPower>(
            choiceContext, Owner.Creature, Strength, Owner.Creature, this);

        await GiveRandom(choiceContext, CardType.Attack, Cards);
        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }

    private async Task GiveRandom(PlayerChoiceContext choiceContext, CardType type, int count)
    {
        var combat = Owner.Creature.CombatState;
        var candidates = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Type == type && c.Rarity != CardRarity.Token);

        if (combat is null)
        {
            return;
        }

        var generated = CardFactory.GetForCombat(
            Owner, candidates, count, Owner.RunState.Rng.CombatCardGeneration).ToList();

        foreach (var card in generated)
        {
            if (IsUpgraded)
            {
                card.UpgradeInternal();
            }

            card.EnergyCost.SetThisTurnOrUntilPlayed(0);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
        }
    }
}

/// <summary>花羽会：燃素入手也入牌堆，外加夜魂。</summary>
[Pool(typeof(TokenCardPool))]
public class FeatherFlowerGuild() : MavuikaCard(2, CardType.Power, CardRarity.Token, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public const int HandCount = 3;
    public const int DeckCount = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightsoul", 25m)];

    protected override void OnUpgrade() => DynamicVars["Nightsoul"].UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PhlogistonFactory.PushToHand(choiceContext, Owner, HandCount, IsUpgraded);
        await PhlogistonFactory.Push(choiceContext, Owner, DeckCount, IsUpgraded, topOfDeck: false);
        await Nightsoul.Gain(Owner, DynamicVars["Nightsoul"].IntValue, this);
        await PilgrimPower.Witness(Owner, Id, choiceContext);
    }
}

/// <summary>众志成城：把所有玛薇卡能力牌打出来。</summary>
[Pool(typeof(TokenCardPool))]
public class UnitedFront() : MavuikaCard(0, CardType.Power, CardRarity.Token, TargetType.Self)
{
    /// <summary>不让随机效果把它打出来。</summary>
    public override bool CanBeGeneratedInCombat => false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var isMultiplayer = Owner.RunState.Players.Count > 1;
        var powers = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Type == CardType.Power
                && c.CanBeGeneratedInCombat
                && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
                && c.Id != Id
                && c.Id != ModelDb.Card<HeroesPilgrimage>().Id
                && c.Id != ModelDb.Card<SacredFlameArena>().Id
                && (isMultiplayer || c.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly)
                && (!isMultiplayer || c.MultiplayerConstraint != CardMultiplayerConstraint.SingleplayerOnly))
            .ToList();

        foreach (var model in powers)
        {
            var card = combat.CreateCard(model, Owner);
            if (IsUpgraded)
            {
                card.UpgradeInternal();
            }

            await CardCmd.AutoPlay(choiceContext, card, Owner.Creature);
        }
    }
}
