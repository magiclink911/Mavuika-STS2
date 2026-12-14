using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Ironclad;
using MavuikaSim.Core.Cards.Mavuika;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    static bool Strike(CardInstance card) => card.Id.EndsWith("Strike", StringComparison.Ordinal)
        || card.Id == "StrikeIronclad";

    CardInstance? SelectOne(CardInstance source, List<CardInstance> pile, bool random = false)
    {
        if (pile.Count == 0) return null;
        if (random) return pile[S.Rng.CombatCardSelection.NextInt(pile.Count)];
        var chosen = choices.ChooseCards(S, source, pile, 1, 1).FirstOrDefault();
        return chosen != null && pile.Contains(chosen) ? chosen : pile[0];
    }

    CardInstance CopyCard(CardInstance c)
    {
        var copy = S.Create(c.Id, c.Upgraded, origin: c.InstanceId);
        copy.Growth = c.Growth;
        copy.CombatCostDelta = c.CombatCostDelta;
        return copy;
    }

    CardDef[] GeneratePool(CardType? type = null) =>
        (S.Run.Ironclad ? IroncladCatalog.RewardPool : Catalog.RewardPool)
        .Where(c => c.CanBeGeneratedInCombat && (type == null || type == c.Type)).ToArray();

    int IronDamage(CardInstance c, EnemyState? target) => c.Id switch
    {
        "AshenStrike" => 6 + (c.Upgraded ? 4 : 3) * S.ExhaustPile.Count,
        "BodySlam" => S.Block,
        "Bully" => 4 + (c.Upgraded ? 3 : 2) * (target?.Powers[Vulnerable] ?? 0),
        "PerfectedStrike" => 6 + (c.Upgraded ? 3 : 2) *
            AccessibleCards().Concat(S.PlayPile).Concat(S.ExhaustPile).Count(Strike),
        _ => IroncladCatalog.Damage(c) + c.Growth
    };

    void IronPlay(CardInstance c, EnemyState? target, int x)
    {
        int u = c.Upgraded ? 1 : 0;
        int damage = IronDamage(c, target);
        var e = target!;
        bool Attack(int hits = 1)
        {
            for (int i = 0; i < hits && !S.Over; i++)
            {
                if (c.Def.Target == TargetType.AllEnemies)
                {
                    foreach (var other in S.Enemies.ToArray()) if (other.Hittable) Hit(other, damage);
                }
                else if (c.Def.Target == TargetType.RandomEnemy)
                {
                    if (RandomTarget() is { } r) Hit(r, damage);
                }
                else if (e.Hittable && Hit(e, damage)) return true;
            }
            return false;
        }
        void Vuln(int n) { if (e.Alive && n > 0) Debuff(Vulnerable, n, e); }
        void BurnOne(bool random = false)
        {
            if (SelectOne(c, S.Hand, random) is { } card) Exhaust(card);
        }
        switch (c.Id)
        {
            case "Aggression": P[Aggression]++; break;
            case "Anger": Attack(); S.DiscardPile.Add(CopyCard(c)); break;
            case "Armaments":
                var options = S.Hand.FindAll(a => !a.Upgraded && a.Def.Type <= CardType.Power);
                if (c.Upgraded) foreach (var a in options) a.Upgraded = true;
                else if (SelectOne(c, options) is { } selected) selected.Upgraded = true;
                break;
            case "AshenStrike": case "Bludgeon": case "BodySlam": case "Bully": case "GiantRock":
            case "HowlFromBeyond": case "PerfectedStrike": case "Stomp": case "StrikeIronclad":
                Attack(); break;
            case "Barricade": P[Barricade]++; break;
            case "Bash": Attack(); Vuln(2 + u); break;
            case "BattleTrance": Draw(3 + u); P[NoDraw]++; break;
            case "BloodWall": SelfDamage(2); GainBlock(16 + 4*u); break;
            case "Bloodletting": SelfDamage(3); S.Energy += 2 + u; break;
            case "Brand": SelfDamage(1); BurnOne(); P[Strength] += 1 + u; break;
            case "Break": Attack(); Vuln(5 + 2*u); break;
            case "Breakthrough": SelfDamage(1); Attack(); break;
            case "BurningPact": BurnOne(); Draw(2 + u); break;
            case "Cascade": case "Havoc":
                int count = c.Id == "Havoc" ? 1 : x + u;
                for (int i = 0; i < count && !S.Over; i++)
                {
                    if (S.DrawPile.Count == 0) ShuffleDiscard();
                    if (S.DrawPile.Count == 0) break;
                    var top = S.DrawPile[0];
                    top.ForceExhaust = c.Id == "Havoc";
                    Play(top, auto: true);
                }
                break;
            case "Cinder": Attack(); BurnOne(true); break;
            case "Colossus": GainBlock(4 + 3*u); P[Colossus]++; break;
            case "Conflagration": Attack(4 + u); break;
            case "Corruption": P[Corruption]++; break;
            case "CrimsonMantle": P[CrimsonMantle] += 7 + 3*u; S.MantleLoss++; break;
            case "Cruelty": P[Cruelty] += 25 + 25*u; break;
            case "DarkEmbrace": P[DarkEmbrace]++; break;
            case "DefendIronclad": GainBlock(5 + 3*u); break;
            case "DemonForm": P[DemonForm] += 3 + u; break;
            case "Dismantle": Attack(e.Powers[Vulnerable] > 0 ? 2 : 1); break;
            case "Dominate": Vuln(1 + u); P[Strength] += e.Powers[Vulnerable]; break;
            case "DrumOfBattle": Draw(2); break;
            case "EvilEye": GainBlock(8 + 3*u); if (S.Turn.Exhausted > 0) GainBlock(8 + 3*u); break;
            case "ExpectAFight": GainBlock(15 + u + (5 + 3*u)*Math.Max(0, P[Strength])); break;
            case "Feed":
                if (Attack() && e.ShouldOwnerDeathTriggerFatal) { S.Run.MaxHp += 3 + u; Heal(3 + u); }
                break;
            case "FeelNoPain": P[FeelNoPain] += 3 + u; break;
            case "FiendFire": case "Stoke":
                var hand = S.Hand.ToArray();
                foreach (var a in hand) Exhaust(a);
                if (c.Id == "FiendFire") Attack(hand.Length);
                else
                {
                    var pool = GeneratePool();
                    foreach (var _ in hand) ToHand(S.Create(pool[S.Rng.CombatCardGeneration.NextInt(pool.Length)].Id, c.Upgraded));
                }
                break;
            case "FightMe": Attack(2); P[Strength] += 3 + u; e.Powers[Strength]++; break;
            case "FlameBarrier": GainBlock(12 + 4*u); P[FlameBarrier] += 4 + 2*u; break;
            case "ForgottenRitual": S.Energy += 3 + u; break;
            case "Headbutt":
                Attack();
                if (SelectOne(c, S.DiscardPile) is { } pick) { Detach(pick); S.DrawPile.Insert(0, pick); }
                break;
            case "Hellraiser": P[Hellraiser]++; break;
            case "Hemokinesis": SelfDamage(2); Attack(); break;
            case "Impervious": GainBlock(30 + 10*u); break;
            case "InfernalBlade":
                var attacks = GeneratePool(CardType.Attack);
                var generated = S.Create(attacks[S.Rng.CombatCardGeneration.NextInt(attacks.Length)].Id);
                generated.TempCostThisTurn = 0;
                ToHand(generated);
                break;
            case "Inferno": P[Inferno] += 6 + 3*u; S.InfernoLoss++; break;
            case "Inflame": P[Strength] += 2 + u; break;
            case "IronWave": GainBlock(5 + 2*u); Attack(); break;
            case "Juggernaut": P[Juggernaut] += 6 + 2*u; break;
            case "Juggling": P[Juggling]++; break;
            case "Mangle":
                Attack();
                if (e.Alive && Debuff(Mangle, 10 + 5*u, e)) e.Powers[Strength] -= 10 + 5*u;
                break;
            case "MoltenFist": Attack(); Vuln(e.Powers[Vulnerable]); break;
            case "NotYet": Heal(10 + 3*u); break;
            case "Offering": SelfDamage(6); S.Energy += 2; Draw(3 + 2*u); break;
            case "OneTwoPunch": P[OneTwoPunch] += 1 + u; break;
            case "PactsEnd": if (S.ExhaustPile.Count >= 3) Attack(); break;
            case "Pillage":
                Attack();
                for (int i = 0; i < 100 && S.Hand.Count < 10; i++)
                {
                    int n = S.History.Drawn;
                    Draw(1);
                    if (S.History.Drawn == n || S.Hand.LastOrDefault()?.Def.Type != CardType.Attack) break;
                }
                break;
            case "PommelStrike": Attack(); Draw(1 + u); break;
            case "PrimalForce":
                for (int i = 0; i < S.Hand.Count; i++)
                    if (S.Hand[i].Def.Type == CardType.Attack) S.Hand[i] = S.Create("GiantRock", c.Upgraded);
                break;
            case "Pyre": P[Pyre] += 1 + u; break;
            case "Rage": P[Rage] += 3 + 2*u; break;
            case "Rampage": Attack(); c.Growth += 5 + 5*u; break;
            case "Rupture": P[Rupture] += 1 + u; break;
            case "SecondWind":
                foreach (var a in S.Hand.FindAll(a => a.Def.Type != CardType.Attack))
                { Exhaust(a); GainBlock(5 + 2*u); }
                break;
            case "SetupStrike": Attack(); TempStrength(3 + u); break;
            case "ShrugItOff": GainBlock(8 + 3*u); Draw(1); break;
            case "Spite": Attack(S.Turn.DamageEvents > 0 ? 2 + u : 1); break;
            case "Stampede": P[Stampede]++; break;
            case "StoneArmor": P[Plating] += 4 + 2*u; break;
            case "SwordBoomerang": Attack(3 + u); break;
            case "Taunt": GainBlock(6 + u); Vuln(1 + u); break;
            case "TearAsunder": Attack(1 + S.History.DamageEvents); break;
            case "Thrash":
                Attack(2);
                if (SelectOne(c, S.Hand.FindAll(a => a.Def.Type == CardType.Attack), true) is { } food)
                {
                    c.Growth += PreviewDamage(new("Preview", 1), IronDamage(food, null));
                    Exhaust(food);
                }
                break;
            case "Thunderclap":
                Attack();
                foreach (var foe in S.Enemies.ToArray()) if (foe.Hittable) Debuff(Vulnerable, 1, foe);
                break;
            case "Tremble": Vuln(3 + u); break;
            case "TrueGrit": GainBlock(7 + 2*u); BurnOne(!c.Upgraded); break;
            case "TwinStrike": Attack(2); break;
            case "Unmovable": P[Unmovable]++; break;
            case "Unrelenting": Attack(); P[FreeAttack]++; break;
            case "Uppercut": Attack(); if (e.Alive) Debuff(Weak, 1 + u, e); Vuln(1 + u); break;
            case "Vicious": P[Vicious] += 1 + u; break;
            case "Whirlwind": Attack(x); break;
            default: throw new NotSupportedException(c.Id);
        }
    }
}
