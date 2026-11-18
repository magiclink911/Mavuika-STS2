import json, glob, os
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-GOD_NAME_RELEASE.description"] = "回合结束时，对所有敌人造成 {Damage:diff()} 点伤害。\n[gold]夜魂加持[/gold]：额外造成 3 点伤害。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("godname desc fixed")

p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("public class NightLordsGift() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)",
              "public class NightLordsGift() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)")
open(p, "w", encoding="utf-8").write(s)
print("nightlordsgift -> uncommon")

from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row+1):
    if ws.cell(r,2).value == "夜神之赐":
        ws.cell(r,6).value = "罕见"
        print("table rarity updated")
wb.save(tbl)
