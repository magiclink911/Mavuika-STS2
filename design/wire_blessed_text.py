p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
old = """                    description += $"\\n[gold]死生之炉[/gold]：打出时失去 {cost} 点生命。";"""
new = """                    description += $"\\n[gold]死生之炉[/gold]：打出时失去 {cost} 点生命。";"""
# 在 override 里加「手牌改写」
anchor = """                    var cost = card.EnergyCost.Canonical;
                    if (cost <= 0)
                    {
                        return;
                    }"""
if anchor in s and "BlessedText.Apply" not in s:
    inject = """                    if (card is MavuikaCard mavuikaCard)
                    {
                        var inHand = card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand;
                        var blessed = mavuikaCard.Owner is not null
                                      && Nightsoul.IsBlessed(mavuikaCard.Owner);

                        if (inHand)
                        {
                            description = BlessedText.Apply(card, description, blessed);
                        }
                    }

                    var cost = card.EnergyCost.Canonical;
                    if (cost <= 0)
                    {
                        return;
                    }"""
    s = s.replace(anchor, inject, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("wired")
else:
    print("anchor missing or already wired")
