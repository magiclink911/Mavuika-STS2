using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    EnemyState? RandomTarget()
    {
        int count = 0;
        foreach (var enemy in S.Enemies) if (enemy.Hittable) count++;
        if (count == 0) return null;
        int index = S.Rng.CombatTargets.NextInt(count);
        foreach (var enemy in S.Enemies) if (enemy.Hittable && index-- == 0) return enemy;
        return null;
    }

    public int GainBlock(decimal amount, ValueProp props = ValueProp.Move)
    {
        if (props.IsPoweredAttack()) amount = (amount + P[Dexterity]) * (P[Frail] > 0 ? .75m : 1m);
        if (props.IsPoweredAttack() && S.PlayPile.Count != 0 &&
            S.Turn.BlockCards < P[Unmovable]) amount *= 2;
        int gained = (int)Math.Max(0m, amount);
        S.Block += gained;
        if (gained > 0)
        {
            if (props.IsPoweredAttack() && S.PlayPile.Count != 0) S.Turn.BlockCards++;
            if (P[Juggernaut] > 0 && RandomTarget() is { } t) Hit(t, P[Juggernaut], props: ValueProp.Unpowered);
        }
        return gained;
    }

    public bool Debuff(Power power, int amount, EnemyState? enemy = null)
    {
        var powers = enemy?.Powers ?? P;
        if (powers[Artifact] > 0) { powers[Artifact]--; return false; }
        if (enemy == null && S.Phase == Phase.Enemy && powers[power] == 0)
            S.FreshDebuffs |= 1UL << (int)power;
        powers[power] += amount;
        if (enemy != null && power == Vulnerable && amount > 0) Draw(P[Vicious]);
        return true;
    }

    public int PreviewDamage(EnemyState target, decimal amount, int snapshot = 0, ValueProp props = ValueProp.Move)
    {
        if (props.IsPoweredAttack())
        {
            decimal bonus = S.Run.Relics.Contains(Relic.BurningHeartOfFire) ? .015m : .01m;
            amount = (amount + P[Strength]) * (1m + Math.Max(snapshot, S.Nightsoul) * bonus);
            if (P[Shrink] > 0) amount *= .7m;
            if (target.Powers[Slow] > 0) amount *= 1m + .1m*S.Turn.Finished;
            if (P[Weak] > 0) amount *= .75m;
            if (target.Powers[Vulnerable] > 0) amount *= (Has(Relic.PaperPhrog) ? 1.75m : 1.5m) + P[Cruelty] / 100m;
        }
        if (target.Powers[Slippery] > 0 || target.Powers[Intangible] > 0) amount = Math.Min(1, amount);
        if (target.Powers[HardToKill] > 0) amount = Math.Min(target.Powers[HardToKill], amount);
        return (int)Math.Max(0m, amount);
    }

    // Return true only for the direct fatal hit, never for a nested retaliatory kill.
    public bool Hit(EnemyState enemy, decimal amount, int snapshot = 0, ValueProp props = ValueProp.Move)
    {
        if (!enemy.Alive || S.Over || (props.IsPoweredAttack() && !enemy.Hittable)) return false;
        int damage = PreviewDamage(enemy, amount, snapshot, props);
        if (props.IsPoweredAttack())
        {
            S.History.Hits++;
            S.Turn.Hits++;
            if (enemy.Powers[Thorns] > 0) ReceiveDamage(enemy.Powers[Thorns], ValueProp.Unpowered, enemy);
            if (!enemy.Alive || S.Over) return false;
        }
        int blocked = (props & ValueProp.Unblockable) == 0 ? Math.Min(enemy.Block, damage) : 0;
        enemy.Block -= blocked;
        int loss = Math.Min(enemy.Hp, damage - blocked);
        enemy.Hp -= loss;
        MonsterHit(enemy, loss, props.IsPoweredAttack());
        S.Turn.DamageDealt += loss;
        S.History.DamageDealt += loss;
        Emit(EventKind.Hit, enemy.Id, loss);
        if (enemy.Alive)
        {
            if (props.IsPoweredAttack())
                for (int i = 0; i < enemy.Powers[PersonalHive]; i++)
                    InsertRandom(S.DrawPile, S.Create("Dazed"));
            return false;
        }
        if (!S.Enemies.Exists(e => (e.Alive || e.ReviveIn > 0 && e.Powers[Adaptable] > 0) && e.Powers[Minion] == 0))
        {
            foreach (var e in S.Enemies) e.Hp = 0;
            S.Phase = Phase.Won;
            VictoryItems();
        }
        return enemy.ReviveIn == 0;
    }

    void FixedArea(int amount)
    {
        if (amount > 0)
            foreach (var enemy in S.Enemies.ToArray()) Hit(enemy, amount, props: ValueProp.Unpowered);
    }

    public int SelfDamage(int amount) => ReceiveDamage(amount,
        ValueProp.Move | ValueProp.Unblockable | ValueProp.Unpowered, self: true);

    public int ReceiveDamage(decimal amount, ValueProp props = ValueProp.Move, EnemyState? dealer = null,
        bool self = false)
    {
        if (S.Over || S.Hp <= 0) return 0;
        if (props.IsPoweredAttack())
        {
            if (dealer != null)
            {
                amount += dealer.Powers[Strength] + P[Tainted];
                if (dealer.Powers[CrabRage] > 0 && dealer.Id != (S.Facing ?? "Crusher")) amount *= 1.5m;
                if (dealer.Powers[Vulnerable] > 0 && P[Colossus] > 0) amount *= .5m;
                if (dealer.Powers[Weak] > 0) amount *= .75m;
            }
            if (P[Vulnerable] > 0) amount *= 1.5m;
            if (dealer != null && P[FlameBarrier] > 0) Hit(dealer, P[FlameBarrier], props: ValueProp.Unpowered);
            if (dealer != null && P[Thorns] > 0) Hit(dealer, P[Thorns], props: ValueProp.Unpowered);
        }
        int damage = (int)Math.Max(0m, amount);
        int blocked = (props & ValueProp.Unblockable) == 0 ? Math.Min(damage, S.Block) : 0;
        S.Block -= blocked;
        int loss = Math.Clamp(damage - blocked - (Has(Relic.TungstenRod) ? 1 : 0), 0, S.Hp);
        if (loss == 0)
        {
            if (dealer?.Id == "BowlbugRock" && blocked > 0) dealer.Powers[Stun] = 1;
            return 0;
        }
        if (dealer != null && props.IsPoweredAttack())
        {
            if (dealer.Powers[PainfulStabs] > 0) S.DiscardPile.Add(S.Create("Wound"));
            if (dealer.Powers[PaperCuts] > 0) S.Run.MaxHp = Math.Max(1, S.MaxHp - dealer.Powers[PaperCuts]);
        }
        S.Turn.DamageEvents++;
        S.History.DamageEvents++;
        ChangeHp(loss);
        S.Hp = Math.Min(S.Hp, S.MaxHp);
        // CreatureCmd skips AfterDamageReceived for a lethal hit, even before death prevention.
        if (S.Hp == 0) Kill(false);
        else if (self)
        {
            S.Run.MavuikaRunSelfDamage += loss;
            S.Turn.SelfDamage += loss;
            S.History.SelfDamage += loss;
            if (P[ScorchedEarth] > 0 && S.Phase == Phase.Player && S.LastScorchedRound != S.RoundNumber)
            {
                S.LastScorchedRound = S.RoundNumber;
                foreach (var enemy in S.Enemies)
                    if (enemy.Hittable && Debuff(ScorchedEarthDebuff, P[ScorchedEarth], enemy))
                        enemy.Powers[Strength] -= P[ScorchedEarth];
            }
        }
        if (!S.Over)
        {
            if (Has(Relic.SelfFormingClay)) P[BlockNextTurn] += 3;
            if (Has(Relic.CentennialPuzzle) && S.History.DamageEvents == 1) Draw(3);
        }
        if (!S.Over && S.Phase == Phase.Player)
        {
            if (S.PlayPile.Count > 0 && S.PlayPile[^1].Def.Type != CardType.Status) S.PendingRupture += P[Rupture];
            else P[Strength] += P[Rupture];
            FixedArea(P[Inferno]);
        }
        return loss;
    }

    // A direct HP change fires HP listeners but is not a DamageReceived entry.
    public void LoseHp(int amount)
    {
        ChangeHp(amount);
        if (S.Hp == 0) Kill(false);
    }

    void ChangeHp(int amount)
    {
        int loss = Math.Clamp(amount, 0, S.Hp);
        if (loss == 0 || S.Over) return;
        S.Hp -= loss;
        Skull();
        S.Turn.HpLossEvents++;
        S.History.HpLossEvents++;
        Emit(EventKind.HpLoss, amount: loss);
        // The pact can consume GatheringSpark or add Strength during dispatch.
        bool pactFirst = P[NightLordPact] > 0 && (P[BurningHeart] == 0 ||
            P.IndexOf(NightLordPact) < P.IndexOf(BurningHeart));
        if (pactFirst) GainNightsoul(P[NightLordPact]);
        if (P[BurningHeart] > 0 && S.Hp > 0 && !S.ResolvingHeart && !S.Over)
        {
            S.ResolvingHeart = true;
            try { FixedArea(Math.Max(0, P[BurningHeart] + P[Strength])); }
            finally { S.ResolvingHeart = false; }
        }
        if (!pactFirst) GainNightsoul(P[NightLordPact]);
    }

    public int Heal(int amount)
    {
        if (S.Hp == 0) return 0;
        int healed = Math.Clamp(amount, 0, S.MaxHp - S.Hp);
        S.Hp += healed;
        Skull();
        return healed;
    }

    public void Kill(bool force)
    {
        if (S.Over) return;
        ChangeHp(S.Hp);
        Emit(EventKind.Death, amount: force ? 1 : 0);
        if (!force && P.Take(ResurrectionPoem) > 0) S.Hp = (S.MaxHp + 2) / 3;
        else if (!force && S.Run.Potions.Remove(Potion.FairyInABottle)) S.Hp = Math.Max(1, S.MaxHp * 3 / 10);
        else { S.Phase = Phase.Lost; return; }
        Skull();
        Emit(EventKind.Revive, amount: S.Hp);
    }

    void TempStrength(int amount)
    {
        P[Strength] += amount;
        P[TemporaryStrength] += amount;
    }
}
