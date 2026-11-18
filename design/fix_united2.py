import glob, os
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
anchor = """                    if (card is Cards.EngineRoar && card.IsUpgraded)"""
if "UnitedFront" not in s:
    inject = """                    if (card is Cards.UnitedFront && card.IsUpgraded)
                    {
                        description = description.Replace("所有能力", "所有升级后的能力");
                    }

"""
    s = s.replace(anchor, inject + anchor, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("united front desc override")

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
from openpyxl import load_workbook
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row+1):
    if ws.cell(r,2).value == "众志成城":
        ws.cell(r,11).value = "打出玛薇卡的所有升级后的能力。"
        print("table updated")
        break
wb.save(tbl)
