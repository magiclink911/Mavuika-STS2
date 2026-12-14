using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    // Move is the already chosen state. Random transitions are sampled once per action.
    void ActMove(EnemyState e, int m, Action<int,int> hit)
    {
        var p = e.Powers;
        var rng = S.Rng.MonsterAi;
        void A(int damage, int hits = 1) => hit(damage, hits);
        void Status(string id, int n)
        {
            for (int i = 0; i < n; i++) S.DiscardPile.Add(S.Create(id));
        }
        int Branch(int choices, int onceOnly = -1)
        {
            int next;
            do next = rng.NextInt(choices);
            while (next == m && (m == onceOnly || e.PreviousMove == m));
            return next;
        }
        switch (e.Id)
        {
            case "Nibbit":
                if (m%3 == 0) A(12);
                else if (m%3 == 1) { A(6); e.Block += 5; }
                else p[Strength] += 2;
                break;
            case "ShrinkerBeetle":
                if (m == 0) Debuff(Shrink, 1);
                else A(m%2 == 1 ? 7 : 13);
                break;
            case "Mawler":
                if (m == 0) A(4, 2);
                if (m == 1) A(14);
                if (m == 2) { Debuff(Vulnerable, 3); e.Stage++; }
                e.Move = e.Stage == 0 && rng.NextInt(2) == 0 ? 2 : m == 2 ? rng.NextInt(2) : 1-m;
                break;
            case "LouseProgenitor":
                if (m%3 == 0) { A(9); Debuff(Frail, 2); }
                else if (m%3 == 1) { e.Block += 14; p[Strength] += 5; }
                else A(14);
                break;
            case "Fogmog":
                if (m == 0) S.Enemies.Add(new("EyeWithTeeth", 6) { Powers = { [Minion] = 1 } });
                else if (m == 3) { A(14); e.Move = 1; }
                else { A(8); p[Strength]++; if (m == 1 && rng.NextInt(10) >= 4) e.Move = 3; }
                break;
            case "EyeWithTeeth": Status("Dazed", 3); break;
            case "VineShambler":
                if (m%3 == 0) A(6, 2);
                else if (m%3 == 1) { A(8); Debuff(Tangled, 1); }
                else A(16);
                break;
            case "BygoneEffigy":
                if (m == 1) p[Strength] += 10;
                if (m >= 2) A(13);
                break;
            case "Byrdonis": if (m%2 == 0) A(17); else A(3, 3); break;
            case "PhrogParasite": if (m%2 == 0) Status("Infection", 3); else A(4, 4); break;
            case "Wriggler":
                if (m%2 == 0) A(6);
                else { Status("Infection", 1); p[Strength] += 2; }
                break;
            case "Vantom":
                if (m%4 == 0) A(7);
                if (m%4 == 1) A(6, 2);
                if (m%4 == 2) { A(26); Status("Wound", 3); }
                if (m%4 == 3) p[Strength] += 2;
                break;
            case "CeremonialBeast":
                if (m == 0) p[Plow] = 150;
                if (m == 1) { A(18); p[Strength] += 2; if (p[Plow] > 0) e.Move = 1; }
                if (m == 2) Debuff(Ringing, 1);
                if (m == 3) A(15);
                if (m == 4) { A(17); p[Strength] += 3; e.Move = 2; }
                break;
            case "KinFollower":
                if (m%3 == 0) A(5);
                else if (m%3 == 1) A(2, 2);
                else p[Strength] += 2;
                break;
            case "KinPriest":
                if (m%4 < 2) { A(8); Debuff(m%4 == 0 ? Frail : Weak, 1); }
                else if (m%4 == 2) A(3, 3);
                else p[Strength] += 2;
                break;
            case "Tunneler":
                if (m == 0) A(13);
                else if (m == 1) { p[Burrowed] = 1; e.Block += 32; }
                else A(23);
                break;
            case "Exoskeleton":
                if (m == 0) A(1, 3);
                if (m == 1) A(8);
                if (m == 2) { p[Strength] += 2; e.Move = rng.NextInt(2); }
                break;
            case "HunterKiller":
                if (m == 0) Debuff(Tender, 1);
                if (m == 1) A(17);
                if (m == 2) A(7, 3);
                e.Move = m == 1 ? 2 : m == 2 && e.PreviousMove == 2 ? 1 : 1 + rng.NextInt(2);
                break;
            case "BowlbugRock": A(15); break;
            case "BowlbugSilk": if (m%2 == 0) Debuff(Weak, 1); else A(4, 2); break;
            case "SlumberingBeetle":
                if (p[Slumber] > 0) { if (--p[Slumber] == 0) p[Plating] = 0; }
                else { A(16); p[Strength] += 2; }
                break;
            case "DecimillipedeSegmentFront": case "DecimillipedeSegmentMiddle": case "DecimillipedeSegmentBack":
                if (m%3 == 0) A(5, 2);
                else if (m%3 == 1) { A(8); Debuff(Weak, 1); }
                else { A(6); p[Strength] += 2; }
                break;
            case "InfestedPrism":
                if (m%4 == 0) A(15);
                if (m%4 == 1) { A(11); e.Block += 11; }
                if (m%4 == 2) A(5, 3);
                if (m%4 == 3) { A(8); e.Block += 20; p[VitalSpark] += 2; }
                break;
            case "KnowledgeDemon":
                if (m == 0)
                {
                    var alt = e.Stage switch { 0 => MindRot, 1 => Sloth, _ => WasteAway };
                    int n = 6 + e.Stage++;
                    if (choices.ChooseKnowledge(S, n, alt) == 0) Debuff(Disintegration, n);
                    else Debuff(alt, alt == Sloth ? 3 : 1);
                }
                if (m == 1) A(17);
                if (m == 2) A(8, 3);
                if (m == 3)
                {
                    A(11);
                    if (e.Alive) e.Hp = Math.Min(e.Hp + 30, e.MaxHp);
                    p[Strength] += 2;
                    e.Move = e.Stage < 3 ? 0 : 1;
                }
                break;
            case "Crusher":
                if (m%5 == 0) A(12);
                if (m%5 == 1) A(4);
                if (m%5 == 2) { A(6, 2); Debuff(Weak, 2); Debuff(Frail, 2); }
                if (m%5 == 3) p[Strength] += 2;
                if (m%5 == 4) { A(12); e.Block += 18; }
                break;
            case "Rocket":
                if (m%5 == 0) A(3);
                if (m%5 == 1) A(18);
                if (m%5 == 2) p[Strength] += 2;
                if (m%5 == 3) A(31);
                break;
            case "DevotedSculptor": if (m == 0) p[Ritual] = 9; else A(12); break;
            case "ScrollOfBiting":
                if (m == 0) A(14);
                if (m == 1) p[Strength] += 2;
                if (m == 2) { A(5, 2); e.Move = e.PreviousMove == 2 ? 0 : rng.NextInt(2)*2; }
                break;
            case "FrogKnight":
                if (m == 0) { A(13); Debuff(Frail, 2); }
                if (m == 1) A(21);
                if (m == 2) { p[Strength] += 5; e.Move = e.Stage == 0 && e.Hp < e.MaxHp/2 ? 3 : 0; }
                if (m == 3) { A(35); e.Stage++; e.Move = 0; }
                break;
            case "GlobeHead":
                if (m%3 == 0) { A(13); Debuff(Frail, 2); }
                if (m%3 == 1) A(6, 3);
                if (m%3 == 2) { A(16); p[Strength] += 2; }
                break;
            case "FlailKnight":
                if (m == 0) A(15);
                if (m == 1) A(9, 2);
                if (m == 2) p[Strength] += 3;
                e.Move = Branch(3, 2);
                break;
            case "SpectralKnight":
                if (m == 0) Debuff(Hex, 2);
                else
                {
                    if (m == 1) A(15); else A(3, 3);
                    e.Move = m == 2 ? 1 : e.PreviousMove == 1 ? 2 : 1+rng.NextInt(2);
                }
                break;
            case "MagiKnight":
                if (m == 0) { A(6); e.Block += 5; }
                if (m == 1 && Debuff(Dampen, 1))
                    foreach (var a in AccessibleCards().Concat(S.ExhaustPile).Where(a => a.Upgraded))
                    { a.Dampened = true; a.Upgraded = false; }
                if (m == 2) A(10);
                if (m == 3) e.Block += 5;
                if (m == 4) { A(35); e.Move = 2; }
                break;
            case "MechaKnight":
                if (m == 0) A(25);
                if (m == 1) { A(8); for (int i = 0; i < 4; i++) ToHand(S.Create("Burn")); }
                if (m == 2) { e.Block += 15; p[Strength] += 5; }
                if (m == 3) { A(35); e.Move = 1; }
                break;
            case "SoulNexus":
                if (m == 0) A(29);
                if (m == 1) A(6, 4);
                if (m == 2) { A(18); Debuff(Vulnerable, 2); Debuff(Weak, 2); }
                e.Move = (m + 1 + rng.NextInt(2))%3;
                break;
            case "TorchHeadAmalgam":
                if (m == 0) A(26);
                else if (m == 1) A(18);
                else if (m == 2) A(8, 3);
                else { A(14); if (m == 4) e.Move = 2; }
                break;
            case "Queen":
                if (m == 0) Debuff(ChainsOfBinding, 3);
                if (m == 1)
                {
                    Debuff(Frail, 99); Debuff(Weak, 99); Debuff(Vulnerable, 99);
                    if (!S.Enemies.Exists(a => a.Alive && a.Id == "TorchHeadAmalgam")) e.Move = 3;
                }
                if (m == 2)
                {
                    foreach (var a in S.Enemies) if (a.Alive) a.Powers[Strength]++;
                    e.Block += 20;
                    e.Move = 2;
                }
                if (m == 3) A(3, 5);
                if (m == 4) A(15);
                if (m == 5) { p[Strength] += 2; e.Move = 3; }
                break;
            case "TestSubject":
                if (e.Stage == 0)
                {
                    if (m%2 == 0) A(20);
                    else { A(14); Debuff(Vulnerable, 1); }
                }
                else if (e.Stage == 1) A(10, 3 + m);
                else
                {
                    if (m%3 == 0) A(10, 3);
                    if (m%3 == 1) A(45);
                    if (m%3 == 2) { Status("Burn", 3); p[Strength] += 2; }
                    p[Intangible] = 1 - p[Intangible];
                }
                break;
            case "Aeonglass":
                if (m%3 == 0) { A(22); e.Block += 33; }
                if (m%3 == 1) A(11, 2);
                if (m%3 == 2) { S.IncreaseWitherLevel(); Status("Wither", 1); p[Strength] += 3 + e.Stage++; }
                break;
            default: throw new NotSupportedException(e.Id);
        }
        e.PreviousMove = m;
    }
}
