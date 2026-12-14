using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    void MonsterCardHooks(CardInstance card)
    {
        if (P[Tender] > 0) { P[Strength]--; P[Dexterity]--; }
        foreach (var e in S.Enemies.ToArray())
        {
            if (!e.Alive || S.Over) continue;
            var p = e.Powers;
            if (card.Def.Type == CardType.Skill)
            {
                P[Tainted] += p[VitalSpark];
                p[Strength] += p[Enrage];
            }
            if (card.Def.Type == CardType.Power && p[Galvanic] > 0)
                ReceiveDamage(p[Galvanic], ValueProp.Unpowered);
            if (p[WitheringPresence] > 0 && --p[WitheringPresence] == 0)
            {
                ToHand(S.Create("Wither"));
                p[WitheringPresence] = 6;
            }
        }
    }

    void MonsterHit(EnemyState e, int loss, bool attack)
    {
        var p = e.Powers;
        if (p[Burrowed] > 0 && e.Block == 0)
        {
            p[Burrowed] = 0;
            p[Stun] = 1;
            e.Move = 0;
        }
        if (loss <= 0) return;
        if (p[Slippery] > 0) p[Slippery]--;
        if (attack) e.Block += p.Take(CurlUp);
        if (p.Take(Slumber) > 0) p[Plating] = 0;
        if (p[Plow] > 0 && e.Hp <= p[Plow])
        {
            p[Plow] = p[Strength] = p[Weak] = p[Vulnerable] = p[ScorchedEarthDebuff] = p[Mangle] = 0;
            p[Stun] = 1;
            e.Move = 2;
        }
        if (e.Alive) return;
        if (p[Infested] > 0)
            for (int i = 0; i < 4; i++)
                S.Enemies.Add(new("Wriggler", 17 + S.Rng.MonsterAi.NextInt(5))
                { Move = i%2, Powers = { [Stun] = 1 } });
        if (p[Reattach] > 0) e.ReviveIn = 2;
        if (p[Adaptable] > 0 || e.Id == "EyeWithTeeth") e.ReviveIn = 1;
        if (e.Id == "SpectralKnight") P[Hex] = 0;
        if (e.Id == "MagiKnight")
        {
            P[Dampen] = 0;
            foreach (var a in AccessibleCards().Concat(S.ExhaustPile).Concat(S.PlayPile))
                if (a.Dampened) { a.Upgraded = true; a.Dampened = false; }
        }
        if (e.Id == "TorchHeadAmalgam" && S.Enemies.Find(a => a.Id == "Queen") is { Move: 2 } queen)
            queen.Move = 5;
        if (p[CrabRage] > 0)
            foreach (var a in S.Enemies)
                if (a.Alive && a.Powers.Take(CrabRage) > 0) { a.Powers[Strength] += 6; a.Block += 99; }
    }

    void ReviveMonster(EnemyState e)
    {
        if (e.ReviveIn == 0 || --e.ReviveIn > 0) return;
        e.Block = e.Move = 0;
        e.Powers[Weak] = e.Powers[Vulnerable] = 0;
        if (e.Id == "TestSubject")
        {
            // sts2.dll: only AdaptablePower survives owner death; Enrage/Strength/debuffs are cleared on phase transition.
            e.Powers = new PowerMap();
            e.MaxHp = e.Hp = ++e.Stage == 1 ? 200 : 300;
            if (e.Stage == 1) { e.Powers[PainfulStabs] = 1; e.Powers[Adaptable] = 1; }
        }
        else if (e.Powers[Reattach] > 0)
        {
            e.Move = S.Rng.MonsterAi.NextInt(3);
            e.Hp = e.Powers[Reattach];
        }
        else e.Hp = e.MaxHp;
    }
}
