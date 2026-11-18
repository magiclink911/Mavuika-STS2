import glob, os
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
anchor = """                    if (card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && LiveDamage.For(card) is { } live)"""
if "可以受到攻击力加成" not in s:
    inject = '''                    if (card is Cards.BurningHeart
                        && card.Pile?.Type != MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand)
                    {
                        description += "\\n[gold]（可以受到攻击力加成）[/gold]";
                    }

'''
    s = s.replace(anchor, inject + anchor, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("焚心 牌库描述加提示")

# 表格同步
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
from openpyxl import load_workbook
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
n = 0
for r in range(3, ws.max_row + 1):
    name = ws.cell(r, 2).value
    if name == "不稳定燃烧":
        ws.cell(r, 11).value = "抽 2 张牌。"; n += 1
    elif name == "火神形态":
        ws.cell(r, 11).value = "费用降为 2。"; n += 1
wb.save(tbl)
print("表格更新", n, "行")
