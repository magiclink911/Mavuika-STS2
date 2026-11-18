p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
old = """                    if (card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && LiveDamage.For(card) is { } live)
                    {
                        description += $"\\n[gold]当前造成[/gold] {live} 点伤害。";
                    }"""
new = """                    if (card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && LiveDamage.For(card) is { } live)
                    {
                        if (card is Cards.FateWeaverStrike)
                        {
                            description = System.Text.RegularExpressions.Regex.Replace(
                                description,
                                @"改为造成\\s*[\\d.,]+\\s*点",
                                $"改为造成 {live} 点");
                        }
                        else
                        {
                            description += $"\\n[gold]当前造成[/gold] {live} 点伤害。";
                        }
                    }"""
if old in s:
    s = s.replace(old, new)
    open(p, "w", encoding="utf-8").write(s)
    print("织命重击第二行改为动态")
else:
    print("!! anchor 未命中")
