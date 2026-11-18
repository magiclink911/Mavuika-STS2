import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-LEY_LINE_COMMUNION.description"] = "每当你累计获得 30 点[gold]夜魂[/gold]，获得 2 点能量并抽 2 张牌。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
pp = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\powers.json"
p = json.load(open(pp, encoding="utf-8"))
t = "每当你累计获得 30 点夜魂，获得 2 点能量并抽 2 张牌。"
p["MAVUIKA-LEY_LINE_COMMUNION_POWER.description"] = t
p["MAVUIKA-LEY_LINE_COMMUNION_POWER.smartDescription"] = t
json.dump(p, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("ok")
