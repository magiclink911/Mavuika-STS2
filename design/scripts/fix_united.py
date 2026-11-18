p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\TribeBatch.cs"
s = open(p, encoding="utf-8").read()
old = """        foreach (var model in powers)
        {
            var card = combat.CreateCard(model, Owner);
            await CardCmd.AutoPlay(choiceContext, card, Owner.Creature);
        }"""
new = """        foreach (var model in powers)
        {
            var card = combat.CreateCard(model, Owner);
            if (IsUpgraded)
            {
                card.UpgradeInternal();
            }

            await CardCmd.AutoPlay(choiceContext, card, Owner.Creature);
        }"""
if old in s:
    s = s.replace(old, new)
    open(p, "w", encoding="utf-8").write(s)
    print("united front upgraded powers")
else:
    print("anchor missing")

# 燃素入堆补预览动画（照官方 Metamorphosis 写法）
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderCards.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("""            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, owner, position);""",
"""            var result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, owner, position);
            CardCmd.PreviewCardPileAdd(result, 0.9f);""")
open(p2, "w", encoding="utf-8").write(s2)
print("preview animation added")
