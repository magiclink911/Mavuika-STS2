import re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
# 换掉刚注入的块
start = s.index("                    if (card is Cards.WhoDaresStop who")
end = s.index("                    if (card is Cards.EngineRoar", start)
new = '''                    if (card is Cards.WhoDaresStop who
                        && card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && who.Owner is { } whoOwner)
                    {
                        var count = MegaCrit.Sts2.Core.Entities.Cards.PileType.Draw.GetPile(whoOwner).Cards
                                        .Count(c => c is Cards.Phlogiston)
                                    + MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand.GetPile(whoOwner).Cards
                                        .Count(c => c is Cards.Phlogiston);
                        var per = who.DynamicVars.Damage.BaseValue
                                  + (Mavuika.MavuikaCode.Nightsoul.IsBlessed(whoOwner)
                                      ? Cards.WhoDaresStop.BlessedBonus
                                      : 0m);
                        description += $"\\n[gold]当前造成[/gold] {per * count} 点伤害（{count} 张燃素）。";
                    }

'''
s = s[:start] + new + s[end:]
if "using MegaCrit.Sts2.Core.Entities.Cards;" not in s:
    s = s.replace("using MegaCrit.Sts2.Core.Models;", "using MegaCrit.Sts2.Core.Entities.Cards;\nusing MegaCrit.Sts2.Core.Models;", 1)
    if "using MegaCrit.Sts2.Core.Entities.Cards;" not in s:
        s = s.replace("namespace Mavuika.MavuikaCode;", "using MegaCrit.Sts2.Core.Entities.Cards;\n\nnamespace Mavuika.MavuikaCode;", 1)
open(p, "w", encoding="utf-8").write(s)
print("fixed")
