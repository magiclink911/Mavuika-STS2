using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;
using static MavuikaSim.Core.Model.Relic;
using static MavuikaSim.Core.Model.Potion;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    bool Has(Relic relic) => S.Run.Has(relic);

    void Skull()
    {
        bool active = Has(RedSkull) && S.Hp * 2 <= S.MaxHp;
        if (active == S.SkullActive) return;
        P[Strength] += active ? 3 : -3;
        S.SkullActive = active;
    }

    void ItemStart(bool first, ref int draw)
    {
        if (first)
        {
            if (Has(Pantograph) && S.Boss) Heal(25);
            if (Has(BloodVial)) Heal(2);
            if (Has(Anchor)) GainBlock(10, ValueProp.Unpowered);
            if (Has(BigMushroom)) draw -= 2;
            if (Has(BagOfPreparation)) draw += 2;
            if (Has(Lantern)) S.Energy++;
            if (Has(Vajra)) P[Strength]++;
            if (Has(OddlySmoothStone)) P[Dexterity]++;
            if (Has(BronzeScales)) P[Thorns] += 3;
            if (Has(RadiantPearl)) ToHand(S.Create("Luminesce"));
            foreach (var e in S.Enemies)
            {
                if (Has(PhilosophersStone)) e.Powers[Strength]++;
                if (Has(BagOfMarbles)) Debuff(Vulnerable, 1, e);
            }
            Skull();
        }
        if (Has(PollinousCore) && ++S.Run.PollinousTurns % 4 == 0) draw += 2;
        if (Has(HornCleat) && S.PlayerTurnNumber == 2) GainBlock(14, ValueProp.Unpowered);
        if (Has(HappyFlower) && ++S.Run.FlowerTurns % 3 == 0) S.Energy++;
        if (Has(Brimstone))
        {
            P[Strength] += 2;
            foreach (var e in S.Enemies) if (e.Alive) e.Powers[Strength]++;
        }
        if (Has(MercuryHourglass)) FixedArea(3);
    }

    void ItemPlayed(CardInstance c)
    {
        if (c.Def.Type == CardType.Attack && S.Turn.Attacks % 3 == 0)
        {
            if (Has(Shuriken)) P[Strength]++;
            if (Has(Kunai)) P[Dexterity]++;
            if (Has(OrnamentalFan)) GainBlock(4, ValueProp.Unpowered);
        }
        if (c.Def.Type == CardType.Skill && S.Turn.Skills % 3 == 0 && Has(LetterOpener)) FixedArea(5);
    }

    void VictoryItems()
    {
        // MeatOnTheBone checks <= 50% HP before BurningBlood/BlackBlood heals.
        if (Has(MeatOnTheBone) && S.Hp * 2 <= S.MaxHp) Heal(12);
        foreach (var r in S.Run.Relics)
            if (r == BurningBlood) Heal(6);
            else if (r == BlackBlood) Heal(12);
    }

    public bool UsePotion(int slot, EnemyState? target = null)
    {
        if (S.Phase != Phase.Player || (uint)slot >= S.Run.Potions.Count) return false;
        var potion = S.Run.Potions[slot];
        if (potion == FairyInABottle) return false;
        if (potion is FirePotion or WeakPotion or VulnerablePotion &&
            (target is not { Hittable: true } || !S.Enemies.Contains(target))) return false;
        S.Run.Potions.RemoveAt(slot);
        switch (potion)
        {
            case FirePotion: Hit(target!, 20, props: ValueProp.Unpowered); break;
            case ExplosiveAmpoule: FixedArea(10); break;
            case BlockPotion: GainBlock(12, ValueProp.Unpowered); break;
            case EnergyPotion: S.Energy += 2; break;
            case SwiftPotion: Draw(3); break;
            case StrengthPotion: P[Strength] += 2; break;
            case DexterityPotion: P[Dexterity] += 2; break;
            case FlexPotion: TempStrength(5); break;
            case WeakPotion: Debuff(Weak, 3, target); break;
            case VulnerablePotion: Debuff(Vulnerable, 3, target); break;
            case FruitJuice: S.Run.Grow(5); Skull(); break;
            case RegenPotion: P[Regen] += 5; break;
            case BlessingOfTheForge:
                foreach (var card in S.Hand) if (card.Def.Type <= CardType.Power) card.Upgraded = true;
                break;
            case AttackPotion: case SkillPotion: case PowerPotion:
                var pool = GeneratePool(potion == AttackPotion ? CardType.Attack :
                    potion == SkillPotion ? CardType.Skill : CardType.Power);
                S.Rng.CombatCardGeneration.Shuffle(pool);
                var options = pool.Take(3).Select(d => S.Create(d.Id)).ToArray();
                var chosen = choices.ChoosePotionCard(S, potion, options);
                if ((uint)chosen < options.Length)
                {
                    options[chosen].TempCostThisTurn = 0;
                    ToHand(options[chosen]);
                }
                break;
            case LiquidMemories:
                if (S.DiscardPile.Count == 0) break;
                var idx = choices.ChoosePotionCard(S, potion, S.DiscardPile);
                if ((uint)idx >= S.DiscardPile.Count) break;
                var pick = S.DiscardPile[idx];
                Detach(pick);
                pick.TempCostThisTurn = 0;
                ToHand(pick);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(potion));
        }
        return true;
    }
}
