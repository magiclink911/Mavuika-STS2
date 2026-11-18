using System;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 手牌里显示「当前造成 X 点伤害」用：按每张牌的真实结算逻辑算一遍。
/// 牌库/奖励里不调用（那里没有战斗状态）。
/// </summary>
public static class LiveDamage
{
    public static decimal? For(CardModel card)
    {
        try
        {
            if (card.Owner is not { } owner)
            {
                return null;
            }

            var v = card.DynamicVars;

            switch (card)
            {
                case Cards.SunsFall:
                {
                    var total = Cards.NightsoulLedgerPower.TotalOf(owner.Creature);
                    return Nightsoul.IsBlessed(owner)
                        ? Math.Floor(total * (1m + Cards.SunsFall.BlessedRatio))
                        : total;
                }

                case Cards.HeroicFlame:
                    return Math.Floor(Nightsoul.Get(owner) / 2m);

                case Cards.FateWeaverStrike fate:
                    return Burst.CanPay(owner, Cards.FateWeaverStrike.BurstCost)
                        ? v["BurstDamage"].BaseValue
                        : v.Damage.BaseValue;

                case Cards.SunfallSlash:
                    return v.Damage.BaseValue
                           + Nightsoul.Get(owner) * v["PerNightsoul"].BaseValue;

                case Cards.BurnOut:
                {
                    var spent = Math.Min(Nightsoul.Get(owner), MainFile.MaxBurstPerTrigger);
                    return v.Damage.BaseValue + spent * v["PerNightsoul"].BaseValue;
                }

                case Cards.TailFlame:
                {
                    var riding = owner.Creature.GetPower<Cards.FlamestriderRidingPower>() is not null;
                    return v.Damage.BaseValue + (riding ? Cards.TailFlame.BonusWhenRiding : 0m);
                }

                case Cards.StubbornStruggle:
                {
                    var hasStatus = PileType.Hand.GetPile(owner).Cards
                        .Any(c => c.Type == CardType.Status);
                    var amount = hasStatus ? v["Smash"].BaseValue : v.Damage.BaseValue;
                    return amount + (Nightsoul.IsBlessed(owner) ? Cards.StubbornStruggle.BlessedPain : 0m);
                }

                case Cards.DeathbedBlaze:
                    return owner.Creature.CurrentHp * 2 < owner.Creature.MaxHp
                        ? v["LowHpDamage"].BaseValue
                        : v.Damage.BaseValue;

                case Cards.FlamestriderCharge:
                {
                    var per = card.IsUpgraded
                        ? Cards.FlamestriderCharge.PerCardUpgraded
                        : Cards.FlamestriderCharge.PerCardBase;
                    var burned = PileType.Exhaust.GetPile(owner).Cards
                        .Count(c => c is Cards.Phlogiston);
                    return v.Damage.BaseValue + burned * per;
                }

                default:
                    return null;
            }
        }
        catch
        {
            return null;
        }
    }
}
