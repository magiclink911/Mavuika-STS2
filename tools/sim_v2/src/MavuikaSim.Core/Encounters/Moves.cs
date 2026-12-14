using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    // Roll once when the player sees the intent. Killing a bot or taking an extra
    // turn must not cause a second decision by the Fabricator.
    void PrepareIntent(EnemyState enemy)
    {
        if (enemy.Id == "Fabricator")
            enemy.Move = S.Enemies.Count(e => e.Alive) >= 4 ? 2 : S.Rng.MonsterAi.NextInt(2);
    }

    void EnemyMove(EnemyState enemy)
    {
        void Attack(int damage, int hits = 1)
        {
            for (int i = 0; i < hits && enemy.Alive && !S.Over; ++i)
                ReceiveDamage(damage, dealer: enemy);
        }

        var powers = enemy.Powers;
        int move = enemy.Move++;
        switch (enemy.Id)
        {
            case "Dummy": break;
            case "Toadpole":
                switch (move % 3)
                {
                    case 0: powers[Thorns] += 2; break;
                    case 1: powers[Thorns] = Math.Max(0, powers[Thorns] - 2); Attack(3, 3); break;
                    case 2: Attack(7); break;
                }
                break;
            case "SpinyToad":
                switch (move % 3)
                {
                    case 0: powers[Thorns] += 5; break;
                    case 1: Attack(23); powers[Thorns] = Math.Max(0, powers[Thorns] - 5); break;
                    case 2: Attack(17); break;
                }
                break;
            case "Entomancer":
                switch (move % 3)
                {
                    case 0: Attack(3, 7); break;
                    case 1: Attack(18); break;
                    case 2:
                        if (powers[PersonalHive] >= 3) powers[Strength] += 2;
                        else { powers[PersonalHive]++; powers[Strength]++; }
                        break;
                }
                break;
            case "TheInsatiable":
                if (move == 0)
                {
                    powers[Sandpit] = 4;
                    for (int i = 0; i < 6; i++)
                        InsertRandom(i < 3 ? S.DrawPile : S.DiscardPile, S.Create("FranticEscape"));
                }
                else if (move % 4 == 2) Attack(28);
                else if (move % 4 == 3) powers[Strength] += 2;
                else Attack(8, 2);
                break;
            case "Fabricator":
                if (move == 2) Attack(11);
                else
                {
                    if (move == 0) Spawn(enemy, "Guardbot", "Noisebot");
                    else Attack(18);
                    if (!S.Over && enemy.Alive) Spawn(enemy, "Zapbot", "Stabbot");
                }
                break;
            case "Guardbot":
                foreach (var e in S.Enemies) if (e.Alive && e.Id == "Fabricator") e.Block += 15;
                break;
            case "Noisebot":
                S.DiscardPile.Add(S.Create("Dazed"));
                InsertRandom(S.DrawPile, S.Create("Dazed"));
                break;
            case "Zapbot": Attack(14); break;
            case "Stabbot": Attack(11); if (!S.Over) Debuff(Frail, 1); break;
            default: ActMove(enemy, move, Attack); break;
        }
    }

    void Spawn(EnemyState owner, string a, string b)
    {
        var rng = S.Rng.MonsterAi;
        string id = owner.LastSpawn == a ? b : owner.LastSpawn == b ? a : rng.NextInt(2) == 0 ? a : b;
        owner.LastSpawn = id;
        int hp = id == "Guardbot" ? 16 + rng.NextInt(5) : 18 + rng.NextInt(6);
        S.Enemies.Add(new(id, hp) { Powers = { [Minion] = 1 } });
    }
}
