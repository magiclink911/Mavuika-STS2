p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
anchor = """                    if (card is Cards.EngineRoar && card.IsUpgraded)"""
if "WhoDaresStop" not in s:
    inject = '''                    if (card is Cards.WhoDaresStop who && pile == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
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
    s = s.replace(anchor, inject + anchor, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("who dares stop total line added")
else:
    print("already there")
