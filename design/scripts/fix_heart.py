import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
v = d.get("MAVUIKA-BURNING_HEART.description", "")
print("before:", v)
d["MAVUIKA-BURNING_HEART.description"] = v.replace("{CalculatedDamage}", "{Damage:diff()}")
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("after:", d["MAVUIKA-BURNING_HEART.description"])
