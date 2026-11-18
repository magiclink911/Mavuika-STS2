p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
anchor = """                    if (card is Cards.WhoDaresStop who"""
if "LiveDamage.For" not in s:
    inject = '''                    if (card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && LiveDamage.For(card) is { } live)
                    {
                        description += $"\\n[gold]当前造成[/gold] {live} 点伤害。";
                    }

'''
    s = s.replace(anchor, inject + anchor, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("手牌实时伤害行已接入")
else:
    print("已存在")
