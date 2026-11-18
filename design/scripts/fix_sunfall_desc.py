import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-SUNFALL_SLASH.description"] = "对所有敌人造成 {CalculatedDamage} 点伤害。\n[gold]迸发[/gold] 全部[gold]夜魂[/gold]：每 1 点额外提高 1 点伤害（升级后 2 点）。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("sunfall desc fixed")
