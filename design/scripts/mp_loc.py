import json, glob, os
from openpyxl import load_workbook
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d.update({
 "MAVUIKA-BLOSSOM_OFFERING.title": "炎花献礼",
 "MAVUIKA-BLOSSOM_OFFERING.description": "将 {Count:diff()} 张「[gold]燃素[/gold]」洗入每名队友的抽牌堆。",
 "MAVUIKA-LEADER_AWAKENING.title": "领袖的觉悟",
 "MAVUIKA-LEADER_AWAKENING.description": "本回合中，你每消耗 1 点能量，其他队友就获得 1 点[gold]力量[/gold]与 1 点[gold]敏捷[/gold]。",
})
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
pp = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\powers.json"
p = json.load(open(pp, encoding="utf-8"))
t = "本回合中，你每消耗 1 点能量，其他队友获得 {Amount} 点力量与敏捷。"
p["MAVUIKA-LEADER_AWAKENING_POWER.title"] = "领袖的觉悟"
p["MAVUIKA-LEADER_AWAKENING_POWER.description"] = t
p["MAVUIKA-LEADER_AWAKENING_POWER.smartDescription"] = t
json.dump(p, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("loc ok")

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
EN = {"炎花献礼": "BlossomOffering", "领袖的觉悟": "LeaderAwakening"}
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if n in EN and not ws.cell(r,3).value:
        ws.cell(r,3).value = EN[n]
        ws.cell(r,14).value = EN[n].upper() if False else None
        print("英文名:", n, "->", EN[n])
wb.save(tbl)
