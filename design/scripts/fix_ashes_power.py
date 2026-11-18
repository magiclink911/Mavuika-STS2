p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\NightBatch.cs"
s = open(p, encoding="utf-8").read()
start = s.index("        var picked = await CardSelectCmd.FromCombatPile(\n            new ThrowingPlayerChoiceContext(),\n            PileType.Discard.GetPile(player),")
end = s.index("    }\n}", start)
new = '''        // 回合开始时不能弹选牌框（会抛 NotImplementedException 把整条钩子链打断），随机挑一张。
        var card = attacks[Random.Shared.Next(attacks.Count)];

        var target = card.TargetType == TargetType.AnyEnemy
            ? combatState.Enemies.FirstOrDefault(e => !e.IsDead)
            : Owner;

        await CardCmd.AutoPlay(new ThrowingPlayerChoiceContext(), card, target);
'''
s = s[:start] + new + s[end:]
open(p, "w", encoding="utf-8").write(s)
print("AshesToFlamePower 改为随机")
